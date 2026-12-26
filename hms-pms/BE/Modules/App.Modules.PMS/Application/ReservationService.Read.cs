using System.Linq.Expressions;
using PTCore.Application;
using PTCore.Common;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của <see cref="ReservationService"/> — F-06-01 (danh sách, hộp đơn, bảng phòng-đơn, lược đồ giá, khách, banner, xuất).</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>[Rule] Cỡ trang 20 / 50 / 100, từ khoá ≥ 2 ký tự, hai khoảng ngày đủ hai đầu ≤ 366 ngày — sai ⇒ từ chối, không trả dòng (R-06-01-3, -5, -7). Cột của đơn qua bộ tìm CHUẨN của lõi (ô lọc cột + tra cứu
    /// nâng cao, decisions #94.1); số phòng / họ tên khách ở / lối tắt trong CÙNG truy vấn (repository). [Side-effect] Không ghi.</remarks>
    public Task<APIResponse<List<ReservationDTO>>> SearchPagedAsync(ReservationSearchPagedCommand command, CancellationToken ct = default) => SearchCoreAsync(command, forExport: false, ct);

    /// <inheritdoc />
    public ISearchPagedService<ReservationDTO, ReservationSearchPagedCommand> ExportReader => new ExportPages(this);

    /// <summary>
    /// Hàm làm gì: một trang danh sách đơn. Tham số: <paramref name="forExport"/> true ⇒ nhận cỡ trang của bộ xuất lõi (≤ 1000 — <c>ExportService</c> đọc lặp trang) thay vì chỉ 20 / 50 / 100 (R-06-01-3 áp cho
    /// LƯỚI). Trả về: trang DTO kèm cột thêm theo lô. Tác dụng phụ: ghi SearchState của lệnh (bộ tìm chuẩn).
    /// </summary>
    private async Task<APIResponse<List<ReservationDTO>>> SearchCoreAsync(ReservationSearchPagedCommand command, bool forExport, CancellationToken ct)
    {
        try
        {
            if (!forExport && ReservationRules.CheckPageSize(command.PageSize) is { } sizeError)
                return APIResponseWith<List<ReservationDTO>>.WithMessage(false, sizeError, nameof(command.PageSize));
            if (CheckListInput(command, out var keyword) is { } inputError)
                return APIResponseWith<List<ReservationDTO>>.WithMessage(false, inputError.Message, inputError.Field);

            var businessNow = (await BusinessClockAsync(ct)).Now;   // «quá hạn tạm giữ» so GIỜ NGHIỆP VỤ (ĐỔI 2026-12-04 theo dev, #102 mục 5)
            var pageSize = forExport ? Math.Clamp(command.PageSize, 1, ExportPageSizeMax) : ReservationRules.EffectivePageSize(command.PageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var filter = await ListFilterAsync(command, keyword, businessNow, withStatus: true, withShortcuts: true, ct);
            filter.SortBy = string.IsNullOrEmpty(sortBy) ? "Id" : sortBy;
            filter.Ascending = !string.IsNullOrEmpty(sortBy) && ListStandard.IsAscending(command.SortType);
            filter.InHouseFirst = command.InHouseFirst == true && string.IsNullOrEmpty(sortBy);   // người dùng chọn cột sắp thì theo cột đó
            filter.Page = Math.Max(command.PageIndex, 1);
            filter.PageSize = pageSize;
            var (items, total) = await _reservations.SearchFilteredAsync(filter, ct);
            var rows = await ToDtosAsync(items, businessNow, ct, listFacts: true);
            return APIResponseWith<List<ReservationDTO>>.WithData(rows, total, pageSize, filter.Page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationDTO>>(ex); }
    }

    /// <summary>Cỡ trang tối đa khi bộ xuất của lõi đọc lặp trang (khớp <c>ExportService.ExportPageSize</c>).</summary>
    private const int ExportPageSizeMax = 1000;

    /// <summary>Cửa đọc cho bộ xuất Excel của lõi (<c>IExportService.ExportAsync</c>) — CÙNG bộ lọc và cột của lưới, chỉ khác cỡ trang (decisions #94.2 mục E).</summary>
    private sealed class ExportPages(ReservationService owner) : ISearchPagedService<ReservationDTO, ReservationSearchPagedCommand>
    {
        /// <inheritdoc />
        public Task<APIResponse<List<ReservationDTO>>> SearchPagedAsync(ReservationSearchPagedCommand command, CancellationToken ct = default) => owner.SearchCoreAsync(command, forExport: true, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hàng chip LỐI TẮT (decisions #94.2 — thay hàng chip Trạng thái; trạng thái lọc ở cột): CÙNG kiểm đầu vào và CÙNG bộ lọc của <see cref="SearchPagedAsync"/> (kể cả trạng thái của cột và tra cứu
    /// nâng cao) TRỪ lối tắt; «Tất cả» = tổng tập lọc, rồi Đến hôm nay · Đi hôm nay · Đang ở · Tạm giữ quá hạn · Còn nợ · Chưa xếp hôm nay (một đơn có thể ở nhiều lối tắt). Ngày hệ thống của khách sạn (VW-01); chưa có ⇒ ngày đồng hồ.
    /// [Side-effect] Chỉ đọc: VW-01 + VW-06 (đơn còn nợ) + hai câu của repository.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EReservationShortcut>>>> CountAsync(ReservationSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (CheckListInput(command, out var keyword) is { } inputError)
                return APIResponseWith<List<StatusCountDTO<EReservationShortcut>>>.WithMessage(false, inputError.Message, inputError.Field);
            var filter = await ListFilterAsync(command, keyword, (await BusinessClockAsync(ct)).Now, withStatus: true, withShortcuts: false, ct);
            filter.OwingIds = await OwingIdsAsync(ct);
            var (total, counts) = await _reservations.CountShortcutsAsync(filter, ct);
            var chips = new List<StatusCountDTO<EReservationShortcut>> { new() { Status = null, Count = total } };
            chips.AddRange(ShortcutOrder.Select(s => new StatusCountDTO<EReservationShortcut> { Status = s, Count = counts.GetValueOrDefault((int)s) }));
            return APIResponseWith<List<StatusCountDTO<EReservationShortcut>>>.StatusOk(chips);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EReservationShortcut>>>(ex); }
    }

    /// <summary>Id các đơn «Còn nợ» = cột «Tổng» &gt; 0 = số dư Folio theo bảng Transaction &gt; 0 (decisions #94.6 — VW-06 GetOwingReservationIdsAsync, MỘT câu gom).</summary>
    private async Task<IReadOnlyCollection<int>> OwingIdsAsync(CancellationToken ct) => await _folioBalance.GetOwingReservationIdsAsync(ct);

    /// <summary>Thứ tự chip lối tắt: Đến hôm nay · Đi hôm nay · Đang ở · Tạm giữ quá hạn · Còn nợ · Chưa xếp hôm nay (decisions #130 — thêm ở CUỐI).</summary>
    private static readonly EReservationShortcut[] ShortcutOrder =
        [EReservationShortcut.ArrivalToday, EReservationShortcut.DepartureToday, EReservationShortcut.InHouse, EReservationShortcut.OverdueHold, EReservationShortcut.Owing, EReservationShortcut.Unassigned];

    /// <summary>
    /// Hàm làm gì: kiểm ô lọc của danh sách đơn (R-06-01-5, -7) — từ khoá ≥ 2 ký tự sau khi cắt (≤ 100), hai khoảng ngày đủ hai đầu, không đảo, ≤ 366 ngày. Dùng CHUNG cho trang và hàng chip để hai lời gọi từ chối giống nhau.
    /// Tham số: <paramref name="command"/> — lệnh; <paramref name="keyword"/> — từ khoá đã cắt (null = không tìm). Trả về: lỗi đầu tiên (câu + tên trường) hoặc null. Tác dụng phụ: không.
    /// </summary>
    private static (string Message, string Field)? CheckListInput(ReservationSearchPagedCommand command, out string? keyword)
    {
        if (ReservationRules.CheckKeyword(command.Keyword, out keyword) is { } keywordError)
            return (keywordError, nameof(command.Keyword));
        if (ReservationRules.CheckKeyword(command.RoomCode, out _) is { } roomError)
            return (roomError, nameof(command.RoomCode));
        if (ReservationRules.CheckKeyword(command.GuestName, out _) is { } guestError)
            return (guestError, nameof(command.GuestName));
        if (ReservationRules.CheckKeyword(command.BookingName, out _) is { } bookingNameError)
            return (bookingNameError, nameof(command.BookingName));
        if (ReservationRules.CheckRange(command.ArrivalFrom, command.ArrivalTo) is { } arrivalError)
            return (arrivalError, nameof(command.ArrivalFrom));
        if (ReservationRules.CheckRange(command.DepartureFrom, command.DepartureTo) is { } departureError)
            return (departureError, nameof(command.DepartureFrom));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng bộ lọc chung của trang danh sách và hàng chip (CHƯA sắp / trang). Cột của đơn qua bộ tìm CHUẨN của lõi (<c>SearchBuilder.BuildPredicate</c> — ô lọc cột + «Tra cứu nâng cao»
    /// <c>Filter</c>; lõi ghi trạng thái áp / danh sách trường vào CHÍNH <paramref name="command"/> để tầng web điền <c>searchFilter</c> và chặn bộ lọc không áp được — decisions #94.1); ô Người đặt đổi
    /// sang khớp không dấu, ô Điện thoại có ≥ 2 chữ số đổi sang so dãy số (R-06-01-6) — hai ô này được TẠM gỡ khỏi lệnh lúc dựng rồi trả lại; tiêu chí trải bảng khác (từ khoá, số phòng, khách đang ở,
    /// hai khoảng ngày, tạm giữ quá hạn tại <paramref name="businessNow"/>, lối tắt theo NGÀY HỆ THỐNG — decisions #94.2) đi riêng. Tham số: <paramref name="withStatus"/> false ⇒ bỏ trạng thái; <paramref name="withShortcuts"/> false ⇒ bỏ lối tắt (Count);
    /// lối tắt «Còn nợ» bật ⇒ đọc VW-06 đơn còn nợ MỘT lần. Trả về: bộ lọc. Tác dụng phụ: ghi SearchState của lệnh; đọc VW-01 (ngày hệ thống).
    /// </summary>
    private async Task<ReservationSearchFilter> ListFilterAsync(ReservationSearchPagedCommand command, string? keyword, DateTime businessNow, bool withStatus, bool withShortcuts, CancellationToken ct)
    {
        var originalName = command.OrdererFullName;
        var name = string.IsNullOrWhiteSpace(originalName) ? null : originalName.Trim();
        var phone = command.OrdererPhone;
        var phoneDigits = ReservationRules.PhoneDigits(phone?.Trim());
        var status = command.Status;
        Expression<Func<Reservation, bool>> predicate;
        try
        {
            command.OrdererFullName = null;
            if (phoneDigits is not null) command.OrdererPhone = null;
            if (!withStatus) command.Status = null;
            predicate = SearchBuilder.BuildPredicate<Reservation, ReservationSearchPagedCommand>(command);
        }
        finally
        {
            (command.OrdererFullName, command.OrdererPhone, command.Status) = (originalName, phone, status);
        }

        var shortcuts = withShortcuts ? command.Shortcut?.Select(x => (int)x).Distinct().ToList() : null;
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date.Date ?? businessNow.Date;
        var owing = shortcuts?.Contains((int)EReservationShortcut.Owing) == true ? await OwingIdsAsync(ct) : (IReadOnlyCollection<int>)[];
        return new ReservationSearchFilter
        {
            Shortcuts = shortcuts, TodayKind = command.TodayKind is 1 or 2 ? command.TodayKind : null, SystemDate = systemDate, Now = businessNow, OwingIds = owing,
            Predicate = predicate, OrdererName = name, OrdererPhoneDigits = phoneDigits, RoomCode = Searchable(command.RoomCode), GuestName = Searchable(command.GuestName),
            BookingName = Searchable(command.BookingName),
            Keyword = keyword, PhoneDigits = ReservationRules.PhoneDigits(keyword),
            ArrivalFrom = command.ArrivalFrom?.ToDateTime(TimeOnly.MinValue), ArrivalTo = command.ArrivalTo?.ToDateTime(TimeOnly.MinValue),
            DepartureFrom = command.DepartureFrom?.ToDateTime(TimeOnly.MinValue), DepartureTo = command.DepartureTo?.ToDateTime(TimeOnly.MinValue),
            OverdueHoldAt = command.OnlyOverdueHold == true ? businessNow : null,
        };

        // Số phòng / tên khách / tên đặt phòng: cùng luật ô tìm (R-06-01-5) — đã cắt, từ 2 ký tự mới lọc (độ dài đã kiểm ở CheckListInput).
        static string? Searchable(string? text) => ReservationRules.CheckKeyword(text, out var word) is null ? word : null;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Nạp theo điều kiện trên repository có phạm vi ⇒ đơn khách sạn khác «Dữ liệu không tồn tại», không lộ (R-06-01-2). KHÔNG nạp phòng-đơn. <c>ReadOnly</c> khi đơn không còn Booked / Checkin (R-06-01-12).</remarks>
    public async Task<APIResponse<ReservationDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _reservations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (entity is null)
                return APIResponseWith<ReservationDetailDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var now = AppClock.Now;
            var system = await _timeSystem.GetAsync(ct);   // MỘT lần đọc: cờ «quá hạn» của đơn và mốc giờ của hộp khách (A-233)
            var dto = (await ToDtosAsync([entity], system is null ? now : ReservationActualTimeRules.BusinessNow(now, system.Date), ct))[0];   // [giờ-thật] chưa có ngày hệ thống ⇒ giờ thật (như BusinessClockAsync)
            var detail = new ReservationDetailDTO
            {
                TimeMarks = system is null ? null : ReservationActualTimeRules.Marks(now, system.Date),
                Id = dto.Id, BookingReference = dto.BookingReference, Status = dto.Status, PartnerId = dto.PartnerId, PartnerName = dto.PartnerName, PartnerGroupName = dto.PartnerGroupName,
                OrdererFullName = dto.OrdererFullName, OrdererPhone = dto.OrdererPhone, OrdererEmail = dto.OrdererEmail, BookingName = dto.BookingName, OnlineCode = dto.OnlineCode,
                RentalType = dto.RentalType, IsVisitors = dto.IsVisitors, IsHold = dto.IsHold, HoldUntil = dto.HoldUntil, IsHoldOverdue = dto.IsHoldOverdue, Note = dto.Note,
                Arrival = dto.Arrival, Departure = dto.Departure,   // dải đầu «Lưu trú» của hộp chi tiết (dev 2026-12-03: hiện «—» vì GetById bỏ sót)
                CreatedDate = dto.CreatedDate, CreatedUser = dto.CreatedUser, CreatedUserObject = dto.CreatedUserObject, UpdatedDate = dto.UpdatedDate, UpdatedUser = dto.UpdatedUser, UpdatedUserObject = dto.UpdatedUserObject,
                PartnerGroupId = entity.PartnerGroupId, PaymentId = entity.PaymentId, BookingStatusId = entity.BookingStatusId, OrdererCustomerId = entity.OrdererCustomerId,
                AutoMoveToMain = entity.AutoMoveToMain, IsBreakfast = entity.IsBreakfast, ColorVisitors = entity.ColorVisitors,
                ReadOnly = entity.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin),
                ExportLimit = (await CurrentHotelAsync(ct))?.MaxRoomsPerReservation ?? 100,
            };
            if (entity.PaymentId is { } paymentId)
                detail.PaymentName = (await _payments.FirstOrDefaultAsync(x => x.Id == paymentId, cancellationToken: ct))?.Name;
            if (entity.BookingStatusId is { } statusId)
                detail.BookingStatusName = (await _bookingStatuses.FirstOrDefaultAsync(x => x.Id == statusId, cancellationToken: ct))?.Name;
            detail.OrdererAnonymized = await OrdererAnonymizedAsync(entity, ct);
            return APIResponseWith<ReservationDetailDTO>.StatusOk(detail);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] MỘT truy vấn đếm theo khách sạn (R-06-01-10); chỉ hiển thị, không nhả phòng, không phát sự kiện.</remarks>
    public async Task<APIResponse<ReservationHoldAlertDTO>> GetOverdueHoldCount(CancellationToken ct = default)
    {
        try
        {
            return APIResponseWith<ReservationHoldAlertDTO>.StatusOk(new ReservationHoldAlertDTO { Count = await _reservations.CountOverdueHoldAsync((await BusinessClockAsync(ct)).Now, ct) });   // giờ NGHIỆP VỤ (#102 mục 5)
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationHoldAlertDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Lọc / sắp / phân trang ở máy chủ trên tập phòng-đơn của MỘT đơn (≤ CF-10 dòng); số đêm TÍNH RA (R-06-01-14). B6 (2026-12-03): <c>FolioBalance</c> = số dư Folio của phòng-đơn đọc VW-06 MỘT lần cho cả đơn (<c>GetOrderBalanceAsync</c>).</remarks>
    public async Task<APIResponse<List<ReservationRoomDTO>>> SearchRooms(ReservationRoomSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReservationRules.CheckPageSize(command.PageSize) is { } sizeError)
                return APIResponseWith<List<ReservationRoomDTO>>.WithMessage(false, sizeError, nameof(command.PageSize));
            if (CheckRoomListInput(command, out var keyword) is { } inputError)
                return APIResponseWith<List<ReservationRoomDTO>>.WithMessage(false, inputError.Message, inputError.Field);
            var context = await RoomListAsync(command, keyword, ct, withBalance: true);
            if (context is null)
                return APIResponseWith<List<ReservationRoomDTO>>.WithMessage(false, ReservationRules.MsgNotFound);

            var pageSize = ReservationRules.EffectivePageSize(command.PageSize);
            var page = Math.Max(command.PageIndex, 1);
            var ordered = ListStandard.IsAscending(command.SortType) || string.IsNullOrEmpty(command.SortBy) ? context.Rows.OrderBy(x => x.Id) : context.Rows.OrderByDescending(x => x.Id);
            var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return APIResponseWith<List<ReservationRoomDTO>>.WithData(paged, context.Rows.Count, pageSize, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationRoomDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationRoomCountsDTO>> GetRoomCounts(ReservationRoomSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (CheckRoomListInput(command, out var keyword) is { } inputError)
                return APIResponseWith<ReservationRoomCountsDTO>.WithMessage(false, inputError.Message, inputError.Field);
            var context = await RoomListAsync(command, keyword, ct);
            if (context is null)
                return APIResponseWith<ReservationRoomCountsDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var rows = context.Rows;
            return APIResponseWith<ReservationRoomCountsDTO>.StatusOk(new ReservationRoomCountsDTO
            {
                Total = rows.Count,
                Booked = rows.Count(x => x.Status == EReservationRoomStatus.Booked),
                Checkin = rows.Count(x => x.Status == EReservationRoomStatus.Checkin),
                Checkout = rows.Count(x => x.Status == EReservationRoomStatus.Checkout),
                CancelOrNoShow = rows.Count(x => x.Status is EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow),
                Cancel = rows.Count(x => x.Status == EReservationRoomStatus.Cancel), NoShow = rows.Count(x => x.Status == EReservationRoomStatus.NoShow),   // chip riêng của hộp chi tiết (2026-12-03)
                Unassigned = rows.Count(x => x.RoomId is null),
                NoGuest = rows.Count(x => x.GuestCount == 0 && !x.IsNonLodging),   // hội trường không bắt có khách ⇒ không tính là «chưa có khách» (A-186)
                Adults = rows.Sum(x => x.Adults), Childrens = rows.Sum(x => x.Childrens), Babies = rows.Sum(x => x.Babies),
                // #114b: danh mục ô lọc cột «Loại phòng» = loại CÓ trong đơn (cùng tập dòng — 0 truy vấn thêm)
                RoomTypes = rows.Where(x => x.RoomTypeId > 0).GroupBy(x => x.RoomTypeId)
                    .Select(g => new ReservationOptionDTO { Id = g.Key, Name = g.Select(x => x.RoomTypeName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n))?.Trim() ?? string.Empty })
                    .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Id).ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomCountsDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<ReservationRoomPriceDTO>>> GetRoomPrices(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            if (await FindRoomAsync(reservationRoomId, true, ct) is null)
                return APIResponseWith<List<ReservationRoomPriceDTO>>.WithMessage(false, ReservationRules.MsgNotFound);
            var rows = await _prices.GetAllAsync(x => x.ReservationRoomId == reservationRoomId && x.IsEffective, ct);
            return APIResponseWith<List<ReservationRoomPriceDTO>>.StatusOk(rows.OrderBy(x => x.Date)
                .Select(x => new ReservationRoomPriceDTO { Date = x.Date, Price = x.Price, IsNET = x.IsNET }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationRoomPriceDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dòng chưa rời trước, rồi dòng đã rời; dòng nhắc chỉ báo, không chặn (R-06-09-21); cảnh báo sức chứa mềm (R-06-09-28); số giấy tờ đầy đủ cho người core cho vào màn (D90).</remarks>
    public async Task<APIResponse<ReservationRoomGuestsDTO>> GetRoomGuests(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationRoomGuestsDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var lines = await _guests.GetAllAsync(x => x.ReservationRoomId == reservationRoomId, ct);
            var guests = await BuildGuestsAsync(room.HotelId, lines, ct);
            var present = guests.Where(x => x.CheckOutTime == null).ToList();
            var dto = new ReservationRoomGuestsDTO { ReservationRoomId = room.Id, Guests = guests, CanWrite = room.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin };
            var roomType = await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct);
            if (room.Status == EReservationRoomStatus.Booked && roomType?.IsNonLodging != true)   // loại Không lưu trú: Check-in không cần khách ⇒ không nhắc
            {
                var missing = present.Count(x => x.DocumentState == ReservationRules.DocMissing);
                dto.Hint = present.Count == 0 ? ReservationRules.MsgHintMissingGuest
                    : missing > 0 ? $"Có {missing} khách thiếu giấy tờ. Phòng-đơn chưa Check-in được cho tới khi bổ sung giấy tờ hoặc tick Không có giấy tờ." : null;
            }

            var capacity = roomType?.GuestNumber;
            dto.Capacity = capacity;   // FE hộp chi tiết đọc số, không bóc từ câu cảnh báo (2026-12-03)
            if (capacity is { } max && (present.Count > max || room.Adults + room.Childrens > max))
                dto.CapacityWarning = $"Số khách vượt sức chứa {max} của loại phòng";
            return APIResponseWith<ReservationRoomGuestsDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomGuestsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Người đặt có hồ sơ hoặc một khách ĐANG Ở có hạng <c>IsHighlighted</c> ⇒ mỗi khách một dòng; KHÔNG chặn, KHÔNG ảnh hưởng giá (R-06-01-18).</remarks>
    public async Task<APIResponse<List<ReservationVipGuestDTO>>> GetHighlightedGuests(int reservationId, CancellationToken ct = default)
    {
        try
        {
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<List<ReservationVipGuestDTO>>.WithMessage(false, ReservationRules.MsgNotFound);
            return APIResponseWith<List<ReservationVipGuestDTO>>.StatusOk(await VipGuestsAsync(reservation, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationVipGuestDTO>>(ex); }
    }

    /// <summary>Banner hạng cao của một đơn (người đặt + khách đang ở của mọi phòng-đơn).</summary>
    private async Task<List<ReservationVipGuestDTO>> VipGuestsAsync(Reservation reservation, CancellationToken ct)
    {
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var roomIds = rooms.Select(x => x.Id).ToList();
        var lines = roomIds.Count == 0 ? [] : await _guests.GetAllAsync(x => roomIds.Contains(x.ReservationRoomId) && x.CheckOutTime == null, ct);
        var ids = lines.Select(x => x.CustomerId).ToList();
        if (reservation.OrdererCustomerId is { } orderer)
            ids.Add(orderer);
        var customers = await LoadCustomersAsync(reservation.HotelId, ids, ct);
        var classIds = customers.Values.Select(x => Cell<int?>(x, "GuestClassId")).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        var classes = classIds.Count == 0 ? [] : (await _guestClasses.GetAllAsync(x => classIds.Contains(x.Id) && x.IsHighlighted, ct)).ToDictionary(x => x.Id, x => x.Name);

        var result = new List<ReservationVipGuestDTO>();
        void Add(int customerId, int? roomId, bool isOrderer)
        {
            if (!customers.TryGetValue(customerId, out var row) || Cell<int?>(row, "GuestClassId") is not { } classId || !classes.TryGetValue(classId, out var className))
                return;
            result.Add(new ReservationVipGuestDTO { CustomerId = customerId, FullName = Cell<string>(row, "FullName"), GuestClassName = className, ReservationRoomId = roomId, IsOrderer = isOrderer });
        }

        if (reservation.OrdererCustomerId is { } ordererId)
            Add(ordererId, null, true);
        foreach (var line in lines.OrderBy(x => x.Id))
            Add(line.CustomerId, line.ReservationRoomId, false);
        return result;
    }

    private sealed record RoomListContext(Reservation Reservation, List<ReservationRoomDTO> Rows);

    /// <summary>
    /// Hàm làm gì: kiểm ô lọc của bảng phòng-đơn MỘT đơn (R-06-01-5; #114 lọc trong cột) — từ khoá chung, Số phòng, Tên khách: cắt khoảng trắng, quá 100 ký tự ⇒ CÙNG câu lỗi
    /// <see cref="ReservationRules.MsgSearchLong"/> gắn ĐÚNG trường. Dùng CHUNG cho SearchRooms / GetPriceGrid / GetRoomCounts / ExportRooms (R-06-01-13: cùng tham số ⇒ cùng từ chối).
    /// Tham số: <paramref name="command"/> — lệnh; <paramref name="keyword"/> — từ khoá chung đã cắt (null = không tìm). Trả về: lỗi đầu tiên (câu + tên trường) hoặc null. Tác dụng phụ: không.
    /// </summary>
    private static (string Message, string Field)? CheckRoomListInput(ReservationRoomSearchCommand command, out string? keyword)
    {
        if (ReservationRules.CheckKeyword(command.Keyword, out keyword) is { } keywordError)
            return (keywordError, nameof(command.Keyword));
        if (ReservationRules.CheckKeyword(command.RoomCode, out _) is { } roomError)
            return (roomError, nameof(command.RoomCode));
        if (ReservationRules.CheckKeyword(command.GuestName, out _) is { } guestError)
            return (guestError, nameof(command.GuestName));
        return null;
    }

    /// <summary>Dựng danh sách phòng-đơn của một đơn đã lọc (VW-03); null khi đơn không còn / khách sạn khác.</summary>
    private async Task<RoomListContext?> RoomListAsync(ReservationRoomSearchCommand command, string? keyword, CancellationToken ct, bool withBalance = false)
    {
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == command.ReservationId, cancellationToken: ct);
        if (reservation is null)
            return null;

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var (rows, physical, lines, customers) = await BuildRoomRowsAsync(reservation, rooms, ct, withBalance);

        IEnumerable<ReservationRoomDTO> query = rows;
        if (command.Status is { } status) query = query.Where(x => x.Status == status);
        if (command.RoomTypeId is { } typeId) query = query.Where(x => x.RoomTypeId == typeId);
        if (command.FloorId is { } floorId) query = query.Where(x => x.RoomId is { } id && physical.TryGetValue(id, out var r) && r.FloorId == floorId);
        if (command.Unassigned == true) query = query.Where(x => x.RoomId is null);
        if (command.NoGuest == true) query = query.Where(x => x.GuestCount == 0 && !x.IsNonLodging);
        if (command.BlockedRoom == true) query = query.Where(x => x.NeedsReassign);
        if (keyword is not null)
            query = query.Where(x => Folded(x.RoomCode).Contains(Folded(keyword))
                || lines.Any(l => l.ReservationRoomId == x.Id && Folded(Cell<string>(customers.GetValueOrDefault(l.CustomerId), "FullName")).Contains(Folded(keyword))));
        // #114 — lọc trong cột: Số phòng / Tên khách ĐANG Ở, cùng luật ô tìm (đã cắt, từ 2 ký tự, khớp không dấu); độ dài đã kiểm ở CheckRoomListInput.
        if (ReservationRules.CheckKeyword(command.RoomCode, out var roomCode) is null && roomCode is not null)
            query = query.Where(x => Folded(x.RoomCode).Contains(Folded(roomCode)));
        if (ReservationRules.CheckKeyword(command.GuestName, out var guestName) is null && guestName is not null)
            query = query.Where(x => lines.Any(l => l.ReservationRoomId == x.Id && Folded(Cell<string>(customers.GetValueOrDefault(l.CustomerId), "FullName")).Contains(Folded(guestName))));
        return new RoomListContext(reservation, query.ToList());
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] A-146 (hộp con đọc phòng-đơn THEO ID thay vì tìm trong trang đã nạp): CÙNG DTO với một dòng của <see cref="SearchRooms"/> (cùng hàm dựng). Phòng-đơn khách sạn khác ⇒ <c>HotelAccessDeniedException</c>
    /// (bộ lọc trả 403) + «Dữ liệu không tồn tại»; không còn ⇒ «Dữ liệu không tồn tại». Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<ReservationRoomDTO>> GetRoom(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            if (!await _reservationRooms.ExistsInSameHotelAsync(reservationRoomId, ct))
                return APIResponseWith<ReservationRoomDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            var reservation = room is null ? null : await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, cancellationToken: ct);
            if (room is null || reservation is null)
                return APIResponseWith<ReservationRoomDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var (rows, _, _, _) = await BuildRoomRowsAsync(reservation, [room], ct, withBalance: true);
            return APIResponseWith<ReservationRoomDTO>.StatusOk(rows[0]);
        }
        catch (HotelAccessDeniedException)
        {
            return APIResponseWith<ReservationRoomDTO>.WithMessage(false, ReservationRules.MsgNotFound);   // HotelScopeViolationFilter đổi thành 403
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomDTO>(ex); }
    }

    /// <summary>
    /// Dựng dòng bảng Danh sách phòng (VW-03) cho các phòng-đơn của MỘT đơn — dùng chung cho <see cref="SearchRooms"/> / Xuất / <see cref="GetRoom"/>. Cờ «cần xếp lại» đọc khoá phòng THEO LÔ
    /// (<see cref="IReservationAvailability.FindBlockedRoomIdsAsync"/> một lần cho mỗi khoảng ngày khác nhau — không N+1 theo phòng-đơn; A-146, review R1 minor).
    /// Trả về: dòng (Id tăng dần) + phòng vật lý / dòng khách / hồ sơ khách đã nạp (để lọc).
    /// </summary>
    private async Task<(List<ReservationRoomDTO> Rows, Dictionary<int, Room> Physical, List<ReservationRoomCustomer> Lines, Dictionary<int, CustomerDirectoryRowDTO> Customers)> BuildRoomRowsAsync(
        Reservation reservation, IReadOnlyCollection<ReservationRoom> rooms, CancellationToken ct, bool withBalance = false)
    {
        var roomIds = rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var physical = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var typeIds = rooms.Select(x => x.RoomTypeId).Distinct().ToList();
        var types = (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var floorIds = physical.Values.Select(x => x.FloorId).Distinct().ToList();
        var floors = floorIds.Count == 0 ? [] : (await _floors.GetAllAsync(x => floorIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var allIds = rooms.Select(x => x.Id).ToList();
        var lines = allIds.Count == 0 ? [] : await _guests.GetAllAsync(x => allIds.Contains(x.ReservationRoomId) && x.CheckOutTime == null, ct);
        var customers = await LoadCustomersAsync(reservation.HotelId, lines.Select(x => x.CustomerId), ct);
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
        // B6 (2026-12-03): số dư Folio của từng phòng-đơn — VW-06 MỘT lần cho cả đơn (không N+1); chỉ khi màn cần (SearchRooms / GetRoom / lưới giá), không cho đếm / xuất.
        // #113 (2026-12-05): «Tiền DV» / «Đã TT» / tiền phòng đã ghi của Folio phòng-đơn = RoomMoney của CÙNG kết quả VW-06 (cùng lần đọc — không thêm truy vấn; quy ước #94.6, Folio chung không thuộc phòng nào).
        var order = withBalance && rooms.Count > 0 ? await _folioBalance.GetOrderBalanceAsync(reservation.Id, null, ct) : null;
        var folioBalances = order?.Folios.Where(x => x.FolioReservationRoomId is not null).ToDictionary(x => x.FolioReservationRoomId!.Value, x => x.Balance);
        var roomMoney = order?.RoomMoney;

        // Phòng-đơn Booked đã gán phòng đang Sử dụng: khoá hiệu lực đọc theo LÔ, một lần mỗi khoảng [nhận, trả) khác nhau (các phòng-đơn của một đơn thường cùng khoảng).
        var blocked = new HashSet<int>();
        if (systemDate is { } today)
            foreach (var span in rooms.Where(x => x is { Status: EReservationRoomStatus.Booked, RoomId: { } id } && physical.TryGetValue(id, out var p) && p.Status)
                         .GroupBy(x => (x.CheckInTime, x.CheckOutTime)))
            {
                var hit = await _availability.FindBlockedRoomIdsAsync(span.Select(x => x.RoomId!.Value).Distinct().ToList(), span.Key.CheckInTime, span.Key.CheckOutTime, today, ct);
                blocked.UnionWith(span.Where(x => hit.Contains(x.RoomId!.Value)).Select(x => x.Id));
            }

        var rows = new List<ReservationRoomDTO>();
        foreach (var room in rooms.OrderBy(x => x.Id))
        {
            physical.TryGetValue(room.RoomId ?? 0, out var actual);
            var present = lines.Where(x => x.ReservationRoomId == room.Id).OrderBy(x => x.CheckInTime).ThenBy(x => x.Id).ToList();
            var needs = false;
            if (room is { Status: EReservationRoomStatus.Booked, RoomId: not null } && actual is not null)
                needs = !actual.Status || blocked.Contains(room.Id);
            var money = roomMoney?.GetValueOrDefault(room.Id);   // phòng-đơn chưa có giao dịch hiệu lực ⇒ 0 / 0 / 0 (như số dư)
            rows.Add(new ReservationRoomDTO
            {
                Id = room.Id, ReservationId = room.ReservationId, RoomTypeId = room.RoomTypeId, RoomTypeName = types.GetValueOrDefault(room.RoomTypeId)?.Name,
                IsNonLodging = types.GetValueOrDefault(room.RoomTypeId)?.IsNonLodging == true,
                RoomId = room.RoomId, RoomCode = actual?.Code, FloorName = actual is null ? null : floors.GetValueOrDefault(actual.FloorId), Status = room.Status, RentalType = room.RentalType,
                CheckInTime = room.CheckInTime, CheckOutTime = room.CheckOutTime, Nights = ReservationRules.Nights(room.RentalType, room.CheckInTime, room.CheckOutTime),
                Adults = room.Adults, Childrens = room.Childrens, Babies = room.Babies, IsBreakfast = room.IsBreakfast, Note = room.Note, IsDefaultPrice = room.IsDefaultPrice, Price = room.Price,
                ActualCheckInTime = room.ActualCheckInTime, StatusDateSystem = room.StatusDateSystem, GuestCount = present.Count,
                RepresentativeGuestName = present.Count == 0 ? null : Cell<string>(customers.GetValueOrDefault(present[0].CustomerId), "FullName"),
                NeedsReassign = needs, FolioBalance = folioBalances is null ? null : folioBalances.GetValueOrDefault(room.Id, 0m), ActualCheckOutTime = room.ActualCheckOutTime, UpdatedDate = room.UpdatedDate,
                // #113: «Đã TT» = thu ghi âm ĐỔI DẤU thành số dương (0m − x: không «−0»); null khi không đọc số dư (đếm / xuất)
                FolioCharges = roomMoney is null ? null : money?.Charges ?? 0m, FolioPaid = roomMoney is null ? null : 0m - (money?.Paid ?? 0m), FolioRoomPosted = roomMoney is null ? null : money?.RoomPosted ?? 0m,
            });
        }

        return (rows, physical, lines.ToList(), customers);
    }

    /// <summary>
    /// Hàm làm gì: người đặt của đơn đã ẩn danh hoá chưa (A-146) — bản sao trên đơn đã bị che theo EV-24 (cùng điều kiện <c>ReservationCustomerErasureHandler</c> dùng), hoặc hồ sơ VW-09 của
    /// <c>OrdererCustomerId</c> mang <c>IsAnonymized</c>. Trả về: true khi đã ẩn danh. Tác dụng phụ: tối đa một lần đọc VW-09.
    /// </summary>
    private async Task<bool> OrdererAnonymizedAsync(Reservation reservation, CancellationToken ct)
    {
        if (reservation.OrdererFullName == CustomerRules.AnonymizedLabel && reservation.OrdererPhone is null && reservation.OrdererEmail is null)
            return true;
        if (reservation.OrdererCustomerId is not { } customerId)
            return false;
        var found = await LoadCustomersAsync(reservation.HotelId, [customerId], ct);
        return found.TryGetValue(customerId, out var row) && Cell<bool>(row, "IsAnonymized");
    }

    /// <summary>Chữ thường, bỏ dấu tiếng Việt (so khớp không phân biệt hoa thường và dấu).</summary>
    private static string Folded(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
        var chars = normalized.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark);
        return new string(chars.ToArray()).Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
    }

    /// <summary>
    /// Gắn tên đối tác, nhóm, người tạo / sửa và cờ tạm giữ quá hạn cho một trang đơn. <paramref name="listFacts"/> (chỉ SearchPaged — dev 2026-12-03, R-06-01-9): thêm Nguồn đặt phòng, số phòng · khách,
    /// tiền phòng dự kiến và số dư Folio — số lệnh SQL KHÔNG tăng theo số dòng (mỗi loại MỘT lần đọc theo lô cho cả trang).
    /// </summary>
    private async Task<List<ReservationDTO>> ToDtosAsync(IReadOnlyCollection<Reservation> items, DateTime businessNow, CancellationToken ct, bool listFacts = false)
    {
        var partnerIds = items.Select(x => x.PartnerId).Distinct().ToList();
        var groupIds = items.Select(x => x.PartnerGroupId).Distinct().ToList();
        var partners = partnerIds.Count == 0 ? [] : (await _partners.GetAllAsync(x => partnerIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var groups = groupIds.Count == 0 ? [] : (await _partnerGroups.GetAllAsync(x => groupIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var ids = items.Select(x => x.Id).ToList();
        var roomRows = ids.Count == 0 ? [] : await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId), ct);
        var stays = roomRows.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => (From: g.Min(r => r.CheckInTime), To: g.Max(r => r.CheckOutTime)));
        var facts = listFacts ? await ListFactsAsync(items, roomRows, ct) : null;
        var rows = items.Select(x => new ReservationDTO
        {
            Id = x.Id, BookingReference = x.BookingReference, Status = x.Status, PartnerId = x.PartnerId, PartnerName = partners.GetValueOrDefault(x.PartnerId),
            PartnerGroupName = groups.GetValueOrDefault(x.PartnerGroupId), OrdererFullName = x.OrdererFullName, OrdererPhone = x.OrdererPhone, OrdererEmail = x.OrdererEmail,
            BookingName = x.BookingName, OnlineCode = x.OnlineCode, RentalType = x.RentalType, IsVisitors = x.IsVisitors, IsHold = x.IsHold, HoldUntil = x.HoldUntil,
            Arrival = stays.TryGetValue(x.Id, out var stay) ? stay.From : null, Departure = stays.TryGetValue(x.Id, out var stay2) ? stay2.To : null,
            IsHoldOverdue = x.IsHold && x.Status == EReservationRoomStatus.Booked && x.HoldUntil is { } until && until <= businessNow, Note = x.Note,
            CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, UpdatedDate = x.UpdatedDate, UpdatedUser = x.UpdatedUser,
        }).ToList();
        if (facts is not null)
        {
            foreach (var row in rows)
            {
                var fact = facts.GetValueOrDefault(row.Id);
                (row.BookingStatusName, row.RoomCount, row.GuestCount, row.FolioBalance) = (fact.BookingStatusName, fact.RoomCount, fact.GuestCount, fact.FolioBalance);
                row.RoomCodes = [.. fact.RoomCodes ?? []];   // decisions #130: dòng phụ «Phòng · Khách» của cột Lưu trú
                row.UnassignedRoomCount = fact.UnassignedRoomCount;
                (row.IsArrivalToday, row.IsDepartureToday) = (fact.ArrivalToday, fact.DepartureToday);
                // Khối tiền theo bảng Transaction (decisions #94.6) — MÁY CHỦ tính, FE không cộng trừ; cột tiền phòng dự kiến đã bỏ theo dev 2026-12-04.
                (row.ServiceAmount, row.RoomPostedAmount) = (fact.Money.Charges, fact.Money.RoomPosted);
                (row.PaidAmount, row.DepositAmount, row.ReceivableAmount) = (fact.Money.Paid, fact.Money.Deposit, fact.Money.Receivable);
                row.TotalAmount = row.ServiceAmount + row.PaidAmount;
                row.StatusName = row.Status.ToDisplayName();
            }
        }

        await _userMapping.MapUserObjectsAsync<ReservationDTO, MinApplicationUserDTO>(rows);
        return rows;
    }

    /// <summary>Cột thêm của MỘT dòng danh sách đơn (dev 2026-12-03).</summary>
    private readonly record struct ReservationListFact(string? BookingStatusName, int RoomCount, int GuestCount, decimal FolioBalance, bool ArrivalToday, bool DepartureToday, FolioListMoney Money, IReadOnlyList<string> RoomCodes, int UnassignedRoomCount);

    /// <summary>
    /// Hàm làm gì: tính cột thêm của danh sách đơn cho CẢ TRANG (dev 2026-12-03 / 04, R-06-01-9) — Nguồn đặt phòng, số phòng-đơn còn hiệu lực + khách dự kiến, dấu Đến / Đi hôm nay (ngày hệ thống), số dư Folio (VW-06)
    /// và khối tiền theo bảng Transaction (VW-06 GetListMoneyAsync — decisions #94.6; cột tiền phòng dự kiến đã bỏ theo dev 2026-12-04).
    /// Tham số: <paramref name="items"/> — trang đơn; <paramref name="roomRows"/> — MỌI phòng-đơn của trang (đã đọc một lần); <paramref name="ct"/> — token huỷ.
    /// Trả về: «Id đơn → cột thêm». Tác dụng phụ: số lần đọc theo lô CỐ ĐỊNH (nguồn đặt phòng, mã phòng đã gán của cả trang, VW-06 hai lần, VW-01) — không phụ thuộc số dòng (không N+1).
    /// </summary>
    private async Task<Dictionary<int, ReservationListFact>> ListFactsAsync(IReadOnlyCollection<Reservation> items, IReadOnlyCollection<ReservationRoom> roomRows, CancellationToken ct)
    {
        if (items.Count == 0)
            return [];
        var statusIds = items.Where(x => x.BookingStatusId is not null).Select(x => x.BookingStatusId!.Value).Distinct().ToList();
        var sources = statusIds.Count == 0 ? [] : (await _bookingStatuses.GetAllAsync(x => statusIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);

        var balances = await _folioBalance.GetOrderBalancesAsync([.. items.Select(x => x.Id)], ct);
        var money = await _folioBalance.GetListMoneyAsync([.. items.Select(x => x.Id)], ct);
        var day = (await _timeSystem.GetAsync(ct))?.Date.Date ?? AppClock.Now.Date;   // dấu «Đến / Đi hôm nay» theo NGÀY HỆ THỐNG (decisions #94.2 mục C); [giờ-thật] chỉ khi chưa có ngày hệ thống

        var byOrder = roomRows.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.ToList());
        // Mã phòng đã gán (decisions #130): MỘT lần đọc bảng Room cho cả trang — số phòng khác nhau ≤ số phòng của khách sạn, không theo số dòng (không N+1).
        var assignedIds = byOrder.Values.SelectMany(ReservationListRooms.Counted).Where(r => r.RoomId is not null).Select(r => r.RoomId!.Value).Distinct().ToList();
        var codeOf = assignedIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => assignedIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        return items.ToDictionary(x => x.Id, x =>
        {
            var rooms = byOrder.GetValueOrDefault(x.Id) ?? [];
            var counted = ReservationListRooms.Counted(rooms);   // đơn đã Huỷ / NoShow hết ⇒ vẫn hiện quy mô đơn đã đặt [AI-PROPOSED decisions #94]
            var (roomCodes, unassigned) = ReservationListRooms.Summarize(rooms, codeOf);
            return new ReservationListFact(
                x.BookingStatusId is { } sourceId ? sources.GetValueOrDefault(sourceId) : null,
                counted.Count, counted.Sum(r => r.Adults + r.Childrens),
                balances.GetValueOrDefault(x.Id),
                rooms.Any(r => r.Status == EReservationRoomStatus.Booked && r.CheckInTime.Date == day),
                rooms.Any(r => r.Status == EReservationRoomStatus.Checkin && r.CheckOutTime.Date == day),
                money.GetValueOrDefault(x.Id) ?? new FolioListMoney(0, 0, 0, 0, 0),
                roomCodes, unassigned);
        });
    }
}
