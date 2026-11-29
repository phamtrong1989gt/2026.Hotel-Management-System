using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Số liệu tiền mặt của MỘT ca tại một thời điểm (R-10-02-16…18): phần giao dịch (<see cref="Aggregate"/>), nộp két, chi tiền mặt, số khoản chi chờ xác nhận và <see cref="Expected"/>. Tính ra, không lưu (trừ lúc đóng).</summary>
/// <param name="Aggregate">Số liệu giao dịch của ca.</param>
/// <param name="Drop">Tổng nộp két chưa huỷ.</param>
/// <param name="Payout">Tổng chi tiền mặt chưa huỷ và không bị từ chối.</param>
/// <param name="PendingPayouts">Số khoản chi chưa huỷ đang Chờ xác nhận.</param>
/// <param name="Expected">Tiền mặt kỳ vọng.</param>
public sealed record ShiftCashNumbers(ShiftCashAggregateDTO Aggregate, decimal Drop, decimal Payout, int PendingPayouts, decimal Expected);
