using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, câu chữ và hàm THUẦN của module Kiểm kê (#39 — MOD-12 F-12-04, F-12-06). Câu chữ theo «Ngoại lệ &amp; mã lỗi» của hai tệp chức năng; mã <c>ERR-*</c> dùng chung với #38 / #40
/// (<see cref="StockTransferRules"/>). Không chạm CSDL, không trạng thái — test được độc lập (<c>StockCountRulesTests</c>).
/// </summary>
public static class StockCountRules
{
    /// <summary>Cỡ trang mặc định (R-12-04-44, R-12-06-31 — DC-14).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Số kho tối đa của bộ lọc.</summary>
    public const int MaxWarehouseFilter = 100;

    /// <summary>Số dòng tối đa của một lệnh Lưu nháp (một trang — R-12-04-18) [AI-PROPOSED].</summary>
    public const int MaxDraftLines = 100;

    /// <summary>Số dòng tối đa mang ExpectedStock trong lệnh Xác nhận tồn mới / Duyệt (mọi dòng đã hiện, nhiều trang) [AI-PROPOSED].</summary>
    public const int MaxExpectedLines = 1000;

    /// <summary>Số mục tối đa của ô chọn sản phẩm [AI-PROPOSED].</summary>
    public const int MaxLookupItems = 20;

    /// <summary>Độ dài tối đa của lý do kiểm kê (R-12-04-5).</summary>
    public const int ReasonMaxLength = 400;

    /// <summary>Độ dài tối đa của ghi chú dòng (R-12-04-6).</summary>
    public const int LineNoteMaxLength = 400;

    /// <summary>Độ dài tối đa của ghi chú duyệt / lý do từ chối (R-12-06-7, 17).</summary>
    public const int ResolveNoteMaxLength = 500;

    /// <summary>Độ dài tối đa của thông điệp kết quả dòng (cột <c>ResultMessage</c>).</summary>
    public const int ResultMessageMaxLength = 500;

    /// <summary>Độ dài tối đa của ghi chú dòng kho (cột <c>StockMovement.Note</c> — R-12-04-28).</summary>
    public const int MovementNoteMaxLength = 500;

    /// <summary>Giới hạn một số đếm / một dòng kho (R-12-04-15, R-12-04-29).</summary>
    public const decimal MaxQuantity = 9999999.999m;

    /// <summary>Số chữ số thập phân tối đa của số đếm.</summary>
    public const int QuantityScale = 3;

    /// <summary>Ngưỡng CF-21 tối đa (13 chữ số — R-12-06-27, DC-11).</summary>
    public const decimal MaxThreshold = 9999999999999m;

    /// <summary>Tên đối tượng nhật ký (controller) — dùng khi ghi gộp nhiều dòng.</summary>
    public const string LogObject = "StockCount";

    // ── Mã kết quả riêng (F-12-04 / F-12-06 «Ngoại lệ & mã lỗi» — [AI đề xuất] tên mã) ──
    /// <summary>Phiếu không còn / khách sạn khác.</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Dữ liệu nhập sai (câu dưới ô — REQUIRED / LENGTH / PRODUCT_NOT_TRACKED / LINE_DUPLICATE gộp một mã máy).</summary>
    public const string CodeInvalid = "INVALID";

    /// <summary>Thao tác không áp cho trạng thái phiếu / dòng hiện tại.</summary>
    public const string CodeNotSupported = "NOT_SUPPORTED";

    /// <summary>Xoá phiếu có dòng Đã ghi / Khớp / Bỏ qua.</summary>
    public const string CodeDeleteNotAllowed = "DELETE_NOT_ALLOWED";

    /// <summary>Phiếu chưa có dòng.</summary>
    public const string CodeEmpty = "EMPTY";

    /// <summary>Dòng cần ghi thiếu / sai số đếm.</summary>
    public const string CodeCountInvalid = "COUNT_INVALID";

    /// <summary>Phiếu qua ngày có dòng vượt ngưỡng (R-12-04-24).</summary>
    public const string CodeSubmitAfterDay = "SUBMIT_AFTER_DAY";

    /// <summary>Duyệt phiếu qua ngày (R-12-06-8).</summary>
    public const string CodeApproveAfterDay = "APPROVE_AFTER_DAY";

    /// <summary>Người duyệt là người lập.</summary>
    public const string CodeApproverIsCreator = "APPROVER_IS_CREATOR";

    /// <summary>Người duyệt là người gửi.</summary>
    public const string CodeApproverIsSubmitter = "APPROVER_IS_SUBMITTER";

    /// <summary>Mã nguyên nhân ERR-STATE lưu ở <c>CommandRequest.ReasonCode</c>.</summary>
    public const string ReasonStateChanged = "STOCK_COUNT_CHANGED";

    // ── Câu chữ (SRS) ──
    /// <summary>R-12-04-5.</summary>
    public const string MsgReasonRequired = "Vui lòng nhập lý do kiểm kê.";

    /// <summary>R-12-04-5.</summary>
    public const string MsgReasonTooLong = "Lý do kiểm kê tối đa 400 ký tự.";

    /// <summary>R-12-04-6.</summary>
    public const string MsgLineNoteTooLong = "Ghi chú dòng tối đa 400 ký tự.";

    /// <summary>R-12-04-11.</summary>
    public const string MsgLineDuplicate = "Sản phẩm đã có trong phiếu";

    /// <summary>R-12-04-15.</summary>
    public const string MsgCountInvalid = "Số đếm phải từ 0 đến 9,999,999.999";

    /// <summary>R-12-04-15.</summary>
    public const string MsgCountRequired = "Dòng chưa có số đếm";

    /// <summary>Phiếu rỗng khi Ghi phiếu.</summary>
    public const string MsgEmpty = "Phiếu chưa có sản phẩm";

    /// <summary>NOT_SUPPORTED (F-12-04 Ngoại lệ — không có nút; gọi thẳng API).</summary>
    public const string MsgNotSupported = "Thao tác không áp dụng cho phiếu hoặc dòng ở trạng thái hiện tại.";

    /// <summary>DELETE_NOT_ALLOWED [AI đề xuất câu chữ].</summary>
    public const string MsgDeleteNotAllowed = "Phiếu đã có dòng ghi vào kho, không xoá được; phiếu được giữ làm chứng từ.";

    /// <summary>Dòng không thuộc phiếu.</summary>
    public const string MsgLineNotInCount = "Dòng không thuộc phiếu kiểm kê này.";

    /// <summary>Lệnh mang cùng một dòng hai lần (lessons #29).</summary>
    public const string MsgLineRepeated = "Một dòng xuất hiện hai lần trong lệnh.";

    /// <summary>Quá số dòng của một lệnh.</summary>
    public const string MsgTooManyLines = "Lệnh có quá nhiều dòng; lưu theo từng trang.";

    /// <summary>Post không nhận ExpectedStock (R-12-04-21 — lệnh không mang ExpectedStock).</summary>
    public const string MsgPostNoExpected = "Lệnh Ghi phiếu không mang tồn; dùng «Xác nhận tồn mới và ghi lại».";

    /// <summary>ConfirmPost mang dòng không phải Tồn đã đổi hoặc tồn khác tồn lúc ghi đã hiện (A-139 (1)).</summary>
    public const string MsgConfirmInvalid = "Chỉ xác nhận được dòng Tồn đã đổi với đúng tồn lúc ghi đã hiện; tải lại phiếu rồi làm lại.";

    /// <summary>Tồn trong lệnh sai dạng (quá 3 chữ số thập phân hoặc vượt cột decimal(15,3)).</summary>
    public const string MsgExpectedStockInvalid = "Tồn trong lệnh không hợp lệ; tải lại phiếu rồi làm lại.";

    /// <summary>Dòng đổi trong lúc ghi (A-139 (2)).</summary>
    public const string MsgLineChangedDuringPost = "Dòng đã đổi (số đếm, tồn hoặc đơn giá) trong lúc ghi nên chưa được ghi; tải lại phiếu rồi ghi lại.";

    /// <summary>Phiếu đạt trần số dòng (bằng trần một lệnh Duyệt / Xác nhận — A-131).</summary>
    public const string MsgTooManyCountLines = "Phiếu kiểm kê tối đa 1.000 dòng; lập phiếu khác cho phần còn lại.";

    /// <summary>Tồn tối đa của cột decimal(15,3).</summary>
    public const decimal MaxStockValue = 999999999999.999m;

    /// <summary>ConfirmPost thiếu dòng.</summary>
    public const string MsgConfirmNeedsLines = "Chưa có dòng tồn đã đổi nào để xác nhận.";

    /// <summary>R-12-04-30, R-12-06-14.</summary>
    public const string MsgSkipped = "Sản phẩm không còn theo dõi kho; dòng này được bỏ qua.";

    /// <summary>R-12-04-29.</summary>
    public const string MsgQuantityLimit = "Lệch vượt giới hạn một dòng kho.";

    /// <summary>Lỗi ghi một dòng (R-12-04-31) [AI đề xuất câu chữ].</summary>
    public const string MsgLineWriteFailed = "Ghi dòng này lỗi; dòng giữ kết quả cũ, thử ghi lại.";

    /// <summary>R-12-06-4.</summary>
    public const string MsgApproverIsCreator = "Người duyệt phải khác người lập phiếu.";

    /// <summary>R-12-06-4.</summary>
    public const string MsgApproverIsSubmitter = "Người duyệt phải khác người gửi phiếu.";

    /// <summary>R-12-06-6 — dòng hướng dẫn khi khoá nút.</summary>
    public const string MsgSecondPersonGuide = "Phiếu này chờ người khác duyệt (khác người lập và người gửi). Khách sạn chưa có người thứ hai có mã Duyệt thì nhờ quản trị cấp mã Duyệt cho người thứ hai ở core.";

    /// <summary>R-12-06-7.</summary>
    public const string MsgApproveNoteRequired = "Vui lòng nhập ghi chú.";

    /// <summary>R-12-06-17.</summary>
    public const string MsgRejectNoteRequired = "Vui lòng nhập lý do từ chối.";

    /// <summary>R-12-06-7, 17.</summary>
    public const string MsgResolveNoteTooLong = "Ghi chú tối đa 500 ký tự.";

    /// <summary>R-12-06-27.</summary>
    public const string MsgThresholdInvalid = "Ngưỡng duyệt phải là số nguyên từ 0 trở lên.";

    /// <summary>R-12-06-27.</summary>
    public const string MsgThresholdTooLong = "Ngưỡng duyệt tối đa 13 chữ số.";

    /// <summary>R-12-06-29.</summary>
    public const string MsgSecondPersonReminder = "Cần có ít nhất người thứ hai, khác người lập và người gửi phiếu, được cấp mã Duyệt ở core; chưa có thì phiếu vượt ngưỡng sẽ kẹt ở Chờ duyệt và bị NA-27 báo mỗi lần Đóng ngày.";

    /// <summary>Lần ghi đã bị mất cuộc đua (vỡ khoá duy nhất dòng) — dùng làm câu ERR-STATE dự phòng.</summary>
    public const string MsgStateFallback = "Phiếu kiểm kê đã đổi từ lúc bạn mở; tải lại phiếu rồi làm lại.";

    /// <summary>Kết quả dòng còn cần ghi (Chưa ghi hoặc Tồn đã đổi — R-12-04-20).</summary>
    /// <param name="result">Kết quả của dòng.</param>
    /// <returns>Còn cần ghi.</returns>
    public static bool NeedsPosting(EStockCountLineResult result) => result is EStockCountLineResult.NotPosted or EStockCountLineResult.StockChanged;

    /// <summary>Kết quả dòng đã xong (Đã ghi, Khớp, Bỏ qua — R-12-04-32).</summary>
    /// <param name="result">Kết quả của dòng.</param>
    /// <returns>Đã xong.</returns>
    public static bool IsDone(EStockCountLineResult result) => !NeedsPosting(result);

    /// <summary>Trạng thái cuối sau khi tính (R-12-04-32): có ít nhất một dòng và mọi dòng xong ⇒ Đã ghi; còn dòng cần ghi ⇒ giữ nguyên.</summary>
    /// <param name="results">Kết quả của mọi dòng.</param>
    /// <returns>True khi phiếu sang Đã ghi.</returns>
    public static bool AllDone(IReadOnlyCollection<EStockCountLineResult> results) => results.Count > 0 && results.All(IsDone);

    /// <summary>
    /// Hàm làm gì: kiểm một số đếm (R-12-04-15): null = chưa có; 0…9,999,999.999; tối đa 3 chữ số thập phân. Tham số: <paramref name="quantity"/>.
    /// Trả về: câu lỗi hoặc null khi hợp lệ (null cũng hợp lệ ở Lưu nháp — người dùng xoá số đếm). Tác dụng phụ: không.
    /// </summary>
    /// <param name="quantity">Số đếm.</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    public static string? CheckCount(decimal? quantity)
    {
        if (quantity is not { } value)
            return null;
        if (value < 0 || value > MaxQuantity || decimal.Round(value, QuantityScale) != value)
            return MsgCountInvalid;
        return null;
    }

    /// <summary>
    /// Hàm làm gì: chuẩn hoá chữ (cắt khoảng trắng đầu / cuối; rỗng ⇒ null). Tham số: <paramref name="text"/>. Trả về: chữ đã cắt hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Chữ thô.</param>
    /// <returns>Chữ đã cắt hoặc null.</returns>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>
    /// Hàm làm gì: Giá trị lệch = |lệch| × đơn giá, làm tròn NỬA LÊN về đồng (R-12-04-16, R-12-06-10). Tham số: <paramref name="difference"/>, <paramref name="unitPrice"/>.
    /// Trả về: giá trị lệch (≥ 0). Tác dụng phụ: không.
    /// </summary>
    /// <param name="difference">Lệch có dấu.</param>
    /// <param name="unitPrice">Đơn giá đã chép.</param>
    /// <returns>Giá trị lệch.</returns>
    public static decimal DifferenceValue(decimal difference, decimal unitPrice)
        => decimal.Round(Math.Abs(difference) * unitPrice, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Hàm làm gì: dòng vượt ngưỡng CF-21 (R-12-04-22, R-12-06-27): CF-21 đã đặt, lệch (3 số lẻ, không làm tròn) khác 0 VÀ (CF-21 = 0 HOẶC Giá trị lệch &gt; CF-21); bằng ngưỡng không vượt; CF-21 &gt; 0 thì đơn giá 0 không vượt.
    /// Tham số: <paramref name="difference"/> — số đếm trừ ExpectedStock; <paramref name="unitPrice"/>; <paramref name="threshold"/> — CF-21 (null = chưa đặt). Trả về: true khi vượt. Tác dụng phụ: không.
    /// </summary>
    /// <param name="difference">Lệch.</param>
    /// <param name="unitPrice">Đơn giá.</param>
    /// <param name="threshold">CF-21.</param>
    /// <returns>Vượt ngưỡng.</returns>
    public static bool OverThreshold(decimal difference, decimal unitPrice, decimal? threshold)
    {
        if (threshold is not { } limit || difference == 0)
            return false;
        return limit == 0 || DifferenceValue(difference, unitPrice) > limit;
    }

    /// <summary>
    /// Hàm làm gì: kiểm tồn mang trong lệnh Xác nhận tồn mới / Duyệt: tối đa 3 chữ số thập phân, |tồn| ≤ trần cột decimal(15,3). Tồn ÂM hợp lệ (R-12-04-13, R-12-06-10 «có thể âm»).
    /// Tham số: <paramref name="value"/>. Trả về: câu lỗi hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Tồn.</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    public static string? CheckExpectedStock(decimal value)
        => Math.Abs(value) > MaxStockValue || decimal.Round(value, QuantityScale) != value ? MsgExpectedStockInvalid : null;

    /// <summary>
    /// Hàm làm gì: kiểm ngưỡng CF-21 nhập (R-12-06-27). Tham số: <paramref name="value"/>. Trả về: câu lỗi hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Ngưỡng.</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    public static string? CheckThreshold(decimal? value)
    {
        if (value is not { } v || v < 0 || decimal.Truncate(v) != v)
            return MsgThresholdInvalid;
        return v > MaxThreshold ? MsgThresholdTooLong : null;
    }

    /// <summary>
    /// Hàm làm gì: dựng <c>Note</c> của dòng Điều chỉnh (R-12-04-28): «Phiếu kiểm kê [số]. [ghi chú dòng hoặc lý do]», cắt về 500 ký tự.
    /// Tham số: <paramref name="countId"/>, <paramref name="lineNote"/>, <paramref name="reason"/>. Trả về: ghi chú. Tác dụng phụ: không.
    /// </summary>
    /// <param name="countId">Số phiếu.</param>
    /// <param name="lineNote">Ghi chú dòng.</param>
    /// <param name="reason">Lý do kiểm kê.</param>
    /// <returns>Ghi chú dòng kho.</returns>
    public static string MovementNote(int countId, string? lineNote, string reason)
    {
        var text = $"Phiếu kiểm kê {countId}. {Clean(lineNote) ?? reason.Trim()}";
        return text.Length <= MovementNoteMaxLength ? text : text[..MovementNoteMaxLength];
    }

    /// <summary>Câu ERR-STATE (R-12-04-35, R-12-06-20).</summary>
    /// <param name="countId">Số phiếu.</param>
    /// <param name="current">Trạng thái hiện tại.</param>
    /// <returns>Câu lỗi.</returns>
    public static string StateChangedMessage(int countId, EStockCountStatus current)
        => $"Phiếu kiểm kê {countId} đã đổi từ lúc bạn mở (trạng thái hiện tại: {current.ToDisplayName()}); tải lại phiếu rồi làm lại.";

    /// <summary>Thông điệp dòng Tồn đã đổi (R-12-04-26).</summary>
    /// <param name="productName">Tên sản phẩm.</param>
    /// <param name="expected">Tồn lúc bắt đầu đếm.</param>
    /// <param name="actual">Tồn lúc ghi.</param>
    /// <returns>Thông điệp (≤ 500).</returns>
    public static string StockChangedMessage(string productName, decimal expected, decimal actual)
    {
        var text = $"Tồn của {productName} đã đổi từ {StockTransferRules.FormatQuantity(expected)} sang {StockTransferRules.FormatQuantity(actual)} kể từ lúc bắt đầu đếm; kiểm tra lại số đếm rồi xác nhận.";
        return text.Length <= ResultMessageMaxLength ? text : text[..ResultMessageMaxLength];
    }

    /// <summary>R-12-04-24.</summary>
    /// <param name="countDate">Ngày đếm.</param>
    /// <returns>Câu lỗi.</returns>
    public static string SubmitAfterDayMessage(DateTime countDate)
        => $"Phiếu lập ngày {StockTransferRules.FormatDate(countDate)} đã quá ngày, không gửi duyệt được; lập phiếu mới để đếm lại.";

    /// <summary>R-12-06-8.</summary>
    /// <param name="countDate">Ngày đếm.</param>
    /// <returns>Câu lỗi.</returns>
    public static string ApproveAfterDayMessage(DateTime countDate)
        => $"Phiếu kiểm kê lập ngày {StockTransferRules.FormatDate(countDate)} đã quá ngày; Từ chối phiếu rồi lập phiếu mới.";

    /// <summary>R-12-06-9 — dòng hướng dẫn của phiếu qua ngày.</summary>
    /// <param name="countDate">Ngày đếm.</param>
    /// <returns>Câu hướng dẫn.</returns>
    public static string OverdueGuideMessage(DateTime countDate)
        => $"Phiếu đã quá ngày {StockTransferRules.FormatDate(countDate)}: không duyệt được; người thứ hai Từ chối rồi lập phiếu mới.";

    /// <summary>
    /// Hàm làm gì: mốc <c>UpdatedDate</c> mới LỚN HƠN mốc cũ (R-12-04-35), cắt về mili-giây để so khớp với giá trị client gửi lại (JSON / JavaScript giữ mili-giây).
    /// Tham số: <paramref name="now"/> — đồng hồ; <paramref name="previous"/> — mốc cũ. Trả về: mốc mới. Tác dụng phụ: không.
    /// </summary>
    /// <param name="now">Thời điểm hiện tại.</param>
    /// <param name="previous">Mốc cũ.</param>
    /// <returns>Mốc mới.</returns>
    public static DateTime NextStamp(DateTime now, DateTime? previous)
    {
        var stamp = TruncateMs(now);
        if (previous is { } old && stamp <= TruncateMs(old))
            stamp = TruncateMs(old).AddMilliseconds(1);
        return stamp;
    }

    /// <summary>So hai mốc <c>UpdatedDate</c> tới mili-giây (null = chưa sửa lần nào).</summary>
    /// <param name="stored">Mốc đã lưu.</param>
    /// <param name="expected">Mốc client gửi.</param>
    /// <returns>Khớp.</returns>
    public static bool SameStamp(DateTime? stored, DateTime? expected)
        => (stored, expected) switch
        {
            (null, null) => true,
            ({ } a, { } b) => TruncateMs(a) == TruncateMs(b),
            _ => false,
        };

    /// <summary>Cắt một thời điểm về mili-giây.</summary>
    /// <param name="value">Thời điểm.</param>
    /// <returns>Thời điểm đã cắt.</returns>
    public static DateTime TruncateMs(DateTime value) => new(value.Ticks - (value.Ticks % TimeSpan.TicksPerMillisecond), value.Kind);
}
