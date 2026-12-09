using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Hằng số, mã lỗi, thông điệp và hàm thuần của ĐỢT 2 (A-111): chuyển trang / Folio (F-08-05), phiếu thanh toán (F-08-07), số dư và điều kiện trả phòng (F-08-09), thanh toán thay khách bỏ đi / các bill còn dư (F-08-03), huỷ và ghi lại (F-08-04).</summary>
public static partial class FolioRules
{
    /// <summary>Tối đa bill cho một lệnh thanh toán các bill còn số dư (R-08-03-30).</summary>
    public const int MaxPayAllBills = 200;

    /// <summary>Tối đa mã đơn của một truy vấn VW-06 / VW-22 (R-08-09-6, R-08-09-25).</summary>
    public const int MaxViewReservations = 100;
    public const int MaxCheckoutBillPages = 10;

    public const string CodeNoSelection = "NO_SELECTION";
    public const string CodeNotEffective = "NOT_EFFECTIVE";
    public const string CodePageInvalid = "PAGE_INVALID";
    public const string CodeFolioInvalid = "FOLIO_INVALID";
    public const string CodeSignRule = "SIGN_RULE";
    public const string CodeAdjustmentPair = "ADJUSTMENT_PAIR";
    public const string CodeAdjustedAfterClose = "ADJUSTED_AFTER_CLOSE";
    public const string CodeBalanceMismatch = "BALANCE_MISMATCH";
    public const string CodeBillNoDebt = "BILL_NO_DEBT";
    public const string CodeOnBehalfCap = "ONBEHALF_CAP";
    public const string CodeReplaceNotAllowed = "REPLACE_NOT_ALLOWED";
    public const string CodeNoChange = "NO_CHANGE";
    public const string CodeServiceInactive = "SERVICE_INACTIVE";
    public const string CodePaymentRefRequired = "PAYMENTREF_REQUIRED";
    public const string CodeAlreadyCancelled = "ALREADY_CANCELLED";

    public const string MsgPageTargetInvalid = "Trang đích không hợp lệ";
    public const string MsgFolioTargetInvalid = "Folio đích không hợp lệ";
    public const string MsgNoteTooLong = "Ghi chú tối đa 500 ký tự";
    public const string MsgOnBehalfNoDebt = "Bill không có số còn nợ để thanh toán thay";
    public const string MsgAdjustedAfterClose = "Giao dịch đã được điều chỉnh sau Check-out hoặc sau đóng ngày, không chuyển trang hoặc chuyển Folio được";
    public const string MsgMoveBalanceMismatch = "Tổng số dư của đơn lệch sau khi chuyển; đã huỷ toàn bộ, không ghi gì";
    public const string MsgPayAllInput = "Lệnh thiếu số dư kỳ vọng của các bill, hãy mở lại hộp thoại rồi làm lại";
    public const string MsgReplaceDiscountMissing = "Giao dịch cũ có chiết khấu, lệnh phải gửi lại chiết khấu (phần trăm hoặc số tiền; 0 nếu bỏ chiết khấu), hãy mở lại hộp rồi làm lại";
    public const string MsgNullLine = "Danh sách trong lệnh có dòng trống, hãy mở lại hộp rồi làm lại";
    public const string MsgReplaceNoChange = "Chưa có thay đổi nào; không huỷ và ghi lại";
    public const string MsgReplaceReason = "Phải nhập lý do huỷ và ghi lại";
    public const string MsgReceiptNoFolio = "Hãy chọn Folio";
    public const string MsgReceiptEmpty = "Folio này chưa có giao dịch";
    public const string MsgReceiptPageInvalid = "Trang không có giao dịch hiệu lực";
    public const string MsgReceiptTitle = "PHIẾU THANH TOÁN FOLIO";
    public const string MsgReceiptNotInvoice = "Phiếu này không có giá trị hoá đơn";
    public const string MsgPrintLogFailed = "Không ghi nhận được lần in, hãy thử lại";

    public static string MsgOnBehalfCap(decimal debt) => $"Số tiền vượt số còn nợ {FormatMoney(debt)} của bill";

    public static string MsgMoveLimit(int count) => $"Một lệnh chuyển tối đa {MaxCancelCount} giao dịch, bạn đã chọn {count}";

    public static string MsgPayAllLimit(int count) => $"Một lệnh thanh toán tối đa {MaxPayAllBills} bill, bạn đã chọn {count}";

    public static string MsgAdjustmentPair(int rootId) => $"Dòng điều chỉnh phải chuyển cùng giao dịch gốc {rootId}";

    public static string MsgSignRule(int? folioRoomId, int page, int transactionId)
        => $"Chuyển làm bill (Folio {FolioName(folioRoomId)}, trang {page}) vi phạm điều kiện hoàn tiền hoặc đền bù của giao dịch {transactionId}";

    public static string MsgBillChanged(int? folioRoomId, int page, decimal expected, decimal actual)
        => $"Số dư của bill (Folio {FolioName(folioRoomId)}, trang {page}) đã đổi từ {FormatMoney(expected)} sang {FormatMoney(actual)}, hãy mở lại hộp thoại";

    /// <summary>
    /// DC-16 (R-08-09-17, D33): đơn HOÀN TẤT khi mọi phòng-đơn thuộc nhóm Cuối (Checkout, Cancel, NoShow), tổng <c>Total</c> của đơn bằng 0 VÀ MỌI bill của mọi Folio (kể cả sổ quỹ chung) bằng 0 — kiểm theo TỪNG bill, không chỉ theo tổng Folio.
    /// Đơn không có phòng-đơn nào không là «hoàn tất» (không có gì để đóng).
    /// </summary>
    /// <param name="statuses">Trạng thái của MỌI phòng-đơn của đơn.</param>
    /// <param name="bills">Tổng theo bill của đơn (kể cả trang 100).</param>
    /// <returns>true khi đơn hoàn tất.</returns>
    public static bool IsOrderCompleted(IReadOnlyCollection<EReservationRoomStatus> statuses, IReadOnlyList<FolioBillTotal> bills)
        => statuses.Count > 0 && statuses.All(x => !IsOpenGroup(x)) && bills.Sum(x => x.Total) == 0 && bills.All(x => x.Total == 0);

    /// <summary>Một dòng giao dịch HIỆU LỰC (không ở trang 100) dùng cho kiểm dấu bill sau chuyển (R-08-05-12).</summary>
    /// <param name="Id">Mã giao dịch.</param>
    /// <param name="FolioReservationRoomId">Folio (sau chuyển).</param>
    /// <param name="Page">Trang (sau chuyển).</param>
    /// <param name="Total"><c>Total</c> có dấu.</param>
    /// <param name="IsRefund">Giao dịch hoàn tiền (Payment, <c>PaymentKind</c> Refund).</param>
    /// <param name="IsCompensation">Giao dịch đền bù (gán <c>COMPENSATION</c>).</param>
    public sealed record FolioSignRow(int Id, int? FolioReservationRoomId, int Page, decimal Total, bool IsRefund, bool IsCompensation);

    /// <summary>
    /// Điều kiện dấu của bill sau chuyển (R-08-05-12, D89): theo thứ tự <c>Id</c> tăng dần của giao dịch hiệu lực còn lại của MỖI bill bị chạm: (a) với mỗi dòng Refund, tổng <c>Total</c> của các giao dịch cùng bill có <c>Id</c> không lớn hơn <c>Id</c> của nó phải KHÔNG DƯƠNG;
    /// (b) với mỗi dòng <c>COMPENSATION</c>, tổng như vậy phải KHÔNG ÂM. Trả dòng vi phạm ĐẦU TIÊN theo (bill, Id) hoặc null khi hợp lệ.
    /// </summary>
    /// <param name="rows">Mọi giao dịch hiệu lực của đơn SAU khi chuyển.</param>
    /// <param name="touched">Các bill bị chạm (nguồn và đích).</param>
    /// <returns>(Folio, trang, mã giao dịch vi phạm) hoặc null.</returns>
    public static (int? FolioReservationRoomId, int Page, int TransactionId)? FindSignViolation(IEnumerable<FolioSignRow> rows, IEnumerable<(int? Folio, int Page)> touched)
    {
        var all = rows.ToList();
        foreach (var (folio, page) in touched.Distinct().OrderBy(x => x.Folio ?? int.MinValue).ThenBy(x => x.Page))
        {
            var running = 0m;
            foreach (var row in all.Where(x => x.FolioReservationRoomId == folio && x.Page == page).OrderBy(x => x.Id))
            {
                running += row.Total;
                if ((row.IsRefund && running > 0) || (row.IsCompensation && running < 0))
                    return (folio, page, row.Id);
            }
        }

        return null;
    }

    /// <summary>
    /// Các đêm CÒN THIẾU tiền phòng của phòng-đơn thuê NGÀY (R-08-09-10, 11, 13): mỗi đêm d có d không trước ngày nhận, d KHÔNG sau ngày hệ thống và d NHỎ HƠN ngày trả kiểm phải ĐỦ; đêm đủ khi đã có giao dịch tiền phòng gốc hiệu lực (kể cả đã giảm hết do tặng đêm) hoặc được miễn (giá chốt 0, hoặc đêm bị cắt không còn hiệu lực).
    /// <paramref name="sameDayCheckout"/> true (ra trong ngày nhận phòng) ⇒ không đêm nào đòi tiền. Đêm của ngày hệ thống VẪN đòi.
    /// </summary>
    /// <param name="checkIn">Ngày nhận (giờ nhận của phòng-đơn).</param>
    /// <param name="checkout">Ngày trả kiểm.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="sameDayCheckout">Ra trong ngày nhận phòng.</param>
    /// <param name="paidNights">Các đêm đã có tiền phòng gốc hiệu lực.</param>
    /// <param name="exemptNights">Các đêm được miễn (giá chốt 0 hoặc bị cắt).</param>
    /// <returns>Các đêm còn thiếu, tăng dần.</returns>
    public static List<DateTime> MissingNights(DateTime checkIn, DateTime checkout, DateTime systemDate, bool sameDayCheckout, ISet<DateTime> paidNights, ISet<DateTime> exemptNights)
    {
        var missing = new List<DateTime>();
        if (sameDayCheckout)
            return missing;
        for (var night = checkIn.Date; night < checkout.Date && night <= systemDate.Date; night = night.AddDays(1))
        {
            if (!paidNights.Contains(night) && !exemptNights.Contains(night))
                missing.Add(night);
        }

        return missing;
    }

    /// <summary>
    /// Các số cuối Phiếu thanh toán (R-08-07-9, D89), tính trên giao dịch HIỆU LỰC của phạm vi in: «Tổng tiền dịch vụ» = tổng <c>Total</c> Revenue; «Tổng đã thanh toán» = |tổng <c>Total</c> Payment và Deposit| TRỪ tổng <c>Total</c> Refund (KHÔNG gồm công nợ);
    /// «Công nợ đối tác» = |tổng <c>Total</c> Receivable| (dòng riêng, KHÔNG cộng vào đã thanh toán); «Còn lại» = tổng <c>Total</c> của phạm vi in = dịch vụ − đã thanh toán − công nợ.
    /// </summary>
    /// <param name="rows">(<c>Nature</c>, <c>PaymentKind</c>, <c>Total</c>) của giao dịch hiệu lực.</param>
    /// <returns>Dịch vụ, đã thanh toán, công nợ, còn lại.</returns>
    public static (decimal Service, decimal Paid, decimal Receivable, decimal Balance) ReceiptTotals(IEnumerable<(byte Nature, byte? PaymentKind, decimal Total)> rows)
    {
        var list = rows.ToList();
        var service = list.Where(x => x.Nature == 0).Sum(x => x.Total);
        var paymentDeposit = list.Where(x => x.Nature == 1 && x.PaymentKind is 0 or 1).Sum(x => x.Total);
        var refund = list.Where(x => x.Nature == 1 && x.PaymentKind == 2).Sum(x => x.Total);
        var receivable = list.Where(x => x.Nature == 1 && x.PaymentKind == 3).Sum(x => x.Total);
        return (service, Math.Abs(paymentDeposit) - refund, Math.Abs(receivable), list.Sum(x => x.Total));
    }
}
