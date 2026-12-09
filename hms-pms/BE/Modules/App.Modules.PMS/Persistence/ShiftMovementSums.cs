namespace App.Modules.PMS.Persistence;

/// <summary>Tổng Nộp két / Chi của một ca do CSDL cộng theo luật dùng chung <c>ShiftMovementTotals</c> (NA-13 R-10-07-28).</summary>
/// <param name="Drop">Tổng Nộp két chưa huỷ.</param>
/// <param name="Payout">Tổng Chi chưa huỷ, không Bị từ chối.</param>
public sealed record ShiftMovementSums(decimal Drop, decimal Payout);
