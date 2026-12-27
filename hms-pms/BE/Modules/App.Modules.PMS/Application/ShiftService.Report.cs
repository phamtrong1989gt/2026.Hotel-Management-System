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
    /// <summary>Trần số lần Sửa tiền đầu ca trả trong khối 5c của báo cáo (R88; kèm <c>OpeningEditCount</c>).</summary>
    public const int MaxOpeningEdits = 200;

    /// <summary>Trần số khoản trả trong MỖI khối 5a / 5b của báo cáo (R88; kèm <c>DropCount</c> / <c>PayoutCount</c>) — #27 F-10-08.</summary>
    public const int MaxMovementsPerBlock = 200;

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-05-12…27: sáu khối; ca Closed dùng số ĐÃ LƯU (giống nhau ở mọi lần xem), ca chưa đóng là «Bản tạm» tính tại lúc xem; với CHÍNH chủ ca của ca chưa đóng, máy chủ KHÔNG trả sáu số tiền mặt kỳ vọng (<c>NumbersHidden</c>).
    /// Khối 5a / 5b đọc <c>ShiftCashMovement</c> (đợt 1 chưa có dòng — #27), 5c đọc <c>ShiftOpeningEdit</c>, mốc đóng ngày đọc <c>ShiftDayCut</c> (ghi bởi bên nhận EV-10 / EV-11 — F-10-07, A-126). Ca khách sạn khác / không còn ⇒ «Dữ liệu không tồn tại». KHÔNG nhật ký (R-10-05-31).
    /// </remarks>
    public async Task<APIResponse<ShiftReportDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var shift = await _shifts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (shift is null)
                return APIResponseWith<ShiftReportDTO>.WithMessage(false, ResponseMessages.NotFound);

            var setting = await GetSettingRowAsync(false, ct);
            var rows = new List<ShiftDTO> { shift.Adapt<ShiftDTO>() };
            await HydrateAsync(rows, ShiftRules.MaxHours(setting), ct);
            var closed = shift.Status == EShiftStatus.Closed;
            var hidden = !closed && shift.UserId == _currentUser.UserId;
            // A-108 (1): chủ ca của ca CHƯA ĐÓNG chỉ nhận khối PHI TIỀN — các khối 3, 4, 5a, 5b, 5c, 5d (tiền mặt kỳ vọng hoặc cấu thành của nó) KHÔNG đọc, KHÔNG trả.
            // R88: khối 5c lấy tối đa MaxOpeningEdits lần sửa MỚI NHẤT (rồi sắp tăng dần theo giờ — R-10-05-23) + tổng số thật; lần sửa ĐẦU TIÊN đọc riêng để tính «tiền đầu ca lúc mở» (R-10-05-15) kể cả khi bị cắt.
            var editCount = hidden ? 0 : await _openingEdits.CountAsync(x => x.ShiftId == id, ct);
            var edits = hidden ? [] : (await _openingEdits.SearchTopAsync(MaxOpeningEdits, x => x.ShiftId == id, q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct)).OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).ToList();
            var firstEdit = editCount == 0 ? null : (await _openingEdits.SearchTopAsync(1, x => x.ShiftId == id, q => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id), cancellationToken: ct)).FirstOrDefault();
            // R88 (#27): mỗi khối 5a / 5b tải TỐI ĐA MaxMovementsPerBlock khoản MỚI NHẤT ở CSDL (rồi sắp tăng dần) + đếm tổng thật; tổng tiền lấy từ MovementTotalsAsync (dùng chung với ComputeCashAsync).
            var dropCount = hidden ? 0 : await _cashMovements.CountAsync(x => x.ShiftId == id && x.Type == EShiftCashMovementType.NopKet, ct);
            var payoutCount = hidden ? 0 : await _cashMovements.CountAsync(x => x.ShiftId == id && x.Type == EShiftCashMovementType.ChiTienMat, ct);
            var drops = hidden ? [] : await LatestMovementsAsync(id, EShiftCashMovementType.NopKet, ct);
            var payouts = hidden ? [] : await LatestMovementsAsync(id, EShiftCashMovementType.ChiTienMat, ct);
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == shift.HotelId, cancellationToken: ct);
            // Tên ca định nghĩa (A-226, R-10-05-35): chỉ để bản in ghi dòng «Ca»; ca mở không chọn ca định nghĩa ⇒ để trống.
            var definitionName = shift.ShiftDefinitionId is { } definitionId ? (await _definitions.FirstOrDefaultAsync(x => x.Id == definitionId, cancellationToken: ct))?.Name : null;

            var report = new ShiftReportDTO
            {
                Shift = rows[0], HotelName = hotel?.Name ?? string.Empty, ShiftDefinitionName = definitionName, IsDraft = !closed, NumbersHidden = hidden, Status = shift.Status,
                OpeningCashAtOpen = firstEdit?.OldOpeningCash ?? shift.OpeningCash,   // hidden: edits rỗng ⇒ tiền đầu ca hiện tại (chủ ca tự biết số này)
                SuggestedOpeningCash = shift.SuggestedOpeningCash,   // sửa lỗi #26 (vòng sửa #27): trước đây nằm trong chú thích ⇒ OpeningDelta luôn trống
                OpeningReason = shift.OpeningReason, RecountCount = shift.RecountCount, OpeningEditCount = editCount,
            };
            report.OpeningDelta = report.SuggestedOpeningCash is { } handover ? report.OpeningCashAtOpen - handover : null;

            var userIds = drops.Concat(payouts).Where(x => x.DecidedByUserId.HasValue).Select(x => x.DecidedByUserId!.Value).Concat(edits.Select(x => x.CreatedUser));
            var cuts = hidden ? [] : await ReadDayCutsAsync(shift, closed, ct);
            var names = await UserNamesAsync(userIds.Concat(cuts.Where(x => x.CutByUserId.HasValue).Select(x => x.CutByUserId!.Value)), ct);
            report.OpeningEdits = edits.Select(x => new ShiftOpeningEditDTO
            {
                Id = x.Id, CreatedDate = x.CreatedDate, BusinessDate = x.BusinessDate, EditedByName = NameOf(names, x.CreatedUser), OldOpeningCash = x.OldOpeningCash, NewOpeningCash = x.NewOpeningCash,
                EditReason = x.EditReason, WrittenAfterFirstCount = shift.FirstCountedAt is { } at && x.CreatedDate > at,
            }).ToList();
            report.DropCount = dropCount;
            report.PayoutCount = payoutCount;
            report.Drops = drops.Select(x => ToMovementDto(x, shift, names)).ToList();
            report.Payouts = payouts.Select(x => ToMovementDto(x, shift, names)).ToList();
            report.DayCuts = cuts.Select(x => new ShiftDayCutDTO { Id = x.Id, BusinessDate = x.BusinessDate, CutAt = x.CutAt, CutByName = x.CutByUserId is null ? null : NameOf(names, x.CutByUserId) }).ToList();

            if (!hidden)
            {
                var aggregate = await _cash.AggregateAsync(id, ct);
                report.Methods = aggregate.Methods;
                report.Settles = aggregate.Settles;
                report.Days = aggregate.Days;
                report.Reversals = aggregate.Reversals;
                var (drop, payout) = await MovementTotalsAsync(id, ct);
                FillCashBlock(report, shift, aggregate, closed, drop, payout);
            }
            await FillApproverAsync(report, shift, ct);
            return APIResponseWith<ShiftReportDTO>.StatusOk(report);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftReportDTO>(ex); }
    }

    /// <summary>Khối tiền mặt (khối 2): <paramref name="drop"/> / <paramref name="payout"/> từ <see cref="MovementTotalsAsync"/> (cùng luật với ComputeCashAsync — DEV CHỐT 2 của #27).</summary>
    private static void FillCashBlock(ShiftReportDTO report, Shift shift, ShiftCashAggregateDTO aggregate, bool closed, decimal drop, decimal payout)
    {
        report.TotalCashIn = aggregate.CashIn;
        report.TotalCashOut = aggregate.CashOut;
        report.TotalDrop = drop;
        report.TotalPayout = payout;
        report.ExpectedCash = closed ? shift.ExpectedCash : ShiftRules.Expected(shift.OpeningCash, aggregate.CashIn, aggregate.CashOut, drop, payout);
        report.FirstCountedCash = shift.FirstCountedCash;
        report.FirstCountedAt = shift.FirstCountedAt;
        report.FirstCountedBusinessDate = shift.FirstCountedBusinessDate;
        report.DifferenceReason = shift.DifferenceReason;
        if (closed)
        {
            report.Shift.ExpectedCash = shift.ExpectedCash;
            report.Shift.CountedCash = shift.CountedCash;
            report.Shift.Difference = shift.Difference;
        }

    }

    private async Task FillApproverAsync(ShiftReportDTO report, Shift shift, CancellationToken ct)
    {
        if (shift.Status != EShiftStatus.Closed)
            return;
        if (shift.CloseKind == EShiftCloseKind.Forced)
        {
            report.ApproverName = report.Shift.ClosedByName;
            report.ApproverNote = shift.ForceReason;
        }
        else if (shift.ApprovedByUserId is not null)
        {
            report.ApproverName = report.Shift.ApprovedByName;
            var approved = await _closeRequests.FirstOrDefaultAsync(x => x.ShiftId == shift.Id && x.Status == EShiftCloseRequestStatus.Approved, cancellationToken: ct);
            report.ApproverNote = approved?.DecisionNote;
        }
    }

    /// <summary>
    /// Mốc đóng ngày nằm trong ca (R-10-05-21; dữ liệu do bên nhận EV-10 / EV-11 ghi — F-10-07, A-126): <c>Action</c> Close có <c>CutAt</c> từ <c>OpenedAt</c> tới <c>ClosedAt</c> (ca chưa đóng: tới giờ hiện tại)
    /// mà dòng LIỀN SAU theo <c>NightAuditLogId</c> (R-10-07-4) KHÔNG là Reopen — kể cả Reopen ghi SAU khi ca đã đóng (đã Mở lại ngày thì mốc biến mất). Hai truy vấn có trần: mốc Close trong khoảng,
    /// rồi tối đa 2 × số mốc dòng kế tiếp (Close / Reopen xen kẽ nên dòng liền sau của mọi mốc nằm trong đó — R88).
    /// </summary>
    private async Task<List<ShiftDayCut>> ReadDayCutsAsync(Shift shift, bool closed, CancellationToken ct)
    {
        var end = closed ? shift.ClosedAt!.Value : AppClock.Now;
        var opened = shift.OpenedAt;
        var closes = await _dayCuts.SearchAsync(
            predicate: x => x.Action == ENightAuditAction.Close && x.CutAt >= opened && x.CutAt <= end,
            orderBy: q => q.OrderBy(x => x.NightAuditLogId),
            cancellationToken: ct);
        if (closes.Count == 0)
            return [];
        var first = closes[0].NightAuditLogId;
        var following = await _dayCuts.SearchTopAsync(2 * closes.Count, x => x.NightAuditLogId > first, q => q.OrderBy(x => x.NightAuditLogId), cancellationToken: ct);
        return closes.Where(c => following.Where(x => x.NightAuditLogId > c.NightAuditLogId).MinBy(x => x.NightAuditLogId)?.Action != ENightAuditAction.Reopen)
            .OrderBy(x => x.CutAt).ToList();
    }

    /// <summary>Tối đa <see cref="MaxMovementsPerBlock"/> khoản MỚI NHẤT của một loại, truy vấn CÓ TRẦN ở CSDL rồi sắp lại tăng dần theo giờ (R88, R-10-05-22 / 25).</summary>
    private async Task<List<ShiftCashMovement>> LatestMovementsAsync(int shiftId, EShiftCashMovementType type, CancellationToken ct)
        => (await _cashMovements.SearchTopAsync(MaxMovementsPerBlock, x => x.ShiftId == shiftId && x.Type == type, q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct))
            .OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).ToList();

    private static ShiftCashMovementDTO ToMovementDto(ShiftCashMovement x, Shift shift, Dictionary<int, string> names) => new()
    {
        Id = x.Id, Type = x.Type, CreatedDate = x.CreatedDate, BusinessDate = x.BusinessDate, Amount = x.Amount, Reason = x.Reason, Recipient = x.Recipient, IsVoided = x.IsVoided, VoidReason = x.VoidReason,
        ApprovalStatus = x.ApprovalStatus, DecidedByName = x.DecidedByUserId is null ? null : NameOf(names, x.DecidedByUserId), DecisionNote = x.DecisionNote,
        WrittenAfterFirstCount = shift.FirstCountedAt is { } at && x.CreatedDate > at,
        VoidedAfterFirstCount = x.IsVoided && shift.FirstCountedAt is { } at2 && x.UpdatedDate is { } voided && voided > at2,
    };
}
