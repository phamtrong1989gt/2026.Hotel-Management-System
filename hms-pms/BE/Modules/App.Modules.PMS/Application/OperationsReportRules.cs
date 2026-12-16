using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, thông điệp và phép kiểm bộ lọc của Báo cáo vận hành (MOD-15, module #47 — A-128). Bộ mã lỗi chung C15 của MOD-15; thông điệp theo SRS (tệp chức năng F-15-05 … F-15-12).
/// Trần Xuất 50.000 / In 2.000 / 60 giây (OQ-M15-021, DEV CHỐT 2). KHÔNG chứa dữ liệu khách.
/// </summary>
public static class OperationsReportRules
{
    /// <summary>Tên đối tượng nhật ký (= controller).</summary>
    public const string LogObject = "OperationsReport";

    /// <summary>Cỡ trang mặc định (DC-14).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Cỡ trang cho phép (R-15-05-39).</summary>
    public static readonly IReadOnlyList<int> PageSizes = [20, 50, 100];

    /// <summary>Khoảng ngày tối đa (R-15-09-6, R-15-12-6).</summary>
    public const int MaxDays = 366;

    /// <summary>Trần Xuất (OQ-M15-021).</summary>
    public const int ExportLimit = 50_000;

    /// <summary>Trần In (OQ-M15-021).</summary>
    public const int PrintLimit = 2_000;

    /// <summary>Thời gian tối đa một lần chạy (OQ-M15-021).</summary>
    public static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(60);

    /// <summary>Số lượt đọc lặp tối đa của ngày D (OQ-M15-056).</summary>
    public const int MaxStableReads = 5;

    /// <summary>Lô mã đơn / phòng-đơn / khách tối đa cho một lần gọi khung nhìn (VW-21, VW-22, VW-09, VW-05 điểm d).</summary>
    public const int Batch = 100;

    /// <summary>
    /// Trần CỨNG số dòng giao dịch một lần chạy đọc về để cộng trong bộ nhớ (A-131 mục 2 — cùng khuôn #46 <c>RevenueReportRules.MaxScanTransactions</c>; VW-05 dạng tổng gom chưa công bố, decisions #5).
    /// Đếm ở CSDL TRƯỚC khi đọc; vượt ⇒ RANGE_TOO_HEAVY, không trả nửa vời. Điều phối chốt 200.000 (review #47 blocker 1).
    /// </summary>
    public const int MaxScanTransactions = 200_000;

    /// <summary>Trần CỨNG số dòng biến động kho của kỳ đọc về để cộng Nhập / Xuất / Điều chỉnh (A-131 mục 2; review #47 blocker 2 — điều phối chốt 200.000).</summary>
    public const int MaxScanMovements = 200_000;

    /// <summary>Trần CỨNG số đơn quét cho nhánh 1 của ô Tìm kiếm Khách đến và đi (so khớp bỏ dấu chỉ làm được trong bộ nhớ — R-15-06-9; review #47 blocker 3 — điều phối chốt 100.000). Vượt ⇒ KEYWORD_TOO_BROAD.</summary>
    public const int MaxScanKeywordReservations = 100_000;

    /// <summary>Số kho tối đa của ô Kho (R-15-09-9).</summary>
    public const int MaxWarehouses = 100;

    /// <summary>Số tên khách tối đa hiện ở một ô (R-15-05-19).</summary>
    public const int MaxGuestNames = 3;

    /// <summary>Số dịch vụ của bảng Top (R-15-07-19).</summary>
    public const int TopServices = 5;

    /// <summary>Số ngày của «Công suất và doanh thu 7 ngày» trên Dashboard (R-15-10-26).</summary>
    public const int DashboardTrendDays = 7;

    /// <summary>Số đêm từ D+1 của «Phòng đã đặt 14 đêm tới» trên Dashboard (R-15-10-27).</summary>
    public const int DashboardForwardNights = 14;

    /// <summary>Controller SSO mà quyền <c>Index</c> của nó cho xem số tiền trên Dashboard (R-15-10-29) — module Doanh thu; module này KHÔNG đăng ký khoá quyền mới.</summary>
    public const string RevenueController = "RevenueReport";

    /// <summary>Độ dài tối thiểu / tối đa của ô Tìm kiếm (R-15-05-11).</summary>
    public const int KeywordMin = 2;

    /// <summary>Độ dài tối đa của ô Tìm kiếm.</summary>
    public const int KeywordMax = 100;

    /// <summary>Trang của giao dịch đã huỷ (FolioRules).</summary>
    public const int CancelledPage = FolioRules.CancelledPage;

    /// <summary>Mã gán tiền phòng theo ngày.</summary>
    public const string RoomDay = "ROOM_DAY";

    /// <summary>Mã gán phụ phí đến sớm.</summary>
    public const string EarlyIn = "EAL_IN";

    /// <summary>Mã gán phụ phí về muộn.</summary>
    public const string LateOut = "EAL_OUT";

    /// <summary>Mã gán thuê giờ.</summary>
    public const string RoomHour = "ROOM_HOUR";

    /// <summary>Mã gán phí huỷ (không phải dịch vụ bán — R-15-07-19).</summary>
    public const string CancelFee = "CANCEL_FEE";

    /// <summary>Mã gán đền bù (R-15-12-9).</summary>
    public const string Compensation = "COMPENSATION";

    /// <summary>Ba mã gán của Doanh thu phòng (R-15-07-11) — viết cố định.</summary>
    public static readonly IReadOnlyList<string> RoomRevenueCodes = [RoomDay, EarlyIn, LateOut];

    /// <summary>Mã gán loại khỏi Top 5 (R-15-07-19).</summary>
    public static readonly IReadOnlyList<string> TopExcludedCodes = [RoomDay, EarlyIn, LateOut, RoomHour, CancelFee];

    /// <summary>Nature Revenue.</summary>
    public const byte NatureRevenue = 0;

    /// <summary>PostMode Adjustment (F-15-12 R-15-12-11).</summary>
    public const byte PostModeAdjustment = 1;

    /// <summary>ReferentType Edit (F-15-12 R-15-12-11).</summary>
    public const byte ReferentEdit = 2;

    // ── Mã lỗi chung (C15) ──

    /// <summary>Khách sạn chưa có ngày hệ thống.</summary>
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";

    /// <summary>Ngày trống.</summary>
    public const string CodeDateRequired = "DATE_REQUIRED";

    /// <summary>Từ ngày lớn hơn Đến ngày.</summary>
    public const string CodeDateOrder = "DATE_ORDER";

    /// <summary>Ngày lớn hơn D.</summary>
    public const string CodeDateAfterSystem = "DATE_AFTER_SYSTEM";

    /// <summary>Ngày xem không dùng được (F-15-10 — bảng lỗi DATE_INVALID).</summary>
    public const string CodeDateInvalid = "DATE_INVALID";

    /// <summary>Khoảng quá 366 ngày.</summary>
    public const string CodeRangeTooLong = "RANGE_TOO_LONG";

    /// <summary>Tham số ngoài miền.</summary>
    public const string CodeParamInvalid = "PARAM_INVALID";

    /// <summary>Mã bản ghi không thuộc khách sạn.</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Từ khoá ngắn hơn 2 ký tự.</summary>
    public const string CodeKeywordTooShort = "KEYWORD_TOO_SHORT";

    /// <summary>Nhánh VW-04 của từ khoá khớp quá 100 đơn (F-15-06).</summary>
    public const string CodeKeywordTooBroad = "KEYWORD_TOO_BROAD";

    /// <summary>Lỗi tính báo cáo.</summary>
    public const string CodeReportFailed = "REPORT_FAILED";

    /// <summary>Kỳ quá dài — dữ liệu vượt trần tính một lần (A-131 mục 2, cùng mã #46).</summary>
    public const string CodeRangeTooHeavy = "RANGE_TOO_HEAVY";

    /// <summary>Xuất vượt trần.</summary>
    public const string CodeExportLimit = "EXPORT_LIMIT";

    /// <summary>In vượt trần.</summary>
    public const string CodePrintLimit = "PRINT_LIMIT";

    /// <summary>Không ghi được nhật ký.</summary>
    public const string CodeLogFailed = "LOG_FAILED";

    // ── Thông điệp (theo SRS) ──

    /// <summary>A-131 mục 2 (cùng câu #46 <c>RevenueReportRules.MsgRangeTooHeavy</c>).</summary>
    public const string MsgRangeTooHeavy = "Kỳ quá dài, dữ liệu vượt giới hạn tính một lần — hãy thu hẹp khoảng ngày";

    /// <summary>R-15-05-8.</summary>
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";

    /// <summary>R-15-09-6.</summary>
    public const string MsgDateRequired = "Hãy chọn Từ ngày và Đến ngày";

    /// <summary>Ngày xem của Dashboard nằm dưới miền ngày tính được (R-15-10-6).</summary>
    public const string MsgDayInvalid = "Ngày không hợp lệ";

    /// <summary>R-15-09-6.</summary>
    public const string MsgDateOrder = "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày";

    /// <summary>R-15-09-6.</summary>
    public const string MsgStockAfterSystem = "Tồn kho chỉ tính tới ngày hệ thống.";

    /// <summary>R-15-09-6.</summary>
    public const string MsgRangeTooLong = "Khoảng ngày tối đa là 366 ngày";

    /// <summary>R-15-05-9.</summary>
    public const string MsgParamInvalid = "Tham số không hợp lệ";

    /// <summary>R-15-05-6.</summary>
    public const string MsgNotFound = "Không tìm thấy dữ liệu.";

    /// <summary>R-15-05-11.</summary>
    public const string MsgKeywordTooShort = "Từ khoá tối thiểu 2 ký tự";

    /// <summary>R-15-06-9.</summary>
    public const string MsgKeywordTooBroad = "Từ khoá quá rộng, hãy gõ thêm";

    /// <summary>R-15-05-42.</summary>
    public const string MsgReportFailed = "Lỗi tính báo cáo, vui lòng thử lại.";

    /// <summary>R-15-05-46.</summary>
    public const string MsgLogFailed = "Không ghi được nhật ký thao tác, vui lòng thử lại.";

    /// <summary>R-15-07-12.</summary>
    public const string MsgRoomDayNotConfigured = "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày";

    /// <summary>R-15-05-24.</summary>
    public const string MsgDepositNote = "Thẻ chỉ liệt kê đơn chưa Check-in có tiền cọc; dư nợ của đơn chưa Check-in không có cọc chưa nằm ở thẻ nào.";

    /// <summary>R-15-09-18.</summary>
    public const string MsgThresholdNote = "Ngưỡng tồn tối thiểu và tối đa là của sản phẩm, không theo kho.";

    /// <summary>R-15-12-15.</summary>
    public const string MsgInternalControlNote = "Báo cáo chỉ gồm đền bù, điều chỉnh doanh thu và điều chỉnh kiểm kê; không gồm huỷ giao dịch, giảm giá toàn đơn và hoàn tiền.";

    /// <summary>R-15-07-7 (X = D).</summary>
    public const string MsgSystemDayNote = "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày.";

    /// <summary>R-15-07-7 (ngày mở lại).</summary>
    public const string MsgReopenedNote = "Số liệu tạm tính cho tới khi đóng lại ngày.";

    /// <summary>R-15-07-7 (không có dòng Close).</summary>
    public const string MsgNoCloseNote = "Ngày này không có dòng đóng ngày, số liệu tính theo cấu hình hiện có.";

    /// <summary>R-15-07-7 (Close không có số chốt).</summary>
    public const string MsgNoSnapshotNote = "Ngày này đã đóng trước khi có số chốt, số liệu tính theo cấu hình hiện có.";

    /// <summary>R-15-10-11.</summary>
    public const string MsgRoomRevenueMissing = "Chưa ghi tiền phòng của ngày";

    /// <summary>Nhãn hàng Tổng.</summary>
    public const string LabelTotal = "Tổng";

    /// <summary>Folio không gắn phòng-đơn (R-15-05-19).</summary>
    public const string LabelCommonFolio = "Sổ quỹ chung";

    /// <summary>Phòng-đơn chưa xếp phòng (R-15-06-18).</summary>
    public const string LabelUnassigned = "Chưa xếp";

    /// <summary>R-15-06-19.</summary>
    public const string LabelWaitPrevious = "Chờ khách cũ trả";

    /// <summary>Hàm làm gì: «Ngày không được lớn hơn ngày hệ thống [D]» (R-15-07-6). Tác dụng phụ: không.</summary>
    /// <param name="systemDate">D.</param>
    /// <returns>Thông điệp.</returns>
    public static string MsgDayAfterSystem(DateTime systemDate) => $"Ngày không được lớn hơn ngày hệ thống {Day(systemDate)}";

    /// <summary>Hàm làm gì: «Đến ngày không được lớn hơn ngày hệ thống [D]» (R-15-12-7). Tác dụng phụ: không.</summary>
    /// <param name="systemDate">D.</param>
    /// <returns>Thông điệp.</returns>
    public static string MsgToAfterSystem(DateTime systemDate) => $"Đến ngày không được lớn hơn ngày hệ thống {Day(systemDate)}";

    /// <summary>Hàm làm gì: chú thích Đến ngày sau D của City Ledger (R-15-05-31). Tác dụng phụ: không.</summary>
    /// <param name="systemDate">D.</param>
    /// <returns>Chú thích.</returns>
    public static string MsgAsOfAfterSystem(DateTime systemDate) => $"Đến ngày sau ngày hệ thống được tính là ngày hệ thống {Day(systemDate)}.";

    /// <summary>Hàm làm gì: dải lệch ba số phụ (R-15-07-15). Tác dụng phụ: không.</summary>
    /// <param name="amount">Số lệch.</param>
    /// <returns>Thông điệp.</returns>
    public static string MsgMismatch(decimal amount)
        => $"Doanh thu thuần, Phí dịch vụ và Thuế cộng lại lệch Tổng doanh thu {amount.ToString("#,0", FolioRules.VietnameseNumbers)} đồng, xem Doanh thu theo nhóm dịch vụ để tìm nhóm lệch";

    /// <summary>Hàm làm gì: «Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc» (R-15-05-44), số theo dấu chấm vi-VN («50.000» / «2.000» — review #47 minor 10). Tác dụng phụ: không.</summary>
    /// <param name="limit">Trần.</param>
    /// <returns>Thông điệp.</returns>
    public static string MsgLimit(int limit) => $"Kết quả vượt {limit.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.')} dòng, hãy thu hẹp bộ lọc";

    /// <summary>
    /// Hàm làm gì: chuỗi bộ lọc của một yêu cầu cho LOG MÁY CHỦ (review #47 minor 12): mọi thuộc tính public — ngày «yyyy-MM-dd», danh sách số nối dấu phẩy, số / cờ / enum nguyên dạng;
    /// chuỗi tự do KHÔNG ghi (Tìm kiếm chỉ ghi «Keyword=có nhập») ⇒ không dữ liệu cá nhân. Tham số: <paramref name="filter"/> — đối tượng Query / Command (null ⇒ ""). Tác dụng phụ: không.
    /// </summary>
    /// <param name="filter">Đối tượng bộ lọc.</param>
    /// <returns>Chuỗi «Tên=giá trị; …».</returns>
    internal static string LogFilter(object? filter)
    {
        if (filter is null)
            return string.Empty;
        var parts = new List<string>();
        foreach (var p in filter.GetType().GetProperties().Where(x => x.CanRead && x.GetIndexParameters().Length == 0).OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            var value = p.GetValue(filter);
            var text = value switch
            {
                null => null,
                string s => string.IsNullOrWhiteSpace(s) ? null : "có nhập",
                DateTime d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                IEnumerable<int> ids => string.Join(",", ids),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                bool b => b ? "true" : "false",
                _ => null,
            };
            if (text is not null)
                parts.Add($"{p.Name}={text}");
        }

        return string.Join("; ", parts);
    }

    /// <summary>Hàm làm gì: ngày dạng dd/MM/yyyy. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi.</returns>
    public static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: kiểm khoảng ngày theo thứ tự (R-15-09-6, R-15-12-7): trống ⇒ ngược ⇒ sau D ⇒ quá 366 ngày; lỗi đầu tiên ném. Tác dụng phụ: không.</summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="afterSystemMessage">Thông điệp «sau D» riêng của báo cáo.</param>
    /// <returns>Cặp ngày (phần ngày).</returns>
    public static (DateTime From, DateTime To) ValidateRange(DateTime? from, DateTime? to, DateTime systemDate, string afterSystemMessage)
    {
        if (from is null || to is null)
            throw new OperationsReportException(CodeDateRequired, MsgDateRequired, from is null ? "FromDate" : "ToDate");
        var f = from.Value.Date;
        var t = to.Value.Date;
        if (f > t)
            throw new OperationsReportException(CodeDateOrder, MsgDateOrder, "FromDate");
        if (t > systemDate.Date)
            throw new OperationsReportException(CodeDateAfterSystem, afterSystemMessage, "ToDate");
        if ((t - f).Days + 1 > MaxDays)
            throw new OperationsReportException(CodeRangeTooLong, MsgRangeTooLong, "ToDate");
        return (f, t);
    }

    /// <summary>Hàm làm gì: kiểm trang / cỡ trang (R-15-05-9): trang ≥ 1, cỡ ∈ {20, 50, 100}. Tác dụng phụ: không.</summary>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    public static void ValidatePage(int pageIndex, int pageSize)
    {
        if (pageIndex < 1 || !PageSizes.Contains(pageSize))
            throw new OperationsReportException(CodeParamInvalid, MsgParamInvalid, "PageSize");
    }

    /// <summary>Hàm làm gì: kiểm giá trị chọn trong [0, max] (BalanceKind, Tab, ViewMode). Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="max">Lớn nhất cho phép.</param>
    /// <param name="field">Tên ô.</param>
    public static void ValidateOption(int value, int max, string field)
    {
        if (value < 0 || value > max)
            throw new OperationsReportException(CodeParamInvalid, MsgParamInvalid, field);
    }

    /// <summary>
    /// Hàm làm gì: chuẩn hoá ô Tìm kiếm (R-15-05-11): cắt khoảng trắng; trống ⇒ null (không lọc); &lt; 2 ⇒ KEYWORD_TOO_SHORT; &gt; 100 ⇒ PARAM_INVALID; trả chuỗi đã bỏ dấu, chữ thường.
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="keyword">Chuỗi người dùng nhập.</param>
    /// <returns>Chuỗi so khớp hoặc null.</returns>
    public static string? NormalizeKeyword(string? keyword)
    {
        var trimmed = keyword?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        if (trimmed.Length < KeywordMin)
            throw new OperationsReportException(CodeKeywordTooShort, MsgKeywordTooShort, "Keyword");
        if (trimmed.Length > KeywordMax)
            throw new OperationsReportException(CodeParamInvalid, MsgParamInvalid, "Keyword");
        return OperationsReportMath.Fold(trimmed);
    }

    /// <summary>Hàm làm gì: nhãn trạng thái phòng-đơn theo thẻ (R-15-06-13). Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái.</param>
    /// <param name="departures">Thẻ Khách đi.</param>
    /// <returns>Nhãn.</returns>
    public static string StatusLabel(EReservationRoomStatus status, bool departures) => status switch
    {
        EReservationRoomStatus.Booked => "Chưa đến",
        EReservationRoomStatus.Checkin => departures ? "Chờ trả phòng" : "Đã nhận phòng",
        EReservationRoomStatus.Checkout => "Đã trả phòng",
        EReservationRoomStatus.NoShow => "Khách không đến",
        _ => "Đã huỷ",
    };

    /// <summary>Hàm làm gì: nhãn loại biến động kho (R-15-09-22); dòng Xuất đối ứng của huỷ phiếu nhập kho mang nhãn «Huỷ nhập» (R-12-03-28, A-197). Tác dụng phụ: không.</summary>
    /// <param name="type">Loại.</param>
    /// <param name="fromReceipt">Dòng thuộc một phiếu nhập kho (<c>StockReceiptId</c> có giá trị).</param>
    /// <returns>Nhãn.</returns>
    public static string MovementLabel(EStockMovementType type, bool fromReceipt = false) => type switch
    {
        EStockMovementType.Import => "Nhập",
        EStockMovementType.Export => fromReceipt ? "Huỷ nhập" : "Xuất",
        _ => "Điều chỉnh",
    };

    /// <summary>Hàm làm gì: tên báo cáo (tiêu đề tệp / bản in / nhật ký — R-15-05-45). Tác dụng phụ: không.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Tên.</returns>
    public static string ReportName(EOperationsReportKind kind) => kind switch
    {
        EOperationsReportKind.GuestLedger => "Sổ công nợ đang mở — Guest Ledger",
        EOperationsReportKind.CityLedger => "Sổ công nợ đang mở — City Ledger",
        EOperationsReportKind.Deposit => "Sổ công nợ đang mở — Tiền cọc nhận trước",
        EOperationsReportKind.ArrivalDeparture => "Danh sách khách đến và đi",
        EOperationsReportKind.DailyFlash => "Báo cáo nhanh cuối ngày",
        EOperationsReportKind.Stock => "Báo cáo tồn kho",
        _ => "Báo cáo kiểm soát nội bộ",
    };

    /// <summary>Hàm làm gì: mã truy vết SRS của báo cáo (A-09 — chỉ là cột truy vết, KHÔNG là tên quyền). Tác dụng phụ: không.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Mã M15-Fnn.</returns>
    public static string TraceCode(EOperationsReportKind kind) => kind switch
    {
        EOperationsReportKind.GuestLedger or EOperationsReportKind.CityLedger or EOperationsReportKind.Deposit => "M15-F05",
        EOperationsReportKind.ArrivalDeparture => "M15-F06",
        EOperationsReportKind.DailyFlash => "M15-F07",
        EOperationsReportKind.Stock => "M15-F09",
        _ => "M15-F12",
    };
}
