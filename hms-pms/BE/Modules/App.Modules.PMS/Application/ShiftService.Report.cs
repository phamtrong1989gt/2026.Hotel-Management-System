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

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-05-12…27: sáu khối; ca Closed dùng số ĐÃ LƯU (giống nhau ở mọi lần xem), ca chưa đóng là «Bản tạm» tính tại lúc xem; với CHÍNH chủ ca của ca chưa đóng, máy chủ KHÔNG trả sáu số tiền mặt kỳ vọng (<c>NumbersHidden</c>).
    /// Khối 5a / 5b đọc <c>ShiftCashMovement</c> (đợt 1 chưa có dòng — #27), 5c đọc <c>ShiftOpeningEdit</c>, mốc đóng ngày đọc <c>ShiftDayCut</c> (F-10-07 hoãn nên thường rỗng). Ca khách sạn khác / không còn ⇒ «Dữ liệu không tồn tại». KHÔNG nhật ký (R-10-05-31).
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
            var movements = hidden ? [] : (await _cashMovements.GetAllAsync(x => x.ShiftId == id, ct)).OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).ToList();
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == shift.HotelId, cancellationToken: ct);

            var report = new ShiftReportDTO
            {
                Shift = rows[0], HotelName = hotel?.Name ?? string.Empty, IsDraft = !closed, NumbersHidden = hidden, Status = shift.Status,
                OpeningCashAtOpen = firstEdit?.OldOpeningCash ?? shift.OpeningCash,   // hidden: edits rỗng ⇒ tiền đầu ca hiện tại (chủ ca tự biết số này) SuggestedOpeningCash = shift.SuggestedOpeningCash,
                OpeningReason = shift.OpeningReason, RecountCount = shift.RecountCount, OpeningEditCount = editCount,
            };
            report.OpeningDelta = report.SuggestedOpeningCash is { } handover ? report.OpeningCashAtOpen - handover : null;

            var userIds = movements.Where(x => x.DecidedByUserId.HasValue).Select(x => x.DecidedByUserId!.Value).Concat(edits.Select(x => x.CreatedUser));
            var cuts = hidden ? [] : await ReadDayCutsAsync(shift, closed, ct);
            var names = await UserNamesAsync(userIds.Concat(cuts.Where(x => x.CutByUserId.HasValue).Select(x => x.CutByUserId!.Value)), ct);
            report.OpeningEdits = edits.Select(x => new ShiftOpeningEditDTO
            {
                Id = x.Id, CreatedDate = x.CreatedDate, EditedByName = NameOf(names, x.CreatedUser), OldOpeningCash = x.OldOpeningCash, NewOpeningCash = x.NewOpeningCash,
                EditReason = x.EditReason, WrittenAfterFirstCount = shift.FirstCountedAt is { } at && x.CreatedDate > at,
            }).ToList();
            report.Drops = movements.Where(x => x.Type == EShiftCashMovementType.NopKet).Select(x => ToMovementDto(x, shift, names)).ToList();
            report.Payouts = movements.Where(x => x.Type == EShiftCashMovementType.ChiTienMat).Select(x => ToMovementDto(x, shift, names)).ToList();
            report.DayCuts = cuts.Select(x => new ShiftDayCutDTO { Id = x.Id, BusinessDate = x.BusinessDate, CutAt = x.CutAt, CutByName = x.CutByUserId is null ? null : NameOf(names, x.CutByUserId) }).ToList();

            if (!hidden)
            {
                var aggregate = await _cash.AggregateAsync(id, ct);
                report.Methods = aggregate.Methods;
                report.Settles = aggregate.Settles;
                report.Days = aggregate.Days;
                report.Reversals = aggregate.Reversals;
                FillCashBlock(report, shift, aggregate, closed);
            }
            await FillApproverAsync(report, shift, ct);
            return APIResponseWith<ShiftReportDTO>.StatusOk(report);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftReportDTO>(ex); }
    }

    private static void FillCashBlock(ShiftReportDTO report, Shift shift, ShiftCashAggregateDTO aggregate, bool closed)
    {
        var drop = report.Drops.Where(x => !x.IsVoided).Sum(x => x.Amount);
        var payout = report.Payouts.Where(x => !x.IsVoided && x.ApprovalStatus != EShiftCashApprovalStatus.Rejected).Sum(x => x.Amount);
        report.TotalCashIn = aggregate.CashIn;
        report.TotalCashOut = aggregate.CashOut;
        report.TotalDrop = drop;
        report.TotalPayout = payout;
        report.ExpectedCash = closed ? shift.ExpectedCash : ShiftRules.Expected(shift.OpeningCash, aggregate.CashIn, aggregate.CashOut, drop, payout);
        report.FirstCountedCash = shift.FirstCountedCash;
        report.FirstCountedAt = shift.FirstCountedAt;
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

    /// <summary>Mốc đóng ngày nằm trong ca (R-10-05-21): <c>Action</c> Close có <c>CutAt</c> từ <c>OpenedAt</c> tới <c>ClosedAt</c> (ca chưa đóng: tới giờ hiện tại) và chưa có dòng Reopen với <c>NightAuditLogId</c> lớn hơn liền sau.</summary>
    private async Task<List<ShiftDayCut>> ReadDayCutsAsync(Shift shift, bool closed, CancellationToken ct)
    {
        var end = closed ? shift.ClosedAt!.Value : AppClock.Now;
        var cuts = (await _dayCuts.GetAllAsync(x => x.CutAt >= shift.OpenedAt && x.CutAt <= end, ct)).OrderBy(x => x.NightAuditLogId).ToList();
        var reopened = cuts.Where(x => x.Action == ENightAuditAction.Reopen).ToList();
        return cuts.Where(x => x.Action == ENightAuditAction.Close
            && !reopened.Any(r => r.NightAuditLogId > x.NightAuditLogId && !cuts.Any(c => c.Action == ENightAuditAction.Close && c.NightAuditLogId > x.NightAuditLogId && c.NightAuditLogId < r.NightAuditLogId)))
            .OrderBy(x => x.CutAt).ToList();
    }

    private static ShiftCashMovementDTO ToMovementDto(ShiftCashMovement x, Shift shift, Dictionary<int, string> names) => new()
    {
        Id = x.Id, Type = x.Type, CreatedDate = x.CreatedDate, Amount = x.Amount, Reason = x.Reason, Recipient = x.Recipient, IsVoided = x.IsVoided, VoidReason = x.VoidReason,
        ApprovalStatus = x.ApprovalStatus, DecidedByName = x.DecidedByUserId is null ? null : NameOf(names, x.DecidedByUserId), DecisionNote = x.DecisionNote,
        WrittenAfterFirstCount = shift.FirstCountedAt is { } at && x.CreatedDate > at,
        VoidedAfterFirstCount = x.IsVoided && shift.FirstCountedAt is { } at2 && x.UpdatedDate is { } voided && voided > at2,
    };
}
