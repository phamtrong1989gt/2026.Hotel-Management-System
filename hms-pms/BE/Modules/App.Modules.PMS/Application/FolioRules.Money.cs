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

    /// <summary>Đuôi câu chặn lệnh Chuyển / «Chia cho các phòng» làm tiền thật của bill âm (A-235, R-08-05-12 (c)).</summary>
    public const string HintCashNegative = " vì bill đã hoàn tiền: hãy chuyển cả dòng hoàn tiền đi cùng, hoặc chia phiếu để phần đã hoàn ở lại";

    /// <summary>Đuôi câu khi bill vi phạm là bill ĐÍCH của lệnh Chuyển: nhận dòng hoàn tiền mà chưa thu đủ (R-08-05-12 (c)).</summary>
    public const string HintCashNegativeTarget = " vì bill này chưa thu đủ cho dòng hoàn tiền chuyển đến: hãy chuyển cả dòng thu tiền đi cùng";

    /// <summary>
    /// Điều kiện (c) của R-08-05-12 (A-235): sau Chuyển / Chia, tiền thật đã thu ròng (<see cref="MoneyOf"/> → <see cref="FolioMoney.CashNet"/>) của mỗi bill bị chạm không được ÂM VÀ thấp hơn trước lệnh
    /// (bill vốn đã âm mà lệnh không làm thấp hơn thì không chặn). Trả bill vi phạm ĐẦU TIÊN theo (Folio, trang) — cùng thứ tự với <see cref="FindSignViolation"/> — hoặc null khi hợp lệ.
    /// Dòng gây = dòng RỜI bill mang tiền thật dương, hoặc dòng ĐẾN bill mang tiền thật âm (so theo <c>Id</c> giữa hai tập; dòng sắp ghi chưa có <c>Id</c> đặt 0). Thuần.
    /// </summary>
    /// <param name="before">Mọi giao dịch hiệu lực của đơn TRƯỚC lệnh.</param>
    /// <param name="after">Mọi giao dịch hiệu lực của đơn SAU lệnh.</param>
    /// <param name="touched">Các bill bị chạm (nguồn và đích).</param>
    /// <returns>(Folio, trang, tiền thật sau lệnh (âm), mã các dòng gây) hoặc null.</returns>
    public static (int? FolioReservationRoomId, int Page, decimal CashNet, IReadOnlyList<int> TransactionIds)? FindCashNegative(
        IEnumerable<FolioCashRow> before, IEnumerable<FolioCashRow> after, IEnumerable<(int? Folio, int Page)> touched)
    {
        var old = before.ToList();
        var next = after.ToList();
        foreach (var (folio, page) in touched.Distinct().OrderBy(x => x.Folio ?? int.MinValue).ThenBy(x => x.Page))
        {
            var was = old.Where(x => x.FolioReservationRoomId == folio && x.Page == page).ToList();
            var now = next.Where(x => x.FolioReservationRoomId == folio && x.Page == page).ToList();
            var cashNow = CashOf(now);
            if (cashNow >= 0 || cashNow >= CashOf(was))
                continue;
            var left = was.Where(x => CashOf([x]) > 0 && now.All(n => n.Id != x.Id));
            var arrived = now.Where(x => CashOf([x]) < 0 && was.All(w => w.Id != x.Id));
            return (folio, page, cashNow, left.Concat(arrived).Select(x => x.Id).ToList());
        }

        return null;

        static decimal CashOf(IEnumerable<FolioCashRow> rows) => MoneyOf(rows.Select(x => (x.Nature, x.PaymentKind, x.Total))).CashNet;
    }

    /// <summary>Câu báo của lệnh Chuyển làm tiền thật của bill âm (mã <c>SIGN_RULE</c>, A-235); [M] = trị tuyệt đối của số âm.</summary>
    /// <param name="folioRoomId">Phòng-đơn của Folio; null = sổ quỹ chung (MAIN).</param>
    /// <param name="page">Trang của bill.</param>
    /// <param name="cashNet">Tiền thật đã thu ròng SAU lệnh (âm).</param>
    /// <param name="intoTarget">true = bill vi phạm là bill ĐÍCH của lệnh.</param>
    /// <returns>Câu thông điệp.</returns>
    public static string MsgMoveCashNegative(int? folioRoomId, int page, decimal cashNet, bool intoTarget, PmsRoomLabels? names = null)
        => MsgCashNegative("Chuyển", folioRoomId, page, cashNet, intoTarget ? HintCashNegativeTarget : HintCashNegative, names);

    /// <summary>Như <see cref="MsgMoveCashNegative"/> cho lệnh «Chia cho các phòng» («Chia làm …»).</summary>
    /// <param name="folioRoomId">Phòng-đơn của Folio; null = sổ quỹ chung (MAIN).</param>
    /// <param name="page">Trang của bill.</param>
    /// <param name="cashNet">Tiền thật đã thu ròng SAU lệnh (âm).</param>
    /// <returns>Câu thông điệp.</returns>
    public static string MsgSplitCashNegative(int? folioRoomId, int page, decimal cashNet, PmsRoomLabels? names = null) => MsgCashNegative("Chia", folioRoomId, page, cashNet, HintCashNegative, names);

    private static string MsgCashNegative(string verb, int? folioRoomId, int page, decimal cashNet, string hint, PmsRoomLabels? names)
        => $"{verb} làm tiền thật đã thu của bill ({(names ?? PmsRoomLabels.Empty).Folio(folioRoomId)}, trang {page}) âm {FormatMoney(Math.Abs(cashNet))}{hint}";

    /// <summary>Đầu câu của PAY_ALL_BILLS khi MỘT bill vướng trần hoàn: «Bill (Folio [tên], trang [n]): » (R-08-03-28); nối trước <see cref="MsgRefundCap"/> theo bill.</summary>
    /// <param name="folioRoomId">Phòng-đơn của Folio; null = sổ quỹ chung (MAIN).</param>
    /// <param name="page">Trang của bill.</param>
    /// <returns>Đoạn đầu câu.</returns>
    public static string MsgBillPrefix(int? folioRoomId, int page, PmsRoomLabels? names = null) => $"Bill ({(names ?? PmsRoomLabels.Empty).Folio(folioRoomId)}, trang {page}): ";
}
