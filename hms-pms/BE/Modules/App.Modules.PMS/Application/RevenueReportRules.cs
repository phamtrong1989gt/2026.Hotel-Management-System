using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, thông điệp và phép kiểm tham số CHUNG của sáu báo cáo MOD-15 (module #46 — A-124; bộ mã C15). Một nơi duy nhất cho trần (OQ-M15-021), cỡ trang (DC-14), mã gán tính doanh thu phòng (R-15-02-18).
/// </summary>
public static class RevenueReportRules
{
    /// <summary>Tên đối tượng nhật ký (adm.Log) và thư mục cấu hình Xuất <c>Export/RevenueReport/</c>.</summary>
    public const string LogObject = "RevenueReport";

    /// <summary>Cỡ trang mặc định (R-15-01-27).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Ba cỡ trang cho phép (R-15-01-11, 27).</summary>
    public static readonly IReadOnlyList<int> PageSizes = [20, 50, 100];

    /// <summary>Khoảng tối đa mỗi lần xem (R-15-01-10).</summary>
    public const int MaxDays = 366;

    /// <summary>Trần Xuất (OQ-M15-021, A-124 mục 3).</summary>
    public const int ExportLimit = 50_000;

    /// <summary>Trần In (OQ-M15-021).</summary>
    public const int PrintLimit = 2_000;

    /// <summary>Thời gian tối đa một lần chạy (OQ-M15-021).</summary>
    public static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(60);

    /// <summary>Số lượt đọc lặp tối đa phần ngày D (OQ-M15-056 mặc định — R-15-02-22).</summary>
    public const int MaxStableReads = 5;

    /// <summary>
    /// Trần CỨNG số dòng giao dịch một lần chạy đọc về để cộng trong bộ nhớ (A-131 mục 2; G1 — VW-05 dạng tổng gom chưa công bố). AC-M15-182 (120.000 giao dịch / 366 ngày) phải chạy được ⇒ 200.000 [AI-PROPOSED].
    /// Vượt ⇒ RANGE_TOO_HEAVY, không trả nửa vời. Bỏ trần khi tổng gom chuyển xuống CSDL (backlog).
    /// </summary>
    public const int MaxScanTransactions = 200_000;

    /// <summary>Trần CỨNG số phòng-đơn một lần chạy đọc về (A-131 mục 2) [AI-PROPOSED: 300 phòng × 366 đêm ≈ 110.000 phòng-đêm, phòng-đơn ít hơn nhiều].</summary>
    public const int MaxScanStays = 100_000;

    /// <summary>Số nhóm lệch tối đa ở dải cảnh báo (R-15-04-21).</summary>
    public const int MaxMismatches = 20;

    /// <summary>Trần CỨNG số hoá đơn một lần đối chiếu đọc qua VW-12 (F-15-11) [AI-PROPOSED].</summary>
    public const int MaxScanInvoices = 100_000;

    /// <summary>Tên «Đối chiếu doanh thu và hoá đơn» (F-15-11) cho đầu tệp và nhật ký.</summary>
    public const string ReconciliationName = "Đối chiếu doanh thu và hoá đơn";

    /// <summary>Mã truy vết của F-15-11.</summary>
    public const string ReconciliationTrace = "M15-F11";

    /// <summary>Năm nhóm thuế suất của bảng đối chiếu (R-15-11-13) theo thứ tự hiện.</summary>
    public static readonly IReadOnlyList<string> ReconciliationGroups = ["0%", "5%", "8%", "10%", "Khác"];

    /// <summary>Mức thuế của bốn nhóm đầu; mức khác vào «Khác».</summary>
    public static readonly IReadOnlyList<decimal> ReconciliationRates = [0m, 5m, 8m, 10m];

    /// <summary>Nhãn bill không gắn phòng.</summary>
    public const string LabelCommonFolio = "Sổ quỹ chung";

    /// <summary>Câu riêng của F-15-11 khi Đến ngày vượt ngày hệ thống (R-15-11-6).</summary>
    public const string MsgReconciliationAfterSystem = "Đối chiếu chỉ tính tới ngày hệ thống.";

    /// <summary>Chú thích khi phía hoá đơn hiện «-» (dev chốt 2026-12-20, thay câu của R-15-11-18).</summary>
    public const string MsgNoInvoiceNote = "Chưa có hoá đơn đã phát hành trong kỳ";

    /// <summary>Số mã đơn tối đa mỗi lô đọc VW-04 / VW-22 (R-15-13-20, R-15-08-17).</summary>
    public const int ReservationBatch = 100;

    /// <summary>Trang của giao dịch đã huỷ / đảo dấu (chỉ để gắn nhãn — KHÔNG lọc, R-15-04-22).</summary>
    public const int CancelledPage = FolioRules.CancelledPage;

    /// <summary>Mã gán tiền phòng theo ngày.</summary>
    public const string RoomDay = "ROOM_DAY";

    /// <summary>Mã gán phụ phí đến sớm.</summary>
    public const string EarlyIn = "EAL_IN";

    /// <summary>Mã gán phụ phí về muộn.</summary>
    public const string LateOut = "EAL_OUT";

    /// <summary>Mã gán tiền phòng thuê giờ.</summary>
    public const string RoomHour = "ROOM_HOUR";

    /// <summary>Ba mã gán tính vào Doanh thu phòng — viết CỐ ĐỊNH (R-15-02-18).</summary>
    public static readonly IReadOnlyList<string> RoomRevenueCodes = [RoomDay, EarlyIn, LateOut];

    /// <summary><c>Nature</c> Revenue của giao dịch.</summary>
    public const byte NatureRevenue = 0;

    /// <summary><c>Nature</c> Payment của giao dịch.</summary>
    public const byte NaturePayment = 1;

    // ── Mã lỗi chung (C15) ──
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";
    public const string CodeDateRequired = "DATE_REQUIRED";
    public const string CodeDateOrder = "DATE_ORDER";
    public const string CodeDateAfterSystem = "DATE_AFTER_SYSTEM";
    public const string CodeRangeTooLong = "RANGE_TOO_LONG";
    public const string CodeParamInvalid = "PARAM_INVALID";
    public const string CodeNotFound = "NOT_FOUND";
    public const string CodeNoClosedDay = "NO_CLOSED_DAY";
    public const string CodeReportFailed = "REPORT_FAILED";
    public const string CodeExportLimit = "EXPORT_LIMIT";
    public const string CodePrintLimit = "PRINT_LIMIT";
    public const string CodeLogFailed = "LOG_FAILED";
    public const string CodeRangeTooHeavy = "RANGE_TOO_HEAVY";

    // ── Thông điệp (theo SRS) ──
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";
    public const string MsgDateRequired = "Hãy chọn Từ ngày và Đến ngày";
    public const string MsgDateOrder = "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày";
    public const string MsgOccupancyAfterSystem = "Công suất chỉ tính tới ngày hệ thống; dự báo công suất không nằm trong phạm vi.";
    public const string MsgRangeTooLong = "Khoảng ngày tối đa là 366 ngày";
    public const string MsgParamInvalid = "Tham số không hợp lệ";
    public const string MsgNotFound = "Không tìm thấy dữ liệu.";
    public const string MsgNoClosedDay = "Khách sạn chưa đóng ngày nào";
    public const string MsgReportFailed = "Lỗi tính báo cáo, vui lòng thử lại.";
    public const string MsgLogFailed = "Không ghi được nhật ký thao tác, vui lòng thử lại.";
    public const string MsgRangeTooHeavy = "Kỳ quá dài, dữ liệu vượt giới hạn tính một lần — hãy thu hẹp khoảng ngày";
    public const string MsgRoomDayNotConfigured = "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày";
    public const string MsgNoData = "Không có dữ liệu trong khoảng đã chọn";
    public const string MsgSystemDayNote = "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày.";
    public const string MsgReopenedNote = "Số liệu tạm tính cho tới khi đóng lại ngày.";
    public const string MsgAdjustmentNote = "Điều chỉnh sau đóng ngày được ghi vào ngày phát sinh điều chỉnh, xem ở báo cáo của ngày đó.";
    public const string MsgRoomTypeMovedNote = "Phòng-đơn đã đổi sang loại phòng khác được tính theo loại phòng hiện tại của phòng-đơn.";
    public const string LabelTotal = "Tổng";
    public const string LabelUngrouped = "Chưa xếp nhóm";
    public const string LabelUnknownPartner = "Không rõ đối tác";
    /// <summary>Cột Folio khi phòng-đơn của Folio chưa được gán phòng (R-15-11-21) [AI-PROPOSED].</summary>
    public const string LabelNoRoomFolio = "Chưa gán phòng";

    /// <summary>Hàm làm gì: câu «Đến ngày không được lớn hơn ngày hệ thống [D]» (R-15-02-10). Tham số: <paramref name="systemDate"/> — D. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Câu báo lỗi.</returns>
    public static string MsgDateAfterSystem(DateTime systemDate) => $"Đến ngày không được lớn hơn ngày hệ thống {Day(systemDate)}";

    /// <summary>Hàm làm gì: câu vượt trần «Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc» (R-15-01-37; dấu phân cách nghìn là dấu chấm). Tham số: <paramref name="limit"/>. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="limit">Trần dòng.</param>
    /// <returns>Câu báo lỗi.</returns>
    public static string MsgLimit(int limit) => $"Kết quả vượt {limit.ToString("#,0", FolioRules.VietnameseNumbers)} dòng, hãy thu hẹp bộ lọc";

    /// <summary>Hàm làm gì: chuỗi ngày dd/MM/yyyy. Tham số: <paramref name="date"/>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi ngày.</returns>
    public static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: chuỗi tháng MM/yyyy (R-15-02-12). Tham số: <paramref name="date"/>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày trong tháng.</param>
    /// <returns>Chuỗi tháng.</returns>
    public static string Month(DateTime date) => date.ToString("MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: kiểm khoảng ngày theo THỨ TỰ của R-15-01-10 / R-15-02-10 (lỗi đầu tiên): trống ⇒ DATE_REQUIRED; Từ &gt; Đến ⇒ DATE_ORDER; Đến &gt; D ⇒ DATE_AFTER_SYSTEM; quá 366 ngày ⇒ RANGE_TOO_LONG.
    /// Tham số: <paramref name="from"/> / <paramref name="to"/> — hai đầu (phần giờ bị bỏ); <paramref name="systemDate"/> — D; <paramref name="occupancy"/> — dùng câu riêng của F-15-01 cho bước 3.
    /// <paramref name="afterSystemMessage"/> — câu riêng cho bước 3 (F-15-11). Trả về: (Từ, Đến) đã chuẩn hoá. Tác dụng phụ: ném <see cref="RevenueReportException"/> khi sai.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <param name="occupancy">Báo cáo công suất (F-15-01).</param>
    /// <param name="afterSystemMessage">Câu báo khi Đến ngày vượt D.</param>
    /// <returns>Khoảng đã chuẩn hoá.</returns>
    public static (DateTime From, DateTime To) ValidateRange(DateTime? from, DateTime? to, DateTime systemDate, bool occupancy = false, string? afterSystemMessage = null)
    {
        if (from is null || to is null)
            throw new RevenueReportException(CodeDateRequired, MsgDateRequired, from is null ? "FromDate" : "ToDate");
        var f = from.Value.Date;
        var t = to.Value.Date;
        if (f > t)
            throw new RevenueReportException(CodeDateOrder, MsgDateOrder, "FromDate");
        if (t > systemDate.Date)
            throw new RevenueReportException(CodeDateAfterSystem, afterSystemMessage ?? (occupancy ? MsgOccupancyAfterSystem : MsgDateAfterSystem(systemDate)), "ToDate");
        if ((t - f).Days + 1 > MaxDays)
            throw new RevenueReportException(CodeRangeTooLong, MsgRangeTooLong, "ToDate");
        return (f, t);
    }

    /// <summary>Hàm làm gì: kiểm trang (R-15-01-11): <paramref name="pageSize"/> ∉ {20, 50, 100} hoặc <paramref name="pageIndex"/> &lt; 1 ⇒ PARAM_INVALID. Tác dụng phụ: ném <see cref="RevenueReportException"/>.</summary>
    /// <param name="pageIndex">Trang (từ 1).</param>
    /// <param name="pageSize">Cỡ trang.</param>
    public static void ValidatePage(int pageIndex, int pageSize)
    {
        if (pageIndex < 1 || !PageSizes.Contains(pageSize))
            throw new RevenueReportException(CodeParamInvalid, MsgParamInvalid, "PageSize");
    }

    /// <summary>Hàm làm gì: kiểm một giá trị chọn (ViewMode, DiscountFilter…) nằm trong [0, <paramref name="max"/>] (R-15-01-11, R-15-04-11). Tác dụng phụ: ném PARAM_INVALID.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="max">Giá trị lớn nhất cho phép.</param>
    /// <param name="field">Tên ô.</param>
    public static void ValidateOption(int value, int max, string field)
    {
        if (value < 0 || value > max)
            throw new RevenueReportException(CodeParamInvalid, MsgParamInvalid, field);
    }

    /// <summary>
    /// Hàm làm gì: nhãn Loại giao dịch theo bảng nhãn chung (R-15-04-31, R-15-08-23): trang 100 + ReferentType 1 «Giao dịch đảo dấu»; trang 100 còn lại «Đã huỷ»; trang khác: trống «Giao dịch thường», 2 «Điều chỉnh», 3 «Ghi lại».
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

    /// <summary>Hàm làm gì: nhãn loại thanh toán theo <c>PaymentKind</c> (R-15-08-14). Tham số: <paramref name="kind"/>. Trả về: nhãn. Tác dụng phụ: không.</summary>
    /// <param name="kind">PaymentKind đã chép vào giao dịch.</param>
    /// <returns>Nhãn.</returns>
    public static string PaymentKindLabel(byte? kind) => kind switch { 1 => "Đặt cọc", 2 => "Hoàn tiền", 3 => "Ghi công nợ đối tác", _ => "Thanh toán" };

    /// <summary>Hàm làm gì: tên báo cáo cho đầu tệp / bản in / nhật ký. Tham số: <paramref name="kind"/>. Trả về: tên. Tác dụng phụ: không.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Tên báo cáo.</returns>
    public static string ReportName(Domain.ERevenueReportKind kind) => kind switch
    {
        Domain.ERevenueReportKind.Occupancy => "Báo cáo công suất phòng",
        Domain.ERevenueReportKind.Adr => "Báo cáo ADR",
        Domain.ERevenueReportKind.Revpar => "Báo cáo RevPAR",
        Domain.ERevenueReportKind.ServiceRevenue => "Báo cáo doanh thu theo nhóm dịch vụ",
        Domain.ERevenueReportKind.NightAudit => "Báo cáo Night Audit",
        _ => "Báo cáo doanh thu và số đêm theo nhóm đối tác và đối tác",
    };

    /// <summary>Hàm làm gì: mã truy vết SRS của báo cáo (M15-Fnn — R-15-01-39). Tham số: <paramref name="kind"/>. Trả về: tiền tố mã. Tác dụng phụ: không.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Tiền tố mã truy vết.</returns>
    public static string TraceCode(Domain.ERevenueReportKind kind) => kind switch
    {
        Domain.ERevenueReportKind.Occupancy => "M15-F01",
        Domain.ERevenueReportKind.Adr => "M15-F02",
        Domain.ERevenueReportKind.Revpar => "M15-F03",
        Domain.ERevenueReportKind.ServiceRevenue => "M15-F04",
        Domain.ERevenueReportKind.NightAudit => "M15-F08",
        _ => "M15-F13",
    };
}
