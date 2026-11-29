using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <summary>Tính số liệu tiền mặt của ca: giao dịch qua <see cref="ITransactionCashReader"/>, nộp két / chi từ <c>ShiftCashMovement</c> (đợt 1: chưa có dòng nào ⇒ 0 — A-104 mục 3).</summary>
    private async Task<ShiftCashNumbers> ComputeCashAsync(Shift shift, CancellationToken ct)
    {
        var aggregate = await _cash.AggregateAsync(shift.Id, ct);
        var movements = await _cashMovements.GetAllAsync(x => x.ShiftId == shift.Id && !x.IsVoided, ct);
        var drop = movements.Where(x => x.Type == EShiftCashMovementType.NopKet).Sum(x => x.Amount);
        var payoutRows = movements.Where(x => x.Type == EShiftCashMovementType.ChiTienMat).ToList();
        var payout = payoutRows.Where(x => x.ApprovalStatus != EShiftCashApprovalStatus.Rejected).Sum(x => x.Amount);
        var pending = payoutRows.Count(x => x.ApprovalStatus == EShiftCashApprovalStatus.Pending);
        var expected = ShiftRules.Expected(shift.OpeningCash, aggregate.CashIn, aggregate.CashOut, drop, payout);
        return new ShiftCashNumbers(aggregate, drop, payout, pending, expected);
    }

    /// <summary>Số bàn giao đầu ca (R-10-01-9 / 10): <c>CountedCash</c> của ca Closed có <c>ClosedAt</c> lớn nhất của CHÍNH người mở (CF-44 tắt) hoặc của khách sạn (CF-44 bật; cùng giờ lấy Id lớn nhất).</summary>
    private async Task<Shift?> HandoverSourceAsync(int userId, bool sharedDrawer, CancellationToken ct)
    {
        var top = await _shifts.SearchTopAsync(
            1, x => x.Status == EShiftStatus.Closed && x.CountedCash != null && (sharedDrawer || x.UserId == userId),
            q => q.OrderByDescending(x => x.ClosedAt).ThenByDescending(x => x.Id), cancellationToken: ct);
        return top.FirstOrDefault();
    }

    /// <summary>Khoản chi chờ xác nhận chưa huỷ của ca (R-10-02-15) — kiểm lại TRONG giao dịch sau khi khoá <c>Shift</c>.</summary>
    private async Task<int> PendingPayoutCountAsync(int shiftId, CancellationToken ct)
        => await _cashMovements.CountAsync(x => x.ShiftId == shiftId && !x.IsVoided && x.Type == EShiftCashMovementType.ChiTienMat && x.ApprovalStatus == EShiftCashApprovalStatus.Pending, ct);

    /// <summary>Đổi ca sang Closed (LF-M10-02 bước 6; R-10-02-24, R-10-03-9, R-10-04-22): ghi cột đóng ca, ngưỡng đã áp, dấu đếm lần đầu (chỉ khi còn trống) và bốn cột kiểm toán.</summary>
    private void ApplyClose(Shift shift, ShiftCashNumbers cash, decimal counted, EShiftCloseKind kind, int closedBy, int? approvedBy, string? differenceReason, string? forceReason, string? closeNote, decimal? threshold, DateTime now)
    {
        var difference = counted - cash.Expected;
        shift.Status = EShiftStatus.Closed;
        shift.ClosedAt = now;
        shift.CloseKind = kind;
        shift.ClosedByUserId = closedBy;
        shift.ApprovedByUserId = approvedBy;
        shift.ExpectedCash = cash.Expected;
        shift.CountedCash = counted;
        shift.Difference = difference;
        shift.DifferenceReason = difference == 0 ? null : differenceReason;
        shift.ForceReason = forceReason;
        shift.CloseNote = closeNote;
        shift.ThresholdAtClose = threshold;
        shift.ThresholdAtCloseSet = true;
        if (shift.FirstCountedCash is null)
        {
            shift.FirstCountedCash = counted;
            shift.FirstCountedAt = now;
        }

        shift.UpdatedDate = now;
        shift.UpdatedUser = closedBy;
    }

    private Task PublishClosedAsync(Shift shift, CancellationToken ct)
        => _events.PublishAsync(new Events.ShiftClosedEvent(
            shift.HotelId, shift.Id, shift.UserId, shift.ClosedByUserId ?? shift.UserId, shift.ApprovedByUserId, (byte)(shift.CloseKind ?? EShiftCloseKind.Normal),
            shift.ExpectedCash ?? 0, shift.CountedCash ?? 0, shift.Difference ?? 0, shift.DifferenceReason, shift.FirstCountedCash, shift.RecountCount), ct);

    private static List<string> ClosedFieldLines(Shift shift, EShiftStatus before) =>
    [
        $"Status: {(byte)before} → {(byte)shift.Status}",
        $"ExpectedCash: → {ShiftRules.FormatMoney(shift.ExpectedCash ?? 0)}",
        $"CountedCash: → {ShiftRules.FormatMoney(shift.CountedCash ?? 0)}",
        $"Difference: → {ShiftRules.FormatMoney(shift.Difference ?? 0)}",
    ];

    private static ShiftSaveResultDTO ClosedResult(Shift shift) => new()
    {
        ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, Status = shift.Status,
        ExpectedCash = shift.ExpectedCash, CountedCash = shift.CountedCash, Difference = shift.Difference,
    };

    private static ShiftDifferenceResultDTO ToDifference(Shift shift, ShiftCashNumbers cash, decimal counted) => new()
    {
        ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, CountedCash = counted, OpeningCash = shift.OpeningCash,
        TotalCashIn = cash.Aggregate.CashIn, TotalCashOut = cash.Aggregate.CashOut, TotalDrop = cash.Drop, TotalPayout = cash.Payout,
        ExpectedCash = cash.Expected, Difference = counted - cash.Expected, RecountCount = shift.RecountCount,
        Methods = cash.Aggregate.Methods, Settles = cash.Aggregate.Settles,
    };

}
