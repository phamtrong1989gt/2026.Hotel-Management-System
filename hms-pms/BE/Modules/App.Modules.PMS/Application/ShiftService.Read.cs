using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Mapster;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    private static readonly string[] _sortableShiftFields = ["Id", "OpenedAt", "ClosedAt", "OpeningCash", "Status"];

    private static readonly string[] _sortableRequestFields = ["Id", "CreatedDate", "Status"];
    private static readonly StringComparer _userNameOrder = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-01-29 / 30 / 31: ca chưa đóng của CHÍNH người đăng nhập; KHÔNG trả số tiền mặt phải có trong két / tổng thu / chi / chênh lệch (đọc ở <c>GetCloseSheet</c>). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftCurrentDTO>> GetCurrent(CancellationToken ct = default)
    {
        try
        {
            var shift = await FindMyUnclosedAsync(ct);
            if (shift is null)
                return APIResponseWith<ShiftCurrentDTO>.StatusOk(new ShiftCurrentDTO());

            var setting = await GetSettingRowAsync(false, ct);
            var now = AppClock.Now;
            var maxHours = ShiftRules.MaxHours(setting);
            var dto = new ShiftCurrentDTO
            {
                HasShift = true, ShiftId = shift.Id, Status = shift.Status, OpenedAt = shift.OpenedAt, BusinessDate = shift.BusinessDate, OpenMinutes = (int)Math.Max(0, (now - shift.OpenedAt).TotalMinutes),
                OpeningCash = shift.OpeningCash, ShiftDefinitionId = shift.ShiftDefinitionId, IsOverdue = ShiftRules.IsOverdue(shift.OpenedAt, now, maxHours), MaxShiftHours = maxHours,
                RecountCount = shift.RecountCount, MaxRecountCount = setting?.MaxRecountCount, HasViewedDifference = shift.LastViewedCountedCash is not null,
            };
            dto.PendingPayoutCount = await PendingPayoutCountAsync(shift.Id, ct);
            if (shift.ShiftDefinitionId is { } definitionId)
                dto.ShiftDefinitionName = (await _definitions.FirstOrDefaultAsync(x => x.Id == definitionId, cancellationToken: ct))?.Name;
            if (shift.Status == EShiftStatus.PendingClose
                && await _closeRequests.FirstOrDefaultAsync(x => x.ShiftId == shift.Id && x.Status == EShiftCloseRequestStatus.Pending, cancellationToken: ct) is { } request)
            {
                dto.CloseRequestId = request.Id;
                dto.RequestCountedCash = request.CountedCash;
                dto.RequestDifferenceReason = request.DifferenceReason;
                dto.RequestCloseNote = request.CloseNote;
                dto.RequestCreatedDate = request.CreatedDate;
                dto.RequestBusinessDate = request.BusinessDate;
            }

            return APIResponseWith<ShiftCurrentDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCurrentDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-02-8: CHỈ ca đang mở của CHÍNH người đăng nhập (không nhận mã ca từ máy khách); số tính lại từ sổ giao dịch và khoản nộp két / chi. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftCloseSheetDTO>> GetCloseSheet(CancellationToken ct = default)
    {
        try
        {
            var shift = await FindMyUnclosedAsync(ct);
            if (shift is null)
                return APIResponseWith<ShiftCloseSheetDTO>.WithMessage(false, ShiftRules.MsgNoOpenShift);
            if (shift.Status != EShiftStatus.Open)
                return APIResponseWith<ShiftCloseSheetDTO>.WithMessage(false, ShiftRules.MsgStateFallback);

            var cash = await ComputeCashAsync(shift, ct);
            var setting = await GetSettingRowAsync(false, ct);
            int[] ids = [shift.Id];
            return APIResponseWith<ShiftCloseSheetDTO>.StatusOk(new ShiftCloseSheetDTO
            {
                ShiftId = shift.Id, OpeningCash = shift.OpeningCash, TotalCashIn = cash.Aggregate.CashIn, TotalCashOut = cash.Aggregate.CashOut,
                TotalDrop = cash.Drop, TotalPayout = cash.Payout, ExpectedCash = cash.Expected, DifferenceThreshold = setting?.DifferenceThreshold,
                CashInCount = cash.Aggregate.CashInCount, CashOutCount = cash.Aggregate.CashOutCount,
                DropCount = await _cashMovements.CountAsync(ShiftMovementTotals.Drop(ids), ct),
                PayoutCount = await _cashMovements.CountAsync(ShiftMovementTotals.Payout(ids), ct),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCloseSheetDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-01-9…15: số bàn giao theo CF-44; ca chọn sẵn theo giờ máy chủ (ca thường: Start ≤ H &lt; End; qua nửa đêm: H ≥ Start hoặc H &lt; End; nhiều ca ⇒ ca đứng đầu theo Order → StartTime → Id). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftOpenContextDTO>> GetOpenContext(CancellationToken ct = default)
    {
        try
        {
            var me = _currentUser.UserId;
            var setting = await GetSettingRowAsync(false, ct);
            var shared = ShiftRules.IsSharedDrawer(setting);
            var now = AppClock.Now;
            var dto = new ShiftOpenContextDTO { SharedCashDrawer = shared, ServerTime = now };

            var source = await HandoverSourceAsync(me, shared, ct);
            dto.SuggestedOpeningCash = source?.CountedCash;
            if (shared && source is not null)
            {
                dto.SuggestedFromUserName = NameOf(await UserNamesAsync([source.UserId], ct), source.UserId);
                dto.SuggestedFromClosedAt = source.ClosedAt;
            }

            var own = await FindMyUnclosedAsync(ct);
            if (own is not null)
            {
                dto.BlockedCode = ShiftRules.CodeAlreadyOpen;
                dto.BlockedMessage = ShiftRules.AlreadyOpenMessage(own.OpenedAt);
            }
            else if (shared)
            {
                var others = await _shifts.SearchTopAsync(1, x => x.UserId != me && x.Status != EShiftStatus.Closed, q => q.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id), cancellationToken: ct);
                if (others.FirstOrDefault() is { } other)
                {
                    dto.BlockedCode = ShiftRules.CodeSharedDrawerBusy;
                    dto.BlockedMessage = ShiftRules.SharedDrawerMessage(NameOf(await UserNamesAsync([other.UserId], ct), other.UserId), other.OpenedAt);
                }
            }

            var definitions = (await _definitions.GetAllAsync(x => x.IsActive, ct)).OrderBy(x => x.Order).ThenBy(x => x.StartTime).ThenBy(x => x.Id).ToList();
            dto.Definitions = definitions.Select(x => new ShiftDefinitionOptionDTO { Id = x.Id, Name = x.Name, StartTime = x.StartTime, EndTime = x.EndTime }).ToList();
            var hour = TimeOnly.FromDateTime(now);
            dto.PreselectedDefinitionId = definitions.FirstOrDefault(x => Contains(x.StartTime, x.EndTime, hour))?.Id;
            return APIResponseWith<ShiftOpenContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftOpenContextDTO>(ex); }
    }

    /// <summary>Ca chứa giờ H (R-10-01-15): ca thường Start ≤ H &lt; End; ca qua nửa đêm H ≥ Start hoặc H &lt; End.</summary>
    public static bool Contains(TimeOnly start, TimeOnly end, TimeOnly hour)
        => start < end ? start <= hour && hour < end : hour >= start || hour < end;

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-05-3…11 + D1: khoảng ngày theo <c>OpenedAt</c> chỉ áp cho ca đã đóng (ca chưa đóng luôn hiện và đứng đầu), người dùng, trạng thái, «Bộ lọc nâng cao» (D6); 50 / tối đa 100. Số tiền kỳ vọng / đếm / chênh lệch là cột ĐÃ LƯU lúc đóng nên ca chưa đóng để trống; <c>FirstCountedCash</c> của ca chưa đóng bị ẩn với chính chủ ca. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftDTO>>> SearchPagedAsync(ShiftSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var filter = ShiftSearchFilter.Build(command, withStatus: true);   // TRƯỚC mọi nhánh trả lỗi: lõi cần trạng thái bộ lọc của lệnh để từ chối đúng cách
            if (SearchError(command) is { } error)
                return APIResponseWith<List<ShiftDTO>>.WithMessage(false, error.Message, error.Field);

            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableShiftFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _shifts.SearchPagedAsync(
                Math.Max(command.PageIndex, 1), ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize),
                filter, q => ShiftSearchFilter.Order(q, sortBy, ascending), cancellationToken: ct);
            var result = await _response.WithSearchPaged<Shift, ShiftDTO>(data);
            if (result.Data is { Count: > 0 } rows)
            {
                var setting = await GetSettingRowAsync(false, ct);
                await HydrateAsync(rows, ShiftRules.MaxHours(setting), ct);
            }

            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hàng chip trạng thái theo MỌI bộ lọc của lưới TRỪ trạng thái (StatusCountBuilder của lõi; thứ tự Đang mở · Chờ duyệt đóng · Đã đóng); cùng điều kiện ngày D1 và «Bộ lọc nâng cao». [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EShiftStatus>>>> Count(ShiftSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var filter = ShiftSearchFilter.Build(command, withStatus: false);
            if (SearchError(command) is { } error)
                return APIResponseWith<List<StatusCountDTO<EShiftStatus>>>.WithMessage(false, error.Message, error.Field);
            var counts = await _shifts.CountByStatusAsync(filter, ct);
            var chips = StatusCountBuilder.Build(counts, [EShiftStatus.Open, EShiftStatus.PendingClose, EShiftStatus.Closed]);
            return APIResponseWith<List<StatusCountDTO<EShiftStatus>>>.StatusOk(chips);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EShiftStatus>>>(ex); }
    }

    /// <summary>Câu từ chối bộ lọc sai (trạng thái / người dùng ngoài miền, khoảng ngày ngược), null khi hợp lệ.</summary>
    private static (string Message, string? Field)? SearchError(ShiftSearchPagedCommand command)
    {
        if (command.Status is > 2 || command.CloseKind is > 1 || command.UserId is <= 0 || command.Id is <= 0)
            return (ShiftRules.MsgFilterInvalid, null);
        if (command.ClosedAtFrom is { } closedFrom && command.ClosedAtTo is { } closedTo && closedTo < closedFrom)
            return (ShiftRules.MsgDateRange, nameof(command.ClosedAtTo));
        if (command.OpenedAtFrom is { } from && command.OpenedAtTo is { } to && to < from)
            return (ShiftRules.MsgDateRange, nameof(command.OpenedAtTo));
        return null;
    }

    /// <summary>Gắn tên người (chủ ca qua ánh xạ, người duyệt / người đóng qua bì), cờ quá giờ và áp đếm mù (R-10-05-9).</summary>
    private async Task HydrateAsync(List<ShiftDTO> rows, int maxHours, CancellationToken ct)
    {
        await _userMapping.MapUserObjectsAsync<ShiftDTO, MinApplicationUserDTO>(rows);
        var names = await UserNamesAsync(rows.SelectMany(x => new[] { x.ApprovedByUserId, x.ClosedByUserId }).Where(x => x.HasValue).Select(x => x!.Value), ct);
        var me = _currentUser.UserId;
        var now = AppClock.Now;
        foreach (var row in rows)
        {
            row.ApprovedByName = row.ApprovedByUserId is null ? null : NameOf(names, row.ApprovedByUserId);
            row.ClosedByName = row.ClosedByUserId is null ? null : NameOf(names, row.ClosedByUserId);
            if (row.Status == EShiftStatus.Closed)
                continue;
            row.IsOverdue = ShiftRules.IsOverdue(row.OpenedAt, now, maxHours);
            row.ExpectedCash = row.CountedCash = row.Difference = null;
            if (row.UserId == me)
                row.FirstCountedCash = null;   // đếm mù: chính chủ ca không nhận số đếm lần đầu của ca chưa đóng
        }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-05-28 + A-108 (1): chủ ca của ca chưa đóng bị từ chối (số tiền ẩn); ca phải thuộc khách sạn này (khách sạn khác ⇒ «Dữ liệu không tồn tại»); sắp giờ ghi tăng dần; 50 / tối đa 100. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftTransactionDTO>>> SearchTransactionsAsync(ShiftTransactionSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var shiftId = command.ShiftId ?? 0;
            var shift = shiftId > 0 ? await _shifts.FirstOrDefaultAsync(x => x.Id == shiftId, cancellationToken: ct) : null;
            if (shift is null)
                return APIResponseWith<List<ShiftTransactionDTO>>.WithMessage(false, ResponseMessages.NotFound);
            // A-108 (1): chủ ca của ca CHƯA ĐÓNG không nhận danh sách giao dịch (tổng của các dòng tiền mặt = cấu thành của tiền kỳ vọng) — cùng cờ NumbersHidden của báo cáo.
            if (shift.Status != EShiftStatus.Closed && shift.UserId == _currentUser.UserId)
                return APIResponseWith<List<ShiftTransactionDTO>>.WithMessage(false, ShiftRules.MsgTransactionsHidden);
            var size = ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize);
            return await _cash.ListAsync(shiftId, Math.Max(command.PageIndex, 1), size, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftTransactionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ người CÓ CA ở khách sạn đang làm việc, chỉ mã và tên hiển thị; <paramref name="key"/> tìm không phân biệt hoa thường và dấu. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftUserLookupDTO>>> SearchUsersAsync(string? key, CancellationToken ct = default)
    {
        try
        {
            var names = await UserNamesAsync(await _shifts.GetUserIdsAsync(ct), ct);
            var wanted = GuestReportMath.Fold(key);
            var users = names.Where(x => wanted.Length == 0 || GuestReportMath.Fold(x.Value).Contains(wanted, StringComparison.Ordinal))
                .OrderBy(x => x.Value, _userNameOrder).ThenBy(x => x.Key)
                .Select(x => new ShiftUserLookupDTO { Id = x.Key, DisplayName = x.Value })
                .ToList();
            return new APIResponse<List<ShiftUserLookupDTO>> { Status = true, Data = users };
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftUserLookupDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-03-17…20: lọc trạng thái / ca; mặc định <c>CreatedDate</c> tăng dần; với dòng của CHÍNH người xem KHÔNG trả <c>ExpectedCash</c> / <c>Difference</c>. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftCloseRequestDTO>>> SearchCloseRequestsAsync(ShiftCloseRequestSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (CloseRequestError(command) is { } error)
                return APIResponseWith<List<ShiftCloseRequestDTO>>.WithMessage(false, error.Message, error.Field);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableRequestFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            var data = await _closeRequests.SearchPagedAsync(
                Math.Max(command.PageIndex, 1), ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize),
                CloseRequestFilter(command, withStatus: true),
                q => string.IsNullOrEmpty(sortBy) ? q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id) : (ascending ? q.OrderByDynamic(sortBy, true) : q.OrderByDynamic(sortBy, false)).ThenBy(x => x.Id),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<ShiftCloseRequest, ShiftCloseRequestDTO>(data);
            if (result.Data is { Count: > 0 } rows)
                await HydrateRequestsAsync(rows, ct);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftCloseRequestDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hàng chip trạng thái của hộp «Chờ duyệt»: cùng bộ lọc với danh sách TRỪ trạng thái; thứ tự Chờ duyệt · Đã duyệt · Từ chối · Đã rút. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EShiftCloseRequestStatus>>>> CountCloseRequestsAsync(ShiftCloseRequestSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (CloseRequestError(command) is { } error)
                return APIResponseWith<List<StatusCountDTO<EShiftCloseRequestStatus>>>.WithMessage(false, error.Message, error.Field);
            var counts = await _closeRequests.CountByStatusAsync(CloseRequestFilter(command, withStatus: false), ct);
            var chips = StatusCountBuilder.Build(counts, [EShiftCloseRequestStatus.Pending, EShiftCloseRequestStatus.Approved, EShiftCloseRequestStatus.Rejected, EShiftCloseRequestStatus.Withdrawn]);
            return APIResponseWith<List<StatusCountDTO<EShiftCloseRequestStatus>>>.StatusOk(chips);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EShiftCloseRequestStatus>>>(ex); }
    }

    /// <summary>Câu từ chối bộ lọc sai của yêu cầu đóng ca (trạng thái / ca / người gửi ngoài miền, khoảng ngày ngược), null khi hợp lệ.</summary>
    private static (string Message, string? Field)? CloseRequestError(ShiftCloseRequestSearchPagedCommand command)
    {
        if (command.Status is > 3 || command.ShiftId is <= 0 || command.UserId is <= 0)
            return (ShiftRules.MsgFilterInvalid, null);
        if (command.CreatedDateFrom is { } first && command.CreatedDateTo is { } last && last < first)
            return (ShiftRules.MsgDateRange, nameof(command.CreatedDateTo));
        return null;
    }

    /// <summary>Điều kiện lọc yêu cầu đóng ca, dùng chung cho danh sách và số đếm trên chip. Ngày gửi = ngày hệ thống lúc gửi; yêu cầu cũ chưa có ⇒ ngày thật.</summary>
    private static System.Linq.Expressions.Expression<Func<ShiftCloseRequest, bool>> CloseRequestFilter(ShiftCloseRequestSearchPagedCommand command, bool withStatus)
    {
        var status = withStatus && command.Status is { } s ? (EShiftCloseRequestStatus?)(EShiftCloseRequestStatus)s : null;
        var shiftId = command.ShiftId;
        var userId = command.UserId;
        var sentFrom = command.CreatedDateFrom?.ToDateTime(TimeOnly.MinValue);
        var sentBefore = command.CreatedDateTo?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return x => (status == null || x.Status == status) && (shiftId == null || x.ShiftId == shiftId) && (userId == null || x.CreatedUser == userId)
            && (sentFrom == null || (x.BusinessDate ?? x.CreatedDate) >= sentFrom) && (sentBefore == null || (x.BusinessDate ?? x.CreatedDate) < sentBefore);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-03-19: như danh sách; không còn / khách sạn khác ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftCloseRequestDTO>> GetCloseRequestById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _closeRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (entity is null)
                return APIResponseWith<ShiftCloseRequestDTO>.WithMessage(false, ResponseMessages.NotFound);
            var dto = entity.Adapt<ShiftCloseRequestDTO>();
            await HydrateRequestsAsync([dto], ct);
            return APIResponseWith<ShiftCloseRequestDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCloseRequestDTO>(ex); }
    }

    private async Task HydrateRequestsAsync(List<ShiftCloseRequestDTO> rows, CancellationToken ct)
    {
        await _userMapping.MapUserObjectsAsync<ShiftCloseRequestDTO, MinApplicationUserDTO>(rows);
        var shiftIds = rows.Select(x => x.ShiftId).Distinct().ToList();
        var shifts = (await _shifts.GetAllAsync(x => shiftIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var me = _currentUser.UserId;
        foreach (var row in rows)
        {
            if (shifts.TryGetValue(row.ShiftId, out var shift))
            {
                row.OpenedAt = shift.OpenedAt;
                row.OpenedBusinessDate = shift.BusinessDate;
                row.OpeningCash = shift.OpeningCash;
            }

            row.IsMine = row.CreatedUser == me;
            if (row.IsMine)
                row.ExpectedCash = row.Difference = null;   // đếm mù (R-10-03-19)
        }
    }
}
