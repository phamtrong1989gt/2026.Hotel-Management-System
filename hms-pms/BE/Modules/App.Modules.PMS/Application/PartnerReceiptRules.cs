namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, mã lỗi và thông điệp của Thu công nợ đối tác (MOD-08 · F-08-11, module #32). Thông điệp theo SRS (mục «Ngoại lệ &amp; mã lỗi» của F-08-11); câu không có ở SRS ghi [AI đề xuất].
/// Dùng lại hằng chung của MOD-08 ở <see cref="FolioRules"/> (ERR-BUSY / ERR-DAY / ERR-INPUT, định dạng tiền / ngày).
/// </summary>
public static class PartnerReceiptRules
{
    /// <summary>Chờ khoá quá hạn hoặc bế tắc ở lệnh của module này (giữ nguyên câu cũ; câu của Folio khác).</summary>
    public const string MsgErrSystemBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút";
    /// <summary>EPartnerReceiptKind.Receipt — phiếu thu (R-08-11-9).</summary>
    public const byte KindReceipt = 0;

    /// <summary>EPartnerReceiptKind.Reversal — phiếu đảo (R-08-11-9).</summary>
    public const byte KindReversal = 1;

    /// <summary>Tên đối tượng nhật ký (<c>ObjectType</c>, R-08-11-49).</summary>
    public const string LogObject = "PartnerReceipt";

    /// <summary>Tối đa dòng phân bổ mỗi phiếu (R-08-11-27).</summary>
    public const int MaxAllocationLines = 200;

    /// <summary>Trần số Receivable còn nợ nạp vào hộp lập phiếu (R88; decisions #20).</summary>
    public const int MaxCreateReceivables = 500;

    /// <summary>Cỡ trang mặc định (DC-14, R-08-11-42).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (DC-14).</summary>
    public const int MaxPageSize = 100;

    /// <summary>Độ dài tối đa của ghi chú / lý do đảo (R-08-11-22, R-08-11-35).</summary>
    public const int NoteMaxLength = 500;

    /// <summary>Độ dài tối đa của mã tham chiếu (R-08-11-20).</summary>
    public const int PaymentRefMaxLength = 50;

    /// <summary>Số tiền tối đa (R-08-11-18).</summary>
    public const decimal MaxAmount = 9_999_999_999_999m;

    /// <summary>Tối đa mã đơn mỗi lần lọc VW-20 (R-08-11-45).</summary>
    public const int MaxViewReservations = 100;

    /// <summary>Khoảng ngày tối đa khi lọc phiếu ở VW-20, hai đầu tính cả (R-08-11-46).</summary>
    public const int MaxViewDays = 366;

    /// <summary>Mã ERR-STATE: trạng thái đổi dưới khoá (R-08-11-30).</summary>
    public const string ReasonStateChanged = "PARTNER_RECEIPT_STATE_CHANGED";

    /// <summary>Mã lỗi NoDebt (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeNoDebt = "NO_DEBT";

    /// <summary>Mã lỗi HotelMismatch (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";

    /// <summary>Mã lỗi NotFound (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Mã lỗi ServiceInvalid (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeServiceInvalid = "SERVICE_INVALID";

    /// <summary>Mã lỗi CashNotSupported (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeCashNotSupported = "CASH_NOT_SUPPORTED";

    /// <summary>Mã lỗi AmountZero (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeAmountZero = "AMOUNT_ZERO";

    /// <summary>Mã lỗi AmountExceedsDebt (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeAmountExceedsDebt = "AMOUNT_EXCEEDS_DEBT";

    /// <summary>Mã lỗi PaymentRefRequired (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodePaymentRefRequired = "PAYMENT_REF_REQUIRED";

    /// <summary>Mã lỗi AllocationExceedsAmount (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeAllocationExceedsAmount = "ALLOCATION_EXCEEDS_AMOUNT";

    /// <summary>Mã lỗi AllocationInvalid (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeAllocationInvalid = "ALLOCATION_INVALID";

    /// <summary>Mã lỗi AllocationTooMany (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeAllocationTooMany = "ALLOCATION_TOO_MANY";

    /// <summary>Mã lỗi ReasonRequired (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeReasonRequired = "REASON_REQUIRED";

    /// <summary>Mã lỗi ReverseNotAllowed (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string CodeReverseNotAllowed = "REVERSE_NOT_ALLOWED";

    /// <summary>Mã lỗi R-08-11-39: huỷ / đảo dấu Receivable đã có phiếu thu (chưa đảo) phân bổ — Folio dùng (F-08-04).</summary>
    public const string CodeReceivableAllocated = "RECEIVABLE_ALLOCATED";

    /// <summary>Thông điệp R-08-11-39.</summary>
    public const string MsgReceivableAllocated = "Khoản công nợ đã có phiếu thu phân bổ, đảo phiếu thu trước";

    /// <summary>Mã lỗi R-08-11-54: huỷ Receivable làm công nợ đối tác SAU huỷ nhỏ hơn 0 — Folio dùng (F-08-04). [AI-PROPOSED] tên mã theo khuôn `RECEIVABLE_ALLOCATED`.</summary>
    public const string CodeDebtNegativeAfterCancel = "DEBT_NEGATIVE_AFTER_CANCEL";

    /// <summary>Thông điệp R-08-11-54 — <paramref name="debtAfter"/> = công nợ của đối tác SAU huỷ (số âm); câu báo nêu số âm đó theo kiểu Việt. [AI-PROPOSED] câu chữ.</summary>
    /// <param name="debtAfter">Công nợ sau huỷ (nhỏ hơn 0).</param>
    /// <returns>Câu thông báo.</returns>
    public static string MsgDebtNegativeAfterCancel(decimal debtAfter) => $"Huỷ khoản này làm công nợ đối tác âm {FolioRules.FormatMoney(-debtAfter)}, đảo phiếu thu đã thu dư trước";

    /// <summary>Thông điệp NoDebt (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgNoDebt = "Đối tác không có công nợ cần thu";

    /// <summary>Thông điệp NoPaymentService (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgNoPaymentService = "Khách sạn chưa cấu hình dịch vụ thanh toán không tiền mặt";

    /// <summary>Thông điệp CashNotSupported (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgCashNotSupported = "Thu công nợ bằng tiền mặt chưa hỗ trợ. Đối tác trả tiền mặt tại quầy: nên đề nghị đối tác chuyển khoản; nếu đã nhận tiền mặt thì ghi nhận ngoài phần mềm, két sẽ thừa đúng số tiền đó nên người đóng ca ghi giải trình ở lý do chênh lệch của ca";

    /// <summary>Thông điệp ServiceInvalid (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgServiceInvalid = "Dịch vụ thanh toán không hợp lệ";   // [AI đề xuất]

    /// <summary>Thông điệp AmountZero (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgAmountZero = "Số tiền không thể bằng 0";

    /// <summary>Thông điệp AmountInvalid (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgAmountInvalid = "Số tiền phải là số nguyên đồng từ 1 đến 9.999.999.999.999";   // [AI đề xuất]

    /// <summary>Thông điệp PaymentRefTooLong (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgPaymentRefTooLong = "Mã tham chiếu tối đa 50 ký tự";

    /// <summary>Thông điệp NoteTooLong (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgNoteTooLong = "Ghi chú tối đa 500 ký tự";

    /// <summary>Thông điệp AllocationExceedsAmount (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgAllocationExceedsAmount = "Tổng phân bổ vượt số tiền phiếu";

    /// <summary>Yêu cầu xuất Excel kèm dòng chọn / thiếu bộ lọc (màn công nợ không chọn dòng).</summary>
    public const string MsgExportByFilterOnly = "Công nợ đối tác chỉ xuất Excel theo bộ lọc đang chọn";   // [AI đề xuất]

    /// <summary>Thông điệp AllocationTooMany (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgAllocationTooMany = "Phiếu tối đa 200 dòng phân bổ, hãy chia thành nhiều phiếu";

    /// <summary>Thông điệp AllocationNotReceivable (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgAllocationNotReceivable = "Giao dịch phân bổ không phải khoản công nợ của đối tác";   // [AI đề xuất]

    /// <summary>Thông điệp ReasonRequired (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgReasonRequired = "Hãy nhập lý do đảo phiếu";   // [AI đề xuất]

    /// <summary>Thông điệp ReasonTooLong (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgReasonTooLong = "Lý do tối đa 500 ký tự";

    /// <summary>Thông điệp ReverseNotAllowed (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgReverseNotAllowed = "Phiếu đã bị đảo hoặc là phiếu đảo, không đảo được";   // [AI đề xuất]

    /// <summary>Thông điệp ListEmpty (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgListEmpty = "Danh sách đơn không được rỗng";

    /// <summary>Thông điệp ListTooLong (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgListTooLong = "Danh sách đơn tối đa 100 mã";

    /// <summary>Thông điệp DateFromAfterTo (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgDateFromAfterTo = "Từ ngày không được lớn hơn đến ngày";

    /// <summary>Thông điệp DateRangeTooLong (F-08-11 «Ngoại lệ &amp; mã lỗi»).</summary>
    public const string MsgDateRangeTooLong = "Khoảng ngày tối đa là 366 ngày, hai đầu tính cả";

    /// <summary>Thông điệp trần công nợ (R-08-11-19) — <paramref name="debt"/> = công nợ còn lại.</summary>
    /// <param name="debt">Công nợ còn lại.</param>
    /// <returns>Câu thông báo.</returns>
    public static string AmountExceedsDebt(decimal debt) => $"Số tiền vượt công nợ còn lại {FolioRules.FormatMoney(Math.Max(debt, 0))}";

    /// <summary>Thông điệp số phân bổ sai (R-08-11-25) — <paramref name="outstanding"/> = phần còn nợ của giao dịch.</summary>
    /// <param name="outstanding">Phần còn nợ của giao dịch.</param>
    /// <returns>Câu thông báo.</returns>
    public static string AllocationInvalid(decimal outstanding) => $"Số phân bổ từ 0 đến phần còn nợ của giao dịch {FolioRules.FormatMoney(Math.Max(outstanding, 0))}";

    /// <summary>Cảnh báo mềm trùng mã tham chiếu (R-08-11-21).</summary>
    /// <param name="paymentRef">Mã tham chiếu.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string DuplicateRef(string paymentRef) => $"Mã tham chiếu {paymentRef} đã được ghi ở phiếu thu hoặc giao dịch thanh toán khác";

    /// <summary>Số nguyên đồng (không phần lẻ).</summary>
    /// <param name="value">Số cần kiểm.</param>
    /// <returns>true khi là số nguyên.</returns>
    public static bool IsWhole(decimal value) => value == decimal.Truncate(value);

    /// <summary>Số tiền phiếu hợp lệ: nguyên đồng, 1..<see cref="MaxAmount"/> (R-08-11-18).</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>true khi hợp lệ.</returns>
    public static bool IsValidAmount(decimal value) => value > 0 && value <= MaxAmount && IsWhole(value);
}
