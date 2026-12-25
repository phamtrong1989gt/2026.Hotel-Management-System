using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ComplaintService
{
    private static readonly string[] _sortableFields = ["Id", "CreatedDate", "Severity", "Status"];

    /// <summary>Bộ lọc đã giải (chuỗi tìm → tập đơn / phòng; Có đền bù → tập giao dịch) — dùng chung SearchPaged và Count.</summary>
    private sealed record FilterState(
        List<EComplaintStatus> Statuses,
        EComplaintSeverity? Severity,
        int? CategoryId,
        int? Assigned,
        DateTime? FromAt,
        DateTime? BeforeAt,
        string? Keyword,
        int? KeywordId,
        List<int> ReservationIds,
        List<int> RoomIds,
        EComplaintCompensationFilter? Compensation,
        List<int> TransactionIds,
        Expression<Func<Complaint, bool>>? Advanced);

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-04-2…15, 20, 21: lọc VÀ, sắp mặc định CreatedDate giảm dần rồi Id; 20 / tối đa 50; trang đọc theo LÔ. [Side-effect] Chỉ đọc, không nhật ký (R-13-04-19).</remarks>
    public async Task<APIResponse<List<ComplaintItemDTO>>> SearchPagedAsync(ComplaintSearchPagedCommand command, bool canViewDetail, CancellationToken ct = default)
    {
        try
        {
            var (state, error) = await ResolveFilterAsync(command, ct);
            if (error is not null)
                return APIResponseWith<List<ComplaintItemDTO>>.WithMessage(false, error.Value.Message, error.Value.Field);

            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, ComplaintRules.DefaultPageSize, ComplaintRules.MaxPageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var page = await _complaints.SearchPagedAsync(
                pageIndex, pageSize, Predicate(state!, withStatus: true, withCompensation: true),
                q => string.IsNullOrEmpty(sortBy) ? q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var items = await ToItemsAsync(page.Data ?? [], ct);
            // R-13-04-17 (mặc định bảo mật, chờ dev chốt): nội dung khiếu nại chỉ trả cho người giữ Complaint/Detail — chặn ở máy chủ, không chỉ ẩn ở giao diện.
            if (!canViewDetail) items.ForEach(x => x.Description = string.Empty);
            return APIResponse<List<ComplaintItemDTO>>.CreatePaged(items, page.Total, page.PageSize > 0 ? page.PageSize : pageSize, page.PageIndex > 0 ? page.PageIndex : pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ComplaintItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hàng chip trạng thái theo MỌI bộ lọc TRỪ trạng thái (StatusCountBuilder của lõi; thứ tự Open · InProgress · Resolved). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EComplaintStatus>>>> Count(ComplaintSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var (state, error) = await ResolveFilterAsync(command, ct);
            if (error is not null)
                return APIResponseWith<List<StatusCountDTO<EComplaintStatus>>>.WithMessage(false, error.Value.Message, error.Value.Field);
            var counts = await _complaints.CountByStatusAsync(Predicate(state!, withStatus: false, withCompensation: true), ct);
            var chips = StatusCountBuilder.Build(counts, [EComplaintStatus.Open, EComplaintStatus.InProgress, EComplaintStatus.Resolved]);
            return APIResponseWith<List<StatusCountDTO<EComplaintStatus>>>.StatusOk(chips);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EComplaintStatus>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-04-16: ba thẻ đếm KHÔNG theo bộ lọc, tính mỗi lần gọi. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ComplaintSummaryDTO>> Summary(CancellationToken ct = default)
    {
        try
        {
            var me = _currentUser.UserId;
            var dto = new ComplaintSummaryDTO
            {
                OpenCount = await _complaints.CountAsync(x => x.Status == EComplaintStatus.Open || x.Status == EComplaintStatus.InProgress, ct),
                HighCount = await _complaints.CountAsync(x => (x.Status == EComplaintStatus.Open || x.Status == EComplaintStatus.InProgress) && x.Severity == EComplaintSeverity.High, ct),
                MineCount = await _complaints.CountAsync(x => (x.Status == EComplaintStatus.Open || x.Status == EComplaintStatus.InProgress) && x.AssignedUserId == me, ct),
            };
            return APIResponseWith<ComplaintSummaryDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ComplaintSummaryDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-03-5, R-13-02-30, R-13-03-10 / 13 / 24: nạp lại theo Id; mỗi khung nhìn MỘT lần (VW-04, VW-03, VW-07, VW-05, VW-10). Khách sạn khác ⇒ 403 (GetByIdAsync, A-84). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ComplaintDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var complaint = await _complaints.GetByIdAsync(id, cancellationToken: ct);
            if (complaint is null)
                return APIResponseWith<ComplaintDetailDTO>.WithMessage(false, ComplaintRules.MsgNotFound);

            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == complaint.ReservationId, cancellationToken: ct);
            var (raw, rooms) = await RoomsOfAsync(complaint.ReservationId, ct);
            var codeByRr = rooms.ToDictionary(x => x.ReservationRoomId, x => x.RoomCode);
            var roomCodes = await RoomCodesAsync(complaint.RoomId is { } r ? [r] : [], ct);
            var category = await _categories.FirstOrDefaultAsync(x => x.Id == complaint.ComplaintCategoryId, cancellationToken: ct);
            var txIds = new[] { complaint.TransactionId, complaint.RefundTransactionId }.Where(x => x is not null).Select(x => x!.Value).ToList();
            var transactions = txIds.Count == 0 ? [] : await _transactionView.GetByIdsAsync(txIds, ct);
            var compensation = transactions.FirstOrDefault(x => x.Id == complaint.TransactionId);
            var refund = transactions.FirstOrDefault(x => x.Id == complaint.RefundTransactionId);
            var names = await UserNamesAsync(new[] { complaint.CreatedUser, complaint.AssignedUserId ?? 0, complaint.UpdatedUser ?? 0 }.Concat(transactions.Select(x => x.CreatedUser)), ct);
            var configured = await IsCompensationConfiguredAsync(ct);
            var unlinked = ComplaintRules.IsUnresolved(complaint.Status) && compensation is not { IsCancelled: false }
                ? (await UnlinkedCandidatesAsync(complaint.ReservationId, EFolioLinkKind.Compensation, ct)).Count
                : 0;

            var dto = new ComplaintDetailDTO
            {
                Id = complaint.Id, HotelId = complaint.HotelId, ReservationId = complaint.ReservationId, ReservationRoomId = complaint.ReservationRoomId, RoomId = complaint.RoomId,
                ComplaintCategoryId = complaint.ComplaintCategoryId, Severity = complaint.Severity, Description = complaint.Description, Status = complaint.Status, AssignedUserId = complaint.AssignedUserId,
                ResolvedNote = complaint.ResolvedNote, ResolvedDate = complaint.ResolvedDate, TransactionId = complaint.TransactionId, RefundTransactionId = complaint.RefundTransactionId,
                DateSystem = complaint.DateSystem, CreatedDate = complaint.CreatedDate, CreatedUser = complaint.CreatedUser, UpdatedDate = complaint.UpdatedDate, UpdatedUser = complaint.UpdatedUser,
                ExpectedUpdatedDate = ComplaintRules.Stamp(complaint),
                BookingReference = reservation?.BookingReference, BookingName = reservation?.BookingName, OrdererFullName = reservation?.OrdererFullName, ReservationStatus = reservation?.Status,
                RoomCode = complaint.RoomId is { } roomId ? roomCodes.GetValueOrDefault(roomId) : null,
                CurrentRoomCode = complaint.ReservationRoomId is { } rr ? codeByRr.GetValueOrDefault(rr) : null,
                Rooms = rooms, ComplaintCategoryName = category?.Name, ComplaintCategoryActive = category?.Status ?? false,
                AssignedUserName = complaint.AssignedUserId is { } a ? names.GetValueOrDefault(a) : null, CreatedUserName = names.GetValueOrDefault(complaint.CreatedUser),
                UpdatedUserName = complaint.UpdatedUser is { } u ? names.GetValueOrDefault(u) : null,
                Compensation = compensation is null ? null : ToTransactionDto(compensation, codeByRr, names),
                Refund = refund is null ? null : ToTransactionDto(refund, codeByRr, names),
                HasActiveCompensation = compensation is { IsCancelled: false }, HasActiveRefund = refund is { IsCancelled: false },
                CompensationConfigured = configured, HasOpenRoom = raw.Any(x => FolioRules.IsOpenGroup(x.Status)), ReservationStateUnknown = raw.Any(x => !ComplaintRules.IsKnownRoomStatus(x.Status)),
                IsAnonymized = reservation?.OrdererFullName == ComplaintRules.Anonymized || complaint.Description == ComplaintRules.Anonymized,
                UnlinkedCompensationCount = unlinked,
            };
            return APIResponseWith<ComplaintDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<ComplaintDetailDTO>.WithMessage(false, ComplaintRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ComplaintDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-01-5 / 6: từ 2 ký tự; tối đa bốn lần đọc không phụ thuộc số đơn khớp (mã đặt phòng · tên đặt phòng / người đặt · số phòng → phòng-đơn · đơn theo danh sách); ≤ 20 đơn sắp mã giảm dần. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ComplaintReservationSearchDTO>> SearchReservations(ComplaintReservationSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var keyword = ComplaintRules.Clean(command.Keyword);
            if (keyword is null || keyword.Length < ComplaintRules.KeywordMinLength)
                return APIResponseWith<ComplaintReservationSearchDTO>.StatusOk(new ComplaintReservationSearchDTO());
            if (keyword.Length > ComplaintRules.KeywordMaxLength)
                return APIResponseWith<ComplaintReservationSearchDTO>.WithMessage(false, ComplaintRules.MsgKeywordTooLong, nameof(command.Keyword));

            var (ids, full) = await ReservationIdsMatchingAsync(keyword, includeRooms: true, ct);
            var found = ids.Count == 0 ? [] : await _reservations.GetAllAsync(x => ids.Contains(x.Id), ct);
            var ordered = found.OrderByDescending(x => x.BookingReference, StringComparer.Ordinal).ToList();
            var dto = new ComplaintReservationSearchDTO
            {
                Items = ordered.Take(ComplaintRules.MaxReservationOptions)
                    .Select(x => new ComplaintReservationOptionDTO { Id = x.Id, BookingReference = x.BookingReference, BookingName = x.BookingName, OrdererFullName = x.OrdererFullName, Status = x.Status })
                    .ToList(),
                HasMore = ordered.Count > ComplaintRules.MaxReservationOptions || full,
            };
            return APIResponseWith<ComplaintReservationSearchDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ComplaintReservationSearchDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-01-1 / 2: đơn của khách sạn đang mở (khác / không còn ⇒ «Không tìm thấy đơn trong khách sạn này») + mọi phòng-đơn. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ComplaintReservationDTO>> GetReservation(int id, CancellationToken ct = default)
    {
        try
        {
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ComplaintReservationDTO>.WithMessage(false, ComplaintRules.MsgReservationNotFound);
            var (_, rooms) = await RoomsOfAsync(reservation.Id, ct);
            return APIResponseWith<ComplaintReservationDTO>.StatusOk(new ComplaintReservationDTO
            {
                Id = reservation.Id, BookingReference = reservation.BookingReference, BookingName = reservation.BookingName, OrdererFullName = reservation.OrdererFullName, Status = reservation.Status, Rooms = rooms,
                Label = ComplaintRules.ReservationLabel(reservation, rooms.Select(x => (x.Status, x.RoomCode)), keyword: null),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ComplaintReservationDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-01-7 / 8, R-13-04-5: loại đang Sử dụng CỘNG loại đã Ngừng mà khiếu nại của khách sạn đang tham chiếu; sắp theo tên. Không cache dùng chung (A-84 mục 4). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ComplaintCategoryOptionDTO>>> CategoryOptions(CancellationToken ct = default)
    {
        try
        {
            var referenced = await _complaints.DistinctCategoryIdsAsync(ct);   // DISTINCT ở CSDL
            var categories = await _categories.GetAllAsync(x => x.Status || referenced.Contains(x.Id), ct);
            var options = categories.OrderBy(x => x.Name, StringComparer.CurrentCulture).ThenBy(x => x.Id)
                .Select(x => new ComplaintCategoryOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList();
            return APIResponseWith<List<ComplaintCategoryOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ComplaintCategoryOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-03-6, R-13-04-6, DEV CHỐT 6: người dùng CHƯA KHOÁ của lõi (luồng phẳng giai đoạn 1, A-57 — lõi chưa có API theo đơn vị, CO-4); tối đa 20. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ComplaintUserOptionDTO>>> SearchAssignees(string? key, CancellationToken ct = default)
    {
        try
        {
            var keyword = (key ?? string.Empty).Trim().ToLower();
            var users = await _users.SearchTopAsync(
                ComplaintRules.MaxUserOptions,
                x => !x.IsLock && (keyword == "" || x.DisplayName.ToLower().Contains(keyword) || x.UserName!.ToLower().Contains(keyword)),
                q => q.OrderBy(x => x.DisplayName).ThenBy(x => x.Id),
                cancellationToken: ct);
            var options = users.Select(x => new ComplaintUserOptionDTO { Id = x.Id, DisplayName = string.IsNullOrWhiteSpace(x.DisplayName) ? x.UserName ?? string.Empty : x.DisplayName }).ToList();
            return APIResponseWith<List<ComplaintUserOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ComplaintUserOptionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: kiểm và GIẢI bộ lọc (R-13-04-3…11): giá trị enum, khoảng ngày, độ dài chuỗi tìm; chuỗi ≥ 2 ký tự ⇒ tập đơn (mã / tên đặt / người đặt) + tập phòng (số phòng, hết các trang); Có / Đã huỷ ⇒ đếm trước (> 1.000 ⇒ từ chối, KHÔNG đọc VW-05)
    /// rồi đọc VW-05 theo lô 100 mã. Trả về: (trạng thái lọc, lỗi). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(FilterState? State, (string Message, string? Field)? Error)> ResolveFilterAsync(ComplaintSearchPagedCommand c, CancellationToken ct)
    {
        var advanced = ComplaintAdvancedFilter.Build(c);   // TRƯỚC mọi nhánh trả lỗi: lõi cần trạng thái bộ lọc của lệnh (R-13-04-22)
        var statuses = (c.Status ?? []).Distinct().ToList();
        if (statuses.Any(x => !Enum.IsDefined(x)) || (c.Severity is { } sv && !Enum.IsDefined(sv)) || (c.Compensation is { } cp && !Enum.IsDefined(cp)) || c.AssignedUserId is < 0)
            return (null, (ComplaintRules.MsgFilterInvalid, null));   // CR-11: giá trị chưa khai nhóm ⇒ từ chối an toàn
        if (c.CreatedDateFrom is { } from && c.CreatedDateTo is { } to && to < from)
            return (null, (ComplaintRules.MsgDateRange, nameof(c.CreatedDateTo)));
        var keyword = ComplaintRules.Clean(c.Keyword);
        if (keyword is { Length: > ComplaintRules.KeywordMaxLength })
            return (null, (ComplaintRules.MsgKeywordTooLong, nameof(c.Keyword)));

        int? keywordId = keyword is not null && keyword.All(char.IsDigit) && int.TryParse(keyword, out var number) ? number : null;
        List<int> reservationIds = [];
        List<int> roomIds = [];
        if (keyword is { Length: >= ComplaintRules.KeywordMinLength })
        {
            (reservationIds, _) = await ReservationIdsMatchingAsync(keyword, includeRooms: false, ct);
            roomIds = (await _rooms.SearchAsync<int>(x => x.Code.Contains(keyword), null, x => x.Id, ct)).ToList();
        }

        var state = new FilterState(statuses, c.Severity, c.ComplaintCategoryId, c.AssignedUserId,
            c.CreatedDateFrom?.ToDateTime(TimeOnly.MinValue), c.CreatedDateTo?.AddDays(1).ToDateTime(TimeOnly.MinValue),
            keyword, keywordId, reservationIds, roomIds, c.Compensation, [], advanced);

        if (c.Compensation is EComplaintCompensationFilter.Active or EComplaintCompensationFilter.Cancelled)
        {
            var withTx = Predicate(state, withStatus: true, withCompensation: false, onlyWithTransaction: true);
            if (await _complaints.CountAsync(withTx, ct) > ComplaintRules.CompensationFilterCap)
                return (null, (ComplaintRules.MsgFilterTooWide, null));   // R-13-04-9: KHÔNG đọc VW-05
            var txIds = (await _complaints.SearchAsync<int?>(withTx, null, x => x.TransactionId, ct)).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
            var cancelled = new HashSet<int>();
            foreach (var chunk in txIds.Chunk(IFolioTransactionView.MaxIds))
                foreach (var row in await _transactionView.GetByIdsAsync(chunk, ct))
                    if (row.IsCancelled)
                        cancelled.Add(row.Id);
            var wanted = c.Compensation == EComplaintCompensationFilter.Cancelled
                ? txIds.Where(cancelled.Contains).ToList()
                : txIds.Where(x => !cancelled.Contains(x)).ToList();
            state = state with { TransactionIds = wanted };
        }
        return (state, null);
    }

    /// <summary>
    /// Hàm làm gì: dựng điều kiện lọc từ <paramref name="s"/> (mọi phần kết hợp VÀ, kể cả cây điều kiện nâng cao). Tham số: <paramref name="withStatus"/> — có áp chip trạng thái (Count bỏ); <paramref name="withCompensation"/> — có áp Có đền bù (đếm trước bỏ); <paramref name="onlyWithTransaction"/> — chỉ khiếu nại có TransactionId (đếm trước của Có / Đã huỷ).
    /// Trả về: biểu thức. Tác dụng phụ: không.
    /// </summary>
    private static Expression<Func<Complaint, bool>> Predicate(FilterState s, bool withStatus, bool withCompensation, bool onlyWithTransaction = false)
    {
        var statuses = s.Statuses;
        var hasStatus = withStatus && statuses.Count > 0;
        var severity = s.Severity;
        var category = s.CategoryId;
        var assigned = s.Assigned;
        var fromAt = s.FromAt;
        var beforeAt = s.BeforeAt;
        var keyword = s.Keyword;
        var hasKeyword = keyword is not null;
        var keywordId = s.KeywordId;
        var reservationIds = s.ReservationIds;
        var roomIds = s.RoomIds;
        var compensation = withCompensation ? s.Compensation : null;
        var none = compensation == EComplaintCompensationFilter.None;
        var some = compensation is EComplaintCompensationFilter.Active or EComplaintCompensationFilter.Cancelled;
        var txIds = s.TransactionIds;

        Expression<Func<Complaint, bool>> basic = x =>
            (!hasStatus || statuses.Contains(x.Status))
            && (severity == null || x.Severity == severity)
            && (category == null || x.ComplaintCategoryId == category)
            && (assigned == null || (assigned == 0 && x.AssignedUserId == null) || (assigned != 0 && x.AssignedUserId == assigned))
            && (fromAt == null || x.CreatedDate >= fromAt)
            && (beforeAt == null || x.CreatedDate < beforeAt)
            && (!hasKeyword || x.Description.Contains(keyword!) || (keywordId != null && x.Id == keywordId)
                || reservationIds.Contains(x.ReservationId) || (x.RoomId != null && roomIds.Contains(x.RoomId.Value)))
            && (!none || x.TransactionId == null)
            && (!some || (x.TransactionId != null && txIds.Contains(x.TransactionId.Value)))
            && (!onlyWithTransaction || x.TransactionId != null);
        return s.Advanced is null ? basic : SearchBuilder.Combine(basic, s.Advanced);
    }

    /// <summary>
    /// Hàm làm gì: tập mã đơn khớp chuỗi (R-13-01-5, R-13-04-11): mã đặt phòng chứa chuỗi · tên đặt phòng hoặc họ tên người đặt chứa chuỗi (mỗi nguồn tối đa 100) · (tuỳ chọn) số phòng chứa chuỗi → phòng-đơn (tối đa 100).
    /// Trả về: (mã đơn bỏ trùng, có nguồn đầy 100). Tác dụng phụ: chỉ đọc, số lần đọc không phụ thuộc số đơn khớp.
    /// </summary>
    private async Task<(List<int> Ids, bool Full)> ReservationIdsMatchingAsync(string keyword, bool includeRooms, CancellationToken ct)
    {
        var limit = ComplaintRules.SourcePageSize;
        var byReference = await _reservations.SearchTopAsync(limit, x => x.BookingReference.Contains(keyword), q => q.OrderByDescending(x => x.BookingReference), cancellationToken: ct);
        var byName = await _reservations.SearchTopAsync(limit, x => (x.BookingName != null && x.BookingName.Contains(keyword)) || x.OrdererFullName.Contains(keyword), q => q.OrderByDescending(x => x.BookingReference), cancellationToken: ct);
        var ids = byReference.Select(x => x.Id).Concat(byName.Select(x => x.Id)).ToHashSet();
        var full = byReference.Count >= limit || byName.Count >= limit;
        if (includeRooms)
        {
            var roomIds = (await _rooms.SearchAsync<int>(x => x.Code.Contains(keyword), null, x => x.Id, ct)).ToList();
            if (roomIds.Count > 0)
            {
                var byRoom = await _reservationRooms.SearchTopAsync(limit, x => x.RoomId != null && roomIds.Contains(x.RoomId.Value), q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
                ids.UnionWith(byRoom.Select(x => x.ReservationId));
                full |= byRoom.Count >= limit;
            }
        }
        return (ids.ToList(), full);
    }

    /// <summary>Hàm làm gì: dựng dòng danh sách — đọc theo LÔ (đơn · phòng-đơn · phòng · loại · giao dịch · người dùng; mỗi nguồn một lần — R-13-04-15). Trả về: dòng. Tác dụng phụ: chỉ đọc.</summary>
    private async Task<List<ComplaintItemDTO>> ToItemsAsync(List<Complaint> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
            return [];
        var resIds = rows.Select(x => x.ReservationId).Distinct().ToList();
        var rrIds = rows.Where(x => x.ReservationRoomId != null).Select(x => x.ReservationRoomId!.Value).Distinct().ToList();
        var catIds = rows.Select(x => x.ComplaintCategoryId).Distinct().ToList();
        var txIds = rows.Where(x => x.TransactionId != null).Select(x => x.TransactionId!.Value).Distinct().ToList();

        var reservations = (await _reservations.GetAllAsync(x => resIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var reservationRooms = rrIds.Count == 0 ? [] : (await _reservationRooms.GetAllAsync(x => rrIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var roomCodes = await RoomCodesAsync(rows.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value)
            .Concat(reservationRooms.Values.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value)), ct);
        var categories = (await _categories.GetAllAsync(x => catIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var transactions = txIds.Count == 0 ? [] : (await _transactionView.GetByIdsAsync(txIds, ct)).ToDictionary(x => x.Id);
        var names = await UserNamesAsync(rows.Select(x => x.CreatedUser).Concat(rows.Where(x => x.AssignedUserId != null).Select(x => x.AssignedUserId!.Value)), ct);

        return rows.Select(x =>
        {
            var reservation = reservations.GetValueOrDefault(x.ReservationId);
            var current = x.ReservationRoomId is { } rr ? reservationRooms.GetValueOrDefault(rr) : null;
            var tx = x.TransactionId is { } t ? transactions.GetValueOrDefault(t) : null;
            return new ComplaintItemDTO
            {
                Id = x.Id, CreatedDate = x.CreatedDate, ReservationId = x.ReservationId, BookingReference = reservation?.BookingReference, ReservationStatus = reservation?.Status,
                RoomId = x.RoomId, RoomCode = x.RoomId is { } room ? roomCodes.GetValueOrDefault(room) : null, ReservationRoomId = x.ReservationRoomId,
                CurrentRoomCode = current?.RoomId is { } currentRoom ? roomCodes.GetValueOrDefault(currentRoom) : null,
                ComplaintCategoryId = x.ComplaintCategoryId, ComplaintCategoryName = categories.GetValueOrDefault(x.ComplaintCategoryId)?.Name, Severity = x.Severity, Status = x.Status,
                AssignedUserId = x.AssignedUserId, AssignedUserName = x.AssignedUserId is { } a ? names.GetValueOrDefault(a) : null, TransactionId = x.TransactionId,
                CompensationAmount = tx is null ? null : Math.Abs(tx.Total), CompensationCancelled = tx?.IsCancelled ?? false,
                CreatedUser = x.CreatedUser, CreatedUserName = names.GetValueOrDefault(x.CreatedUser), Description = x.Description,
            };
        }).ToList();
    }

    /// <summary>Khách sạn đã gán dịch vụ <c>COMPENSATION</c> đang Sử dụng, bill thường (R-13-02-4).</summary>
    private async Task<bool> IsCompensationConfiguredAsync(CancellationToken ct)
    {
        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCompensation, cancellationToken: ct);
        var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
        return service is { Status: true, BillType: EBillType.Default };
    }
}
