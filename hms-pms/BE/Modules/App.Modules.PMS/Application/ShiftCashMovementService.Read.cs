using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

public partial class ShiftCashMovementService
{
    private static readonly string[] _sortableFields = ["Id", "CreatedDate", "Type", "Amount"];

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-08-24 / 25 / 10: ca chưa đóng của CHÍNH người dùng + số khoản Chi Chờ xác nhận chưa huỷ của mọi ca chưa đóng trong khách sạn + hạn mức chi CF-19. Không số tiền nào của ca. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftCashMovementContextDTO>> GetContext(CancellationToken ct = default)
    {
        try
        {
            var shift = await FindMyUnclosedAsync(ct);
            var dto = new ShiftCashMovementContextDTO
            {
                HasShift = shift is not null, ShiftId = shift?.Id, ShiftStatus = shift?.Status, OpenedAt = shift?.OpenedAt, BusinessDate = shift?.BusinessDate, FirstCountedAt = shift?.FirstCountedAt,
            };
            var unclosed = await UnclosedShiftIdsAsync(ct);
            dto.PendingCount = unclosed.Count == 0 ? 0 : await _movements.CountAsync(PendingPredicate(unclosed), ct);
            dto.PayoutApprovalLimit = (await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct))?.PayoutApprovalLimit;
            return APIResponseWith<ShiftCashMovementContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCashMovementContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-08-24 / 26 / 27: CHỈ ca chưa đóng của chính người dùng (máy chủ tự tìm, không nhận ShiftId); lọc Loại / Xác nhận / Giờ ghi (ngày, gồm hai đầu); mặc định CreatedDate giảm dần rồi Id; 50 / tối đa 100. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftCashMovementItemDTO>>> SearchPagedAsync(ShiftCashMovementSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.Type is > 1 || command.ApprovalStatus is > 2)
                return APIResponseWith<List<ShiftCashMovementItemDTO>>.WithMessage(false, ShiftRules.MsgFilterInvalid);
            if (command.CreatedDateFrom is { } from && command.CreatedDateTo is { } to && to < from)
                return APIResponseWith<List<ShiftCashMovementItemDTO>>.WithMessage(false, ShiftRules.MsgDateRange, nameof(command.CreatedDateTo));

            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize);
            var shift = await FindMyUnclosedAsync(ct);
            if (shift is null)
                return APIResponse<List<ShiftCashMovementItemDTO>>.CreatePaged([], 0, pageSize, pageIndex);

            var shiftId = shift.Id;
            var type = command.Type is { } t ? (EShiftCashMovementType?)(EShiftCashMovementType)t : null;
            var approval = command.ApprovalStatus is { } a ? (EShiftCashApprovalStatus?)(EShiftCashApprovalStatus)a : null;
            var fromAt = command.CreatedDateFrom?.ToDateTime(TimeOnly.MinValue);
            var beforeAt = command.CreatedDateTo?.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            var data = await _movements.SearchPagedAsync(
                pageIndex, pageSize,
                x => x.ShiftId == shiftId
                     && (type == null || x.Type == type)
                     && (approval == null || x.ApprovalStatus == approval)
                     && (fromAt == null || (x.BusinessDate ?? x.CreatedDate) >= fromAt)   // ngày hệ thống lúc ghi (Shift decisions #44); khoản cũ chưa có ⇒ ngày thật
                     && (beforeAt == null || (x.BusinessDate ?? x.CreatedDate) < beforeAt),
                q => string.IsNullOrEmpty(sortBy) ? q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            return await ToPageAsync(data, pageSize, pageIndex, new Dictionary<int, Shift> { [shift.Id] = shift }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftCashMovementItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-08-25 / 26: khoản Chi chưa huỷ, Chờ xác nhận, của MỌI ca chưa đóng trong khách sạn; CreatedDate tăng dần rồi Id; 50 / tối đa 100; IsMine khoá nút trên dòng của chính người xem. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftCashMovementItemDTO>>> SearchPendingAsync(ShiftCashMovementPendingSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, ShiftRules.DefaultPageSize, ShiftRules.MaxPageSize);
            var unclosed = await UnclosedShiftsAsync(ct);
            if (unclosed.Count == 0)
                return APIResponse<List<ShiftCashMovementItemDTO>>.CreatePaged([], 0, pageSize, pageIndex);

            var data = await _movements.SearchPagedAsync(
                pageIndex, pageSize, PendingPredicate(unclosed.Keys.ToList()),
                q => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id),
                cancellationToken: ct);
            return await ToPageAsync(data, pageSize, pageIndex, unclosed, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftCashMovementItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] M5, R-10-08-27 / 28: khách sạn khác ⇒ GetByIdAsync ném HotelAccessDeniedException (403, vi phạm ghi vào ngữ cảnh); không còn ⇒ «Dữ liệu không tồn tại». KHÔNG nhật ký. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftCashMovementItemDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _movements.GetByIdAsync(id, cancellationToken: ct);
            if (entity is null)
                return APIResponseWith<ShiftCashMovementItemDTO>.WithMessage(false, ShiftCashMovementRules.MsgNotFound);
            var shift = await _shifts.FirstOrDefaultAsync(x => x.Id == entity.ShiftId, cancellationToken: ct);
            var shifts = shift is null ? [] : new Dictionary<int, Shift> { [shift.Id] = shift };
            var rows = await ToItemsAsync([entity], shifts, ct);
            return APIResponseWith<ShiftCashMovementItemDTO>.StatusOk(rows[0]);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCashMovementItemDTO>(ex); }
    }

    /// <summary>Điều kiện «khoản Chi chưa huỷ, Chờ xác nhận, thuộc một trong các ca chưa đóng» (R-10-08-25).</summary>
    private static System.Linq.Expressions.Expression<Func<ShiftCashMovement, bool>> PendingPredicate(List<int> shiftIds)
        => x => shiftIds.Contains(x.ShiftId) && !x.IsVoided && x.Type == EShiftCashMovementType.ChiTienMat && x.ApprovalStatus == EShiftCashApprovalStatus.Pending;

    /// <summary>Mã các ca chưa đóng của khách sạn (mỗi người tối đa một ca — INV-18, nên tập nhỏ).</summary>
    private async Task<List<int>> UnclosedShiftIdsAsync(CancellationToken ct) => (await UnclosedShiftsAsync(ct)).Keys.ToList();

    /// <summary>Các ca chưa đóng của khách sạn theo Id (bảng chờ cần trạng thái ca + dấu đếm đầu của từng ca).</summary>
    private async Task<Dictionary<int, Shift>> UnclosedShiftsAsync(CancellationToken ct)
        => (await _shifts.GetAllAsync(x => x.Status != EShiftStatus.Closed, ct)).ToDictionary(x => x.Id);

    /// <summary>Đổi một trang thực thể sang trang DTO (giữ tổng số dòng / trang của repository).</summary>
    private async Task<APIResponse<List<ShiftCashMovementItemDTO>>> ToPageAsync(APIResponse<List<ShiftCashMovement>> data, int pageSize, int pageIndex, Dictionary<int, Shift> shifts, CancellationToken ct)
    {
        if (!data.Status)
            return APIResponseWith<List<ShiftCashMovementItemDTO>>.WithMessage(false, data.Message);
        var rows = await ToItemsAsync(data.Data ?? [], shifts, ct);
        return APIResponse<List<ShiftCashMovementItemDTO>>.CreatePaged(rows, data.Total, data.PageSize > 0 ? data.PageSize : pageSize, data.PageIndex > 0 ? data.PageIndex : pageIndex);
    }

    /// <summary>Gán tường minh từng trường + người chi (lõi) + tên người quyết định / người huỷ + dấu «sau lần đếm đầu» (R-10-08-27) + IsMine.</summary>
    private async Task<List<ShiftCashMovementItemDTO>> ToItemsAsync(IReadOnlyList<ShiftCashMovement> entities, Dictionary<int, Shift> shifts, CancellationToken ct)
    {
        var me = _currentUser.UserId;
        var rows = entities.Select(x =>
        {
            shifts.TryGetValue(x.ShiftId, out var shift);
            var firstCount = shift?.FirstCountedAt;
            return new ShiftCashMovementItemDTO
            {
                Id = x.Id, ShiftId = x.ShiftId, Type = x.Type, Amount = x.Amount, Reason = x.Reason, Recipient = x.Recipient, IsVoided = x.IsVoided, VoidReason = x.VoidReason,
                ApprovalStatus = x.ApprovalStatus, DecidedByUserId = x.DecidedByUserId, DecidedAt = x.DecidedAt, DecidedBusinessDate = x.DecidedBusinessDate, DecisionNote = x.DecisionNote,
                CreatedDate = x.CreatedDate, BusinessDate = x.BusinessDate, CreatedUser = x.CreatedUser, UpdatedDate = x.UpdatedDate, VoidedBusinessDate = x.VoidedBusinessDate, UpdatedUser = x.UpdatedUser,
                WrittenAfterFirstCount = firstCount is { } at && x.CreatedDate > at,
                VoidedAfterFirstCount = x.IsVoided && firstCount is { } at2 && x.UpdatedDate is { } voided && voided > at2,
                IsMine = x.CreatedUser == me, ShiftStatus = shift?.Status ?? EShiftStatus.Closed,
            };
        }).ToList();
        if (rows.Count == 0)
            return rows;

        await _userMapping.MapUserObjectsAsync<ShiftCashMovementItemDTO, MinApplicationUserDTO>(rows);
        var names = await UserNamesAsync(rows.SelectMany(x => new[] { x.DecidedByUserId, x.IsVoided ? x.UpdatedUser : null }).Where(x => x.HasValue).Select(x => x!.Value), ct);
        foreach (var row in rows)
        {
            row.DecidedByName = row.DecidedByUserId is { } decidedBy ? names.GetValueOrDefault(decidedBy, decidedBy.ToString()) : null;
            row.VoidedByName = row.IsVoided && row.UpdatedUser is { } voidedBy ? names.GetValueOrDefault(voidedBy, voidedBy.ToString()) : null;
        }

        return rows;
    }
}
