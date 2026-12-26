using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tiền của bill (A-232, F-08-03 R-08-03-13): MỘT hàm tính tiền của tập dòng giao dịch + câu báo trần hoàn. Đây là định nghĩa DUY NHẤT của «tiền DV · tiền thật đã thu ròng · công nợ · số dư · trần hoàn»;
/// mọi nơi khác trong Folio gọi hàm này, KHÔNG tự lọc <c>PaymentKind</c> để cộng tiền (test kiến trúc <c>FolioMoneyDefinitionRulesTests</c>).
/// </summary>
public static partial class FolioRules
{
    /// <summary>Mã <c>PaymentKind</c> Đặt cọc.</summary>
    private const byte MoneyKindDeposit = 1;

    /// <summary>Mã <c>PaymentKind</c> Công nợ đối tác.</summary>
    private const byte MoneyKindReceivable = 3;

    /// <summary>Đầu câu báo vượt tiền thật đã thu của bill (R-08-03-13).</summary>
    public const string MsgRefundCapBill = "Hoàn tiền vượt số tiền thật đã thu của bill: chỉ hoàn được tối đa ";

    /// <summary>Đầu câu báo vượt tiền thật đã thu của CẢ ĐƠN (R-08-08-16, dòng cân của Điều chỉnh sau Check-out).</summary>
    public const string MsgRefundCapOrder = "Hoàn tiền vượt số tiền thật đã thu của đơn: chỉ hoàn được tối đa ";

    /// <summary>Nối thêm khi bill có công nợ đối tác (R-08-03-13).</summary>
    public const string HintRefundCapReceivableBill = "Phần thừa đến từ công nợ đối tác: hãy huỷ khoản công nợ rồi ghi lại số đúng";

    /// <summary>Nối thêm khi đơn có công nợ đối tác (R-08-08-16).</summary>
    public const string HintRefundCapReceivableOrder = "Phần thừa đến từ công nợ đối tác: hãy đảo khoản công nợ trong cùng lần điều chỉnh rồi ghi dòng cân công nợ đúng số";

    /// <summary>
    /// Hàm làm gì: tính tiền của một tập dòng giao dịch — Tiền DV = Σ <c>Total</c> <c>Nature</c> 0; tiền thật đã thu ròng (<see cref="FolioMoney.CashNet"/>) = −Σ <c>Total</c> <c>Nature</c> 1 loại Thanh toán (0 hoặc trống),
    /// Đặt cọc (1), Hoàn tiền (2); công nợ = −Σ <c>Total</c> loại 3; số dư = Σ <c>Total</c> mọi dòng; trần hoàn = <c>max(0, min(−số dư, tiền thật))</c> (<see cref="FolioMoney.RefundableMax"/>).
    /// Tham số: <paramref name="rows"/> — (<c>Nature</c>, <c>PaymentKind</c>, <c>Total</c>) của các dòng CẦN tính (người gọi tự bỏ trang 100 khi luật của chỗ đó đòi). Trả về: <see cref="FolioMoney"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">(<c>Nature</c>, <c>PaymentKind</c>, <c>Total</c>) của các dòng giao dịch.</param>
    /// <returns>Tiền của tập dòng.</returns>
    public static FolioMoney MoneyOf(IEnumerable<(byte Nature, byte? PaymentKind, decimal Total)> rows)
    {
        decimal service = 0m, cashNet = 0m, deposit = 0m, receivable = 0m, balance = 0m;
        foreach (var (nature, kind, total) in rows)
        {
            balance += total;
            if (nature == 0)
            {
                service += total;
                continue;
            }

            if (nature != 1)
                continue;
            if (kind == MoneyKindReceivable)
            {
                receivable -= total;
                continue;
            }

            cashNet -= total;   // Thanh toán (0 / trống), Đặt cọc, Hoàn tiền (+ ⇒ trừ đi số đã thu)
            if (kind == MoneyKindDeposit)
                deposit -= total;
        }

        return new FolioMoney(service, cashNet, deposit, receivable, balance);
    }

    /// <summary>Tiền của CẢ ĐƠN từ tổng theo bill: cộng từng bill (<see cref="FolioBillTotal.Money"/>) trừ trang huỷ 100 (R-08-08-16).</summary>
    /// <param name="bills">Tổng theo bill của đơn.</param>
    /// <returns>Tiền của đơn không tính trang 100.</returns>
    public static FolioMoney OrderMoney(IEnumerable<FolioBillTotal> bills)
        => bills.Where(x => x.Page != CancelledPage).Aggregate(FolioMoney.Zero, (sum, bill) => sum + bill.Money);

    /// <summary>
    /// Câu báo vượt TIỀN THẬT đã thu (mã <c>REFUND_CAP</c>, A-232): «Hoàn tiền vượt số tiền thật đã thu của [bill | đơn]: chỉ hoàn được tối đa [M]» ([M] = trần hoàn, định dạng <see cref="FormatMoney"/>);
    /// có công nợ đối tác (<see cref="FolioMoney.Receivable"/> &gt; 0) VÀ tiền DV không âm (<see cref="FolioMoney.Service"/> ≥ 0) thì nối câu hướng dẫn theo phạm vi — giảm giá vượt tiền DV thì huỷ công nợ cũng không hoàn được
    /// (R-08-03-13 «Bổ sung A-232 (ii)», R-08-08-16 «Làm rõ A-232»).
    /// </summary>
    /// <param name="money">Tiền của phạm vi đang kiểm.</param>
    /// <param name="wholeOrder">true = phạm vi CẢ ĐƠN (dòng cân điều chỉnh); false = phạm vi bill.</param>
    /// <returns>Câu thông điệp.</returns>
    public static string MsgRefundCap(FolioMoney money, bool wholeOrder)
    {
        var head = (wholeOrder ? MsgRefundCapOrder : MsgRefundCapBill) + FormatMoney(money.RefundableMax);
        return money.Receivable > 0 && money.Service >= 0 ? head + ". " + (wholeOrder ? HintRefundCapReceivableOrder : HintRefundCapReceivableBill) : head;
    }

    /// <summary>Đầu câu của PAY_ALL_BILLS khi MỘT bill vướng trần hoàn: «Bill (Folio [tên], trang [n]): » (R-08-03-28); nối trước <see cref="MsgRefundCap"/> theo bill.</summary>
    /// <param name="folioRoomId">Phòng-đơn của Folio; null = sổ quỹ chung (MAIN).</param>
    /// <param name="page">Trang của bill.</param>
    /// <returns>Đoạn đầu câu.</returns>
    public static string MsgBillPrefix(int? folioRoomId, int page) => $"Bill (Folio {FolioName(folioRoomId)}, trang {page}): ";
}
