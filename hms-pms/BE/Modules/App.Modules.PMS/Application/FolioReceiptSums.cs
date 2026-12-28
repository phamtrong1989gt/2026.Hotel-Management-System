namespace App.Modules.PMS.Application;

/// <summary>
/// Số của một phần phiếu trước khi thành các dòng tổng (R-08-07-9), cộng được giữa các trang. Tiền thật, công nợ và số còn lại lấy từ <see cref="FolioRules.MoneyOf"/> (một định nghĩa tiền, A-232); các số còn lại chỉ TÁCH tiền dịch vụ và tiền đã trả để khách đọc.
/// </summary>
/// <param name="Money">Tiền của các giao dịch trong phạm vi, có dấu theo sổ.</param>
/// <param name="Service">Tổng «Thành tiền» của các dòng dịch vụ.</param>
/// <param name="Discount">Giảm giá toàn đơn và đền bù, số dương.</param>
/// <param name="Adjustment">Điều chỉnh giảm không gộp được vào dòng gốc, số dương.</param>
/// <param name="Refunded">Hoàn tiền và khoản thu bị huỷ, số dương.</param>
/// <param name="HasVoid">Trong <paramref name="Refunded"/> có khoản thu bị huỷ.</param>
/// <param name="Fee">Phí phục vụ nằm trong các dòng dịch vụ.</param>
/// <param name="Tax">Thuế nằm trong các dòng dịch vụ.</param>
public sealed record FolioReceiptSums(FolioMoney Money, decimal Service, decimal Discount, decimal Adjustment, decimal Refunded, bool HasVoid, decimal Fee, decimal Tax)
{
    /// <summary>Phạm vi rỗng.</summary>
    public static readonly FolioReceiptSums Zero = new(FolioMoney.Zero, 0m, 0m, 0m, 0m, false, 0m, 0m);

    /// <summary>Cộng hai phần của phiếu.</summary>
    /// <param name="left">Phần thứ nhất.</param>
    /// <param name="right">Phần thứ hai.</param>
    /// <returns>Số của cả hai phần.</returns>
    public static FolioReceiptSums operator +(FolioReceiptSums left, FolioReceiptSums right) => new(
        left.Money + right.Money, left.Service + right.Service, left.Discount + right.Discount, left.Adjustment + right.Adjustment,
        left.Refunded + right.Refunded, left.HasVoid || right.HasVoid, left.Fee + right.Fee, left.Tax + right.Tax);
}
