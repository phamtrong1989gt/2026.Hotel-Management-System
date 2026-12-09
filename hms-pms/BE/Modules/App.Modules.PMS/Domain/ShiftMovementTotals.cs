using System.Linq.Expressions;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Luật DUY NHẤT «khoản nào vào tổng nộp két / tổng chi» của ca (F-10-08 A-112 DEV CHỐT 2; LF-M10-01; R-10-07-28): <c>Drop</c> = Nộp két chưa huỷ; <c>Payout</c> = Chi chưa huỷ và KHÔNG Bị từ chối
/// (Chờ xác nhận / Đã xác nhận vẫn trừ). Dùng chung cho <c>ShiftService.MovementTotalsAsync</c> (đóng ca, báo cáo bàn giao — cộng ở CSDL) và kiểm NA-13 (<c>ShiftClosedAuditNightAuditCheck</c> qua <c>IShiftAuditQueries.MovementTotalsAsync</c> — cộng theo ca ở CSDL)
/// để hai đường KHÔNG lệch nhau (A-126 mục 5).
/// </summary>
public static class ShiftMovementTotals
{
    /// <summary>
    /// Hàm làm gì: điều kiện «khoản Nộp két được cộng vào <c>TotalDrop</c>» của các ca <paramref name="shiftIds"/>. Tham số: mảng mã ca (dịch được sang <c>IN</c> ở CSDL).
    /// Trả về: biểu thức lọc (dùng được cả ở CSDL lẫn sau khi <c>Compile()</c>). Tác dụng phụ: không.
    /// </summary>
    /// <param name="shiftIds">Mã ca.</param>
    /// <returns>Biểu thức lọc khoản Nộp két được tính.</returns>
    public static Expression<Func<ShiftCashMovement, bool>> Drop(int[] shiftIds)
        => x => shiftIds.Contains(x.ShiftId) && !x.IsVoided && x.Type == EShiftCashMovementType.NopKet;

    /// <summary>
    /// Hàm làm gì: điều kiện «khoản Chi tiền mặt được trừ vào <c>TotalPayout</c>» của các ca <paramref name="shiftIds"/> (khoản Bị từ chối KHÔNG tính — R-10-05-22, R-10-07-28).
    /// Tham số: mảng mã ca. Trả về: biểu thức lọc. Tác dụng phụ: không.
    /// </summary>
    /// <param name="shiftIds">Mã ca.</param>
    /// <returns>Biểu thức lọc khoản Chi được tính.</returns>
    public static Expression<Func<ShiftCashMovement, bool>> Payout(int[] shiftIds)
        => x => shiftIds.Contains(x.ShiftId) && !x.IsVoided && x.Type == EShiftCashMovementType.ChiTienMat
                && (x.ApprovalStatus == null || x.ApprovalStatus != EShiftCashApprovalStatus.Rejected);
}
