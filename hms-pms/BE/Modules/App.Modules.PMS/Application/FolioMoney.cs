namespace App.Modules.PMS.Application;

/// <summary>
/// Tiền của MỘT tập dòng giao dịch (một bill, một Folio, cả đơn hoặc một lệnh chưa ghi) — kết quả của MỘT hàm duy nhất <see cref="FolioRules.MoneyOf"/> (A-232, F-08-03 R-08-03-13).
/// Năm thành phần đều CỘNG ĐƯỢC (cộng hai tập dòng = cộng từng thành phần bằng toán tử +);<see cref="Paid"/> và <see cref="RefundableMax"/> suy ra từ chúng.
/// Không chỗ nào khác trong Folio tự lọc <c>PaymentKind</c> để cộng tiền (kiểm bằng test kiến trúc <c>FolioMoneyDefinitionRulesTests</c>).
/// </summary>
/// <param name="Service">Tiền DV = Σ <c>Total</c> các dòng <c>Nature</c> 0 (Revenue; giảm giá âm đã nằm trong số này).</param>
/// <param name="CashNet">Tiền thật đã thu ròng = −Σ <c>Total</c> các dòng <c>Nature</c> 1 loại Thanh toán (0 hoặc trống), Đặt cọc (1), Hoàn tiền (2) — KHÔNG gồm Công nợ đối tác.</param>
/// <param name="Deposit">Phần Đặt cọc trong <paramref name="CashNet"/> = −Σ <c>Total</c> các dòng loại 1.</param>
/// <param name="Receivable">Công nợ đối tác = −Σ <c>Total</c> các dòng loại 3.</param>
/// <param name="Balance">Số dư = Σ <c>Total</c> mọi dòng (dương: khách còn nợ; âm: khách thừa).</param>
public sealed record FolioMoney(decimal Service, decimal CashNet, decimal Deposit, decimal Receivable, decimal Balance)
{
    /// <summary>Tập dòng rỗng.</summary>
    public static readonly FolioMoney Zero = new(0m, 0m, 0m, 0m, 0m);

    /// <summary>«Tiền thanh toán» trên màn Folio và danh sách đơn = tiền thật đã thu ròng CỘNG công nợ đối tác (GIỮ NGUYÊN theo A-232; bản in phiếu tách công nợ riêng).</summary>
    public decimal Paid => CashNet + Receivable;

    /// <summary>Trần hoàn = số nhỏ hơn giữa số khách đang thừa (<c>−Balance</c>) và tiền thật đã thu ròng; không âm (bill không thừa ⇒ 0).</summary>
    public decimal RefundableMax => Math.Max(0m, Math.Min(0m - Balance, CashNet));

    /// <summary>Cộng hai tập dòng: cộng từng thành phần (trần hoàn tính lại từ tổng).</summary>
    /// <param name="left">Tập thứ nhất.</param>
    /// <param name="right">Tập thứ hai.</param>
    /// <returns>Tiền của tập hợp.</returns>
    public static FolioMoney operator +(FolioMoney left, FolioMoney right)
        => new(left.Service + right.Service, left.CashNet + right.CashNet, left.Deposit + right.Deposit, left.Receivable + right.Receivable, left.Balance + right.Balance);
}
