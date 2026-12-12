using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Hằng số, mã lỗi, thông điệp và hàm thuần của ĐỢT 2 (A-111): chuyển trang / Folio (F-08-05), phiếu thanh toán (F-08-07), số dư và điều kiện trả phòng (F-08-09), thanh toán thay khách bỏ đi / các bill còn dư (F-08-03).</summary>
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

    /// <summary>Đền bù còn hiệu lực lớn hơn tiền dịch vụ còn lại của bill (R-08-02-38).</summary>
    public const string CodeCompensationOver = "COMPENSATION_OVER";

    // ── «Trả cho phòng» (R-08-03-41, dev 2026-12-11): phòng được TÍNH khoản tiền, độc lập với Folio chịu ghi; trống = theo Folio. ──
    public const string PayForRoom = "ROOM";
    public const string PayForDueRooms = "DUE_ROOMS";
    public const string PayForNone = "NONE";
    public const string MsgPayForInvalid = "Lựa chọn «Trả cho phòng» không hợp lệ";
    public const string MsgPayForRoom = "Chọn phòng được trả cho";
    public const string MsgPayForRefund = "Hoàn tiền hãy chọn một phòng hoặc «Không gắn phòng»";

    /// <summary>Phòng-đơn đã có phí huỷ còn hiệu lực (R-06-11-16).</summary>
    public const string CodeFeeAlreadyCharged = "FEE_ALREADY_CHARGED";

    public static string MsgFeeAlreadyCharged(decimal amount)
        => $"Phòng này đã ghi phí huỷ {FormatMoney(amount)}, muốn đổi số phí hãy huỷ dòng phí cũ trước";
    public const string CodeAdjustmentPair = "ADJUSTMENT_PAIR";
    public const string CodeAdjustedAfterClose = "ADJUSTED_AFTER_CLOSE";
    public const string CodeBalanceMismatch = "BALANCE_MISMATCH";
    public const string CodeBillNoDebt = "BILL_NO_DEBT";
    public const string CodeOnBehalfCap = "ONBEHALF_CAP";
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
    public const string MsgNullLine = "Danh sách trong lệnh có dòng trống, hãy mở lại hộp rồi làm lại";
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

    /// <summary>Một dòng hiệu lực để so đền bù với tiền dịch vụ của bill (R-08-02-38).</summary>
    /// <param name="Id">Mã giao dịch (dòng sắp ghi dùng số âm tạm).</param>
    /// <param name="FolioReservationRoomId">Folio.</param>
    /// <param name="Page">Trang.</param>
    /// <param name="Total"><c>Total</c> có dấu.</param>
    /// <param name="IsService">Doanh thu (<c>Nature</c> 0) không phải đền bù.</param>
    /// <param name="IsCompensation">Đền bù.</param>
    /// <param name="AdjustsId">Gốc của dòng điều chỉnh sau Check-out (ghi ở sổ quỹ chung) — tiền giảm tính về bill của gốc.</param>
    public sealed record FolioCompensationRow(int Id, int? FolioReservationRoomId, int Page, decimal Total, bool IsService, bool IsCompensation, int? AdjustsId);

    /// <summary>
    /// Thao tác làm đền bù còn hiệu lực của một bill LỚN HƠN tiền dịch vụ còn lại (hoặc phần vượt lớn thêm) ⇒ trả (tiền dịch vụ, đền bù) của bill vi phạm đầu tiên; null = hợp lệ.
    /// Bill đã vượt sẵn từ dữ liệu cũ chỉ bị chặn khi thao tác làm vượt thêm. Thuần.
    /// </summary>
    public static (decimal Service, decimal Compensation)? FindCompensationOver(IReadOnlyCollection<FolioCompensationRow> before, IReadOnlyCollection<FolioCompensationRow> after)
    {
        var old = CompensationByBill(before);
        foreach (var (bill, now) in CompensationByBill(after).OrderBy(x => x.Key.Folio ?? int.MinValue).ThenBy(x => x.Key.Page))
        {
            var was = old.TryGetValue(bill, out var o) ? Math.Max(0, o.Compensation - o.Service) : 0;
            if (now.Compensation > 0 && now.Compensation - now.Service > was)
                return (now.Service, now.Compensation);
        }

        return null;
    }

    private static Dictionary<(int? Folio, int Page), (decimal Service, decimal Compensation)> CompensationByBill(IReadOnlyCollection<FolioCompensationRow> rows)
    {
        var byId = rows.ToDictionary(x => x.Id);
        return rows.Select(x => (Bill: x.AdjustsId is { } rootId && byId.TryGetValue(rootId, out var root) ? (root.FolioReservationRoomId, root.Page) : (x.FolioReservationRoomId, x.Page), Row: x))
            .GroupBy(x => x.Bill)
            .ToDictionary(g => ((int?)g.Key.FolioReservationRoomId, g.Key.Page),
                g => (g.Where(x => x.Row.IsService).Sum(x => x.Row.Total), 0m - g.Where(x => x.Row.IsCompensation).Sum(x => x.Row.Total)));
    }

    /// <summary>Câu chặn đền bù vượt tiền dịch vụ còn lại (R-08-02-38).</summary>
    public static string MsgCompensationOver(decimal service, decimal compensation)
        => $"Tiền dịch vụ còn lại của bill ({FormatMoney(service)}) nhỏ hơn số đền bù đang ghi ({FormatMoney(compensation)}), hãy huỷ dòng đền bù trước";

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
    /// Các số cuối Phiếu thanh toán (R-08-07-9, D89), tính trên giao dịch HIỆU LỰC của phạm vi in, số CÓ DẤU (dương = đã thu / đã ghi nợ ròng): «Tổng tiền dịch vụ» = tổng
    /// <c>Total</c> Revenue; «Tổng đã thanh toán» = −tổng <c>Total</c> Payment, Deposit và Refund (KHÔNG gồm công nợ); «Công nợ đối tác» = −tổng <c>Total</c> Receivable
    /// (dòng riêng); «Còn lại» = tổng <c>Total</c> = dịch vụ − đã thanh toán − công nợ.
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
        // Sổ ghi khoản thu / công nợ bằng số ÂM ⇒ đổi dấu (KHÔNG lấy trị tuyệt đối: đảo khoản thu của ngày trước làm phần ròng đổi chiều, phiếu phải in số âm).
        return (service, 0m - (paymentDeposit + refund), 0m - receivable, list.Sum(x => x.Total));
    }
}
