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

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-01-29 / 30 / 31: ca chưa đóng của CHÍNH người đăng nhập; KHÔNG trả số kỳ vọng / thu / chi / chênh lệch (đếm mù). [Side-effect] Chỉ đọc.</remarks>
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
                HasShift = true, ShiftId = shift.Id, Status = shift.Status, OpenedAt = shift.OpenedAt, OpenMinutes = (int)Math.Max(0, (now - shift.OpenedAt).TotalMinutes),
                OpeningCash = shift.OpeningCash, ShiftDefinitionId = shift.ShiftDefinitionId, IsOverdue = ShiftRules.IsOverdue(shift.OpenedAt, now, maxHours), MaxShiftHours = maxHours,
                RecountCount = shift.RecountCount, MaxRecountCount = setting?.MaxRecountCount, HasViewedDifference = shift.LastViewedCountedCash is not null,
                PendingPayoutCount = await PendingPayoutCountAsync(shift.Id, ct),
            };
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
            }

            return APIResponseWith<ShiftCurrentDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCurrentDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-01-9…15: số bàn giao theo CF-44; ca chọn sẵn theo giờ máy chủ (ca thường: Start ≤ H &lt; End; qua nửa đêm: H ≥ Start hoặc H &lt; End; nhiều ca ⇒ ca đứng đầu theo Order → StartTime → Id). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftOpenContextDTO>> GetOpenContext(CancellationToken ct = default)
    {
        try
        {
            var me = _currentUser.UserId;
            var setting = await GetSettingRowAsync(false, ct);
            var shared = setting?.SharedCashDrawer == true;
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
    /// <remarks>[Rule] R-10-05-3…11: lọc ngày theo <c>OpenedAt</c> (bỏ qua khi Chưa đóng / Đang mở / Chờ duyệt), người dùng, trạng thái; mặc định <c>OpenedAt</c> giảm dần; 50 / tối đa 100. Số tiền kỳ vọng / đếm / chênh lệch là cột ĐÃ LƯU lúc đóng nên ca chưa đóng để trống; <c>FirstCountedCash</c> của ca chưa đóng bị ẩn với chính chủ ca. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftDTO>>> SearchPagedAsync(ShiftSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.Status is > 2 || command.UserId is <= 0)
                return APIResponseWith<List<ShiftDTO>>.WithMessage(false, ShiftRules.MsgFilterInvalid);
            if (command.OpenedAtFrom is { } from && command.OpenedAtTo is { } to && to < from)
                return APIResponseWith<List<ShiftDTO>>.WithMessage(false, ShiftRules.MsgDateRange, nameof(command.OpenedAtTo));

            var unclosed = command.Unclosed == true;
            var status = command.Status is { } s ? (EShiftStatus?)(EShiftStatus)s : null;
            var ignoreDates = unclosed || status is EShiftStatus.Open or EShiftStatus.PendingClose;
            var fromAt = ignoreDates || command.OpenedAtFrom is null ? (DateTime?)null : command.OpenedAtFrom.Value.ToDateTime(TimeOnly.MinValue);
            var beforeAt = ignoreDates || command.OpenedAtTo is null ? (DateTime?)null : command.OpenedAtTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var userId = command.UserId;
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableShiftFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            var data = await _shifts.SearchPagedAsync(
                Math.Max(command.PageIndex, 1), ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize),
                x => (userId == null || x.UserId == userId)
                     && (!unclosed || x.Status != EShiftStatus.Closed)
                     && (unclosed || status == null || x.Status == status)
                     && (fromAt == null || x.OpenedAt >= fromAt)
                     && (beforeAt == null || x.OpenedAt < beforeAt),
                q => string.IsNullOrEmpty(sortBy) ? q.OrderByDescending(x => x.OpenedAt).ThenByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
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
    /// <remarks>[Rule] R-10-03-17…20: lọc trạng thái / ca; mặc định <c>CreatedDate</c> tăng dần; với dòng của CHÍNH người xem KHÔNG trả <c>ExpectedCash</c> / <c>Difference</c>. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftCloseRequestDTO>>> SearchCloseRequestsAsync(ShiftCloseRequestSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.Status is > 3 || command.ShiftId is <= 0)
                return APIResponseWith<List<ShiftCloseRequestDTO>>.WithMessage(false, ShiftRules.MsgFilterInvalid);
            var status = command.Status is { } s ? (EShiftCloseRequestStatus?)(EShiftCloseRequestStatus)s : null;
            var shiftId = command.ShiftId;
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableRequestFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            var data = await _closeRequests.SearchPagedAsync(
                Math.Max(command.PageIndex, 1), ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize),
                x => (status == null || x.Status == status) && (shiftId == null || x.ShiftId == shiftId),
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
                row.OpeningCash = shift.OpeningCash;
            }

            row.IsMine = row.CreatedUser == me;
            if (row.IsMine)
                row.ExpectedCash = row.Difference = null;   // đếm mù (R-10-03-19)
        }
    }
}
