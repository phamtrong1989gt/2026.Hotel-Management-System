using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, thông điệp và phép kiểm tham số CHUNG của sáu báo cáo khách (module #48 — A-133; bộ mã C15). Một nơi duy nhất cho trần (OQ-M15-021), cỡ trang (DC-14), trần quét cứng (A-131 mục 2) và mã gán.
/// </summary>
public static class GuestReportRules
{
    /// <summary>Tên đối tượng nhật ký (adm.Log) = tên controller, và thư mục cấu hình Xuất <c>Export/GuestReport/</c>.</summary>
    public const string LogObject = "GuestReport";

    /// <summary>Cỡ trang mặc định (DC-14).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Ba cỡ trang cho phép (R-15-14-29).</summary>
    public static readonly IReadOnlyList<int> PageSizes = [20, 50, 100];

    /// <summary>Khoảng tối đa mỗi lần xem (R-15-14-6).</summary>
    public const int MaxDays = 366;

    /// <summary>Trần Xuất (OQ-M15-021).</summary>
    public const int ExportLimit = 50_000;

    /// <summary>Trần In (OQ-M15-021).</summary>
    public const int PrintLimit = 2_000;

    /// <summary>Thời gian tối đa một lần chạy (OQ-M15-021).</summary>
    public static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(60);

    /// <summary>Số lượt đọc lặp tối đa phần ngày D (OQ-M15-056 — DEV CHỐT 2).</summary>
    public const int MaxStableReads = 5;

    /// <summary>Trần CỨNG số phòng-đơn đọc về một lần (A-131 mục 2) [AI-PROPOSED: 300 phòng × 366 ngày ≈ 110.000 phòng-đêm, phòng-đơn ít hơn nhiều].</summary>
    public const int MaxScanStays = 100_000;

    /// <summary>Trần CỨNG số dòng khách (VW-21) đọc về một lần [AI-PROPOSED: ≈ 2 khách mỗi phòng-đơn].</summary>
    public const int MaxScanGuests = 200_000;

    /// <summary>Trần CỨNG số giao dịch đọc về một lần (AC-M15-182 = 120.000 vẫn chạy) [AI-PROPOSED, cùng #46].</summary>
    public const int MaxScanTransactions = 200_000;

    /// <summary>Số mã tối đa mỗi lô đọc VW-04 / VW-09 / VW-22 (R-15-14-25, R-15-19-31 — danh sách rỗng hoặc quá 100 bị từ chối).</summary>
    public const int Batch = 100;

    /// <summary>Số mã đơn / dòng lệch tối đa ghi vào nhật ký máy chủ / dải cảnh báo (R-15-15-26, R-15-17-20).</summary>
    public const int MaxMismatches = 20;

    /// <summary>Độ dài tối đa ô tìm kiếm (R-15-17-9, R-15-18-12, R-15-19-9).</summary>
    public const int MaxKeyword = 50;

    /// <summary>Số người ghi tối đa mỗi lần lọc (R-15-17-10).</summary>
    public const int MaxCreatedUsers = 100;

    /// <summary>Trang của giao dịch đã huỷ / đảo dấu (R-15-17-13).</summary>
    public const int CancelledPage = FolioRules.CancelledPage;

    /// <summary><c>Nature</c> Revenue của giao dịch.</summary>
    public const byte NatureRevenue = 0;

    /// <summary><c>Nature</c> Payment của giao dịch.</summary>
    public const byte NaturePayment = 1;

    /// <summary><c>PaymentKind</c> Thanh toán.</summary>
    public const byte KindPayment = 0;

    /// <summary><c>PaymentKind</c> Đặt cọc.</summary>
    public const byte KindDeposit = 1;

    /// <summary><c>PaymentKind</c> Hoàn tiền.</summary>
    public const byte KindRefund = 2;

    /// <summary><c>PaymentKind</c> Ghi công nợ đối tác.</summary>
    public const byte KindReceivable = 3;

    /// <summary>Mã gán phí huỷ (R-15-15-18).</summary>
    public const string CancelFee = "CANCEL_FEE";

    /// <summary>Bốn mã gán tiền phòng của báo cáo theo đơn — kể cả thuê giờ (R-15-19-20).</summary>
    public static readonly IReadOnlyList<string> RoomChargeCodes = ["ROOM_DAY", "ROOM_HOUR", "EAL_IN", "EAL_OUT"];

    // ── Mã lỗi (C15 + riêng) ──
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";
    public const string CodeDateRequired = "DATE_REQUIRED";
    public const string CodeDateOrder = "DATE_ORDER";
    public const string CodeDateAfterSystem = "DATE_AFTER_SYSTEM";
    public const string CodeRangeTooLong = "RANGE_TOO_LONG";
    public const string CodeParamInvalid = "PARAM_INVALID";
    public const string CodeNotFound = "NOT_FOUND";
    public const string CodeKindRequired = "KIND_REQUIRED";
    public const string CodeShiftInvalid = "SHIFT_INVALID";
    public const string CodeRoomNotFound = "ROOM_NOT_FOUND";
    public const string CodeReportFailed = "REPORT_FAILED";
    public const string CodeRangeTooHeavy = "RANGE_TOO_HEAVY";
    public const string CodeExportLimit = "EXPORT_LIMIT";
    public const string CodePrintLimit = "PRINT_LIMIT";
    public const string CodeLogFailed = "LOG_FAILED";

    // ── Thông điệp (theo SRS) ──
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";
    public const string MsgDateRequired = "Hãy chọn Từ ngày và Đến ngày";
    public const string MsgDateOrder = "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày";
    public const string MsgRangeTooLong = "Khoảng ngày tối đa là 366 ngày";
    public const string MsgParamInvalid = "Tham số không hợp lệ";
    public const string MsgNotFound = "Không tìm thấy dữ liệu.";
    public const string MsgKindRequired = "Hãy chọn ít nhất một loại";
    public const string MsgShiftInvalid = "Mã ca phải là số nguyên dương";
    public const string MsgRoomNotFound = "Không có phòng này trong khách sạn";
    public const string MsgReportFailed = "Lỗi tính báo cáo, vui lòng thử lại.";
    public const string MsgLogFailed = "Không ghi được nhật ký thao tác, vui lòng thử lại.";
    public const string MsgRangeTooHeavy = "Kỳ quá dài, dữ liệu vượt giới hạn tính một lần — hãy thu hẹp khoảng ngày";
    public const string MsgNoData = "Không có dữ liệu trong khoảng đã chọn";
    public const string MsgCancelFeeNotConfigured = "Khách sạn chưa cấu hình dịch vụ phí huỷ";
    public const string MsgCrossCheckSkipped = "Bảng theo ca tính cả giao dịch đã huỷ; bảng theo hình thức không tính khi hộp Gồm giao dịch đã huỷ tắt";
    public const string MsgOrderMoneyNote = "Khoảng ngày chỉ dùng để chọn đơn; số tiền là cả đời đơn đến lúc xem nên không đối chiếu được với báo cáo doanh thu theo nhóm dịch vụ cùng khoảng ngày.";
    public const string LabelAnonymized = "Đã ẩn danh hoá";
    public const string LabelUnclassified = "Chưa phân hạng";
    public const string LabelUngrouped = "Chưa xếp nhóm";
    public const string LabelTotal = "Tổng";
    public const string LabelGeneralLedger = "Sổ quỹ chung";
    public const string LabelNoShift = "Không gắn ca";
    public const string LabelNoRealCash = "Sửa sổ không có tiền thật";
    public const string LabelSystemUser = "Hệ thống";

    /// <summary>Hàm làm gì: câu «Đến ngày không được lớn hơn ngày hệ thống [D]» (R-15-14-7). Tham số: <paramref name="systemDate"/> — D. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Câu báo lỗi.</returns>
    public static string MsgDateAfterSystem(DateTime systemDate) => $"Đến ngày không được lớn hơn ngày hệ thống {Day(systemDate)}";

    /// <summary>Hàm làm gì: chú thích Tạm tính «Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính.» (R-15-14-9). Tham số: D. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Câu chú thích.</returns>
    public static string MsgProvisional(DateTime systemDate) => $"Gồm ngày hệ thống chưa đóng: số liệu của ngày {Day(systemDate)} là Tạm tính.";

    /// <summary>
    /// Hàm làm gì: câu vượt trần «Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc» — số viết theo vi-VN (dấu CHẤM phân cách nghìn — bài học review #47). Tham số: <paramref name="limit"/>. Trả về: câu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="limit">Trần dòng.</param>
    /// <returns>Câu báo lỗi.</returns>
    public static string MsgLimit(int limit) => $"Kết quả vượt {limit.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.')} dòng, hãy thu hẹp bộ lọc";   // không phụ thuộc ICU (InvariantGlobalization)

    /// <summary>Hàm làm gì: chuỗi ngày dd/MM/yyyy. Tham số: <paramref name="date"/>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi ngày.</returns>
    public static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: kiểm khoảng ngày theo THỨ TỰ của R-15-14-7 (lỗi đầu tiên): trống ⇒ DATE_REQUIRED; Từ &gt; Đến ⇒ DATE_ORDER; Đến &gt; D ⇒ DATE_AFTER_SYSTEM; quá 366 ngày ⇒ RANGE_TOO_LONG.
    /// Tham số: hai đầu (phần giờ bị bỏ) và D. Trả về: (Từ, Đến) đã chuẩn hoá. Tác dụng phụ: ném <see cref="GuestReportException"/> khi sai.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Khoảng đã chuẩn hoá.</returns>
    public static (DateTime From, DateTime To) ValidateRange(DateTime? from, DateTime? to, DateTime systemDate)
    {
        if (from is null || to is null)
            throw new GuestReportException(CodeDateRequired, MsgDateRequired, from is null ? "FromDate" : "ToDate");
        var f = from.Value.Date;
        var t = to.Value.Date;
        if (f > t)
            throw new GuestReportException(CodeDateOrder, MsgDateOrder, "FromDate");
        if (t > systemDate.Date)
            throw new GuestReportException(CodeDateAfterSystem, MsgDateAfterSystem(systemDate), "ToDate");
        if ((t - f).Days + 1 > MaxDays)
            throw new GuestReportException(CodeRangeTooLong, MsgRangeTooLong, "ToDate");
        return (f, t);
    }

    /// <summary>Hàm làm gì: kiểm trang (DC-14): <paramref name="pageSize"/> ∉ {20, 50, 100} hoặc <paramref name="pageIndex"/> &lt; 1 ⇒ PARAM_INVALID. Tác dụng phụ: ném <see cref="GuestReportException"/>.</summary>
    /// <param name="pageIndex">Trang (từ 1).</param>
    /// <param name="pageSize">Cỡ trang.</param>
    public static void ValidatePage(int pageIndex, int pageSize)
    {
        if (pageIndex < 1 || !PageSizes.Contains(pageSize))
            throw new GuestReportException(CodeParamInvalid, MsgParamInvalid, "PageSize");
    }

    /// <summary>Hàm làm gì: kiểm một giá trị chọn (ViewMode, BasisMode, OrderStatus) nằm trong [0, <paramref name="max"/>]. Tác dụng phụ: ném PARAM_INVALID.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="max">Giá trị lớn nhất cho phép.</param>
    /// <param name="field">Tên ô.</param>
    public static void ValidateOption(int value, int max, string field)
    {
        if (value < 0 || value > max)
            throw new GuestReportException(CodeParamInvalid, MsgParamInvalid, field);
    }

    /// <summary>
    /// Hàm làm gì: chuẩn hoá ô tìm kiếm (R-15-17-7, 9): cắt khoảng trắng hai đầu; trống ⇒ null; dài quá 50 ký tự ⇒ PARAM_INVALID. Tham số: <paramref name="keyword"/>, <paramref name="field"/>. Trả về: chuỗi hoặc null.
    /// Tác dụng phụ: ném PARAM_INVALID.
    /// </summary>
    /// <param name="keyword">Chuỗi người dùng gõ.</param>
    /// <param name="field">Tên ô.</param>
    /// <returns>Chuỗi đã cắt hoặc null.</returns>
    public static string? NormalizeKeyword(string? keyword, string field)
    {
        var text = keyword?.Trim();
        if (string.IsNullOrEmpty(text))
            return null;
        if (text.Length > MaxKeyword)
            throw new GuestReportException(CodeParamInvalid, MsgParamInvalid, field);
        return text;
    }

    /// <summary>
    /// Hàm làm gì: nhãn Loại giao dịch theo bảng nhãn chung (R-15-17-16, OQ-M15-039 a): trang 100 + ReferentType 1 «Giao dịch đảo dấu»; trang 100 còn lại «Đã huỷ»; trang khác: trống «Giao dịch thường», 2 «Điều chỉnh», 3 «Ghi lại».
    /// Tham số: <paramref name="page"/>, <paramref name="referentType"/>. Trả về: nhãn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="page">Trang.</param>
    /// <param name="referentType">Loại tham chiếu.</param>
    /// <returns>Nhãn.</returns>
    public static string TransactionKind(int page, byte? referentType)
    {
        if (page == CancelledPage)
            return referentType switch { 1 => "Giao dịch đảo dấu", FolioRules.ReferentSplit => "Đã tách", _ => "Đã huỷ" };
        return referentType switch { 2 => "Điều chỉnh", 3 => "Phần chia", _ => "Giao dịch thường" };
    }

    /// <summary>Hàm làm gì: nhãn loại thanh toán theo <c>PaymentKind</c> (R-15-18-21). Tham số: <paramref name="kind"/>. Trả về: nhãn. Tác dụng phụ: không.</summary>
    /// <param name="kind">PaymentKind đã chép vào giao dịch.</param>
    /// <returns>Nhãn.</returns>
    public static string PaymentKindLabel(byte? kind) => kind switch { KindDeposit => "Đặt cọc", KindRefund => "Hoàn tiền", KindReceivable => "Ghi công nợ", _ => "Thanh toán" };

    /// <summary>Hàm làm gì: tên báo cáo cho đầu tệp / bản in / nhật ký. Tham số: <paramref name="kind"/>. Trả về: tên. Tác dụng phụ: không.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Tên báo cáo.</returns>
    public static string ReportName(EGuestReportKind kind) => kind switch
    {
        EGuestReportKind.GuestsByNationality => "Khách theo quốc tịch và hạng khách",
        EGuestReportKind.CancelNoShow => "Tỷ lệ huỷ và NoShow",
        EGuestReportKind.StayLength => "Số đêm lưu trú trung bình và số khách",
        EGuestReportKind.ServiceUsage => "Danh sách dịch vụ sử dụng",
        EGuestReportKind.GuestPayments => "Báo cáo thanh toán của khách",
        _ => "Báo cáo theo đơn",
    };

    /// <summary>Hàm làm gì: tiền tố mã truy vết SRS (M15-F14…F19 — cột truy vết, không phải tên quyền, A-09). Tham số: <paramref name="kind"/>. Trả về: tiền tố. Tác dụng phụ: không.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Tiền tố mã truy vết.</returns>
    public static string TraceCode(EGuestReportKind kind) => kind switch
    {
        EGuestReportKind.GuestsByNationality => "M15-F14",
        EGuestReportKind.CancelNoShow => "M15-F15",
        EGuestReportKind.StayLength => "M15-F16",
        EGuestReportKind.ServiceUsage => "M15-F17",
        EGuestReportKind.GuestPayments => "M15-F18",
        _ => "M15-F19",
    };
}
