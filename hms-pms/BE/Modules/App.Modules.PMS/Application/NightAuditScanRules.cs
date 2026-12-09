using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật + câu của F-11-06 Rà soát dữ liệu (đợt 3, A-135): khoảng ngày (R-11-06-5, 6, 29 — trần cứng 31 ngày), bộ lọc (R-11-06-8), mốc ngày của ngữ cảnh Scan (R-11-06-14), tuổi tối đa của lượt (R-11-06-27),
/// trần tổng dòng chi tiết lưu tạm (A-131(2)). Mã lỗi theo mục «Ngoại lệ & mã lỗi» của F-11-06 [AI đề xuất].
/// </summary>
public static class NightAuditScanRules
{
    /// <summary>Trần cứng số ngày của khoảng (A-135 «tối đa 31 ngày»; CF-32 lớn hơn vẫn bị chặn ở 31 — decisions #34).</summary>
    public const int MaxDaysCap = 31;

    /// <summary>Số ngày mặc định trừ lùi từ ngày hệ thống (R-11-06-5).</summary>
    public const int DefaultBackDays = 7;

    /// <summary>Trần tổng dòng vướng chi tiết của MỘT lượt lưu tạm (A-131(2) — vượt ⇒ lỗi rõ, không trả nửa vời) [AI-PROPOSED].</summary>
    public const int MaxStoredIssues = 20_000;

    /// <summary>Phần cộng thêm của tuổi tối đa tuyệt đối (R-11-06-27: số ngày × CF-31 + 300 giây).</summary>
    public static readonly TimeSpan RunAgeSlack = TimeSpan.FromSeconds(300);

    /// <summary>Hạn trượt của bản tạm (R-11-06-24: 60 phút kể từ lần đọc cuối).</summary>
    public static readonly TimeSpan SlidingExpiration = TimeSpan.FromMinutes(60);

    /// <summary>Trạng thái lượt: xong.</summary>
    public const string StatusDone = "DONE";

    /// <summary>Trạng thái lượt: bị gián đoạn (quá tuổi tối đa — R-11-06-27).</summary>
    public const string StatusInterrupted = "INTERRUPTED";

    /// <summary>Trạng thái dòng kết quả: kiểm «Hiện tại» CHƯA chạy vì lượt bị gián đoạn (A-138 (3)) — chạy khi các ngày chưa xong được chạy lại đủ.</summary>
    public const string StatusNotScanned = "NOT_SCANNED";

    /// <summary>Ghi chú dòng NOT_SCANNED.</summary>
    public const string NoteNotScanned = "Chưa rà soát: lượt bị gián đoạn trước khi chạy kiểm Hiện tại — chạy lại các ngày chưa xong để chạy kiểm này.";

    /// <summary>Mã: ngày đã rà soát xong (không chạy lại riêng ngày).</summary>
    public const string CodeDayDone = "SCAN_DAY_DONE";

    /// <summary>Trạng thái dòng kết quả: kiểm chưa đăng ký / chưa hỗ trợ Scan (không giả đạt — A-135 mục 3).</summary>
    public const string StatusUnsupported = "UNSUPPORTED";

    /// <summary>Loại dòng: theo ngày.</summary>
    public const string KindDaily = "DAILY";

    /// <summary>Loại dòng: hiện tại.</summary>
    public const string KindCurrent = "CURRENT";

    /// <summary>Đối tượng nhật ký lõi (A-67).</summary>
    public const string LogObject = "NightAudit";

    /// <summary>Thư mục cấu hình cột xuất (<c>App.Api.PMS/Export/NightAudit/Scan/export.json</c>).</summary>
    public const string ExportModule = "NightAudit/Scan";

    /// <summary>Mã: thiếu / sai ngày.</summary>
    public const string CodeDateInvalid = "SCAN_DATE_INVALID";

    /// <summary>Mã: Từ ngày &gt; Đến ngày.</summary>
    public const string CodeFromAfterTo = "SCAN_FROM_AFTER_TO";

    /// <summary>Mã: Đến ngày &gt; ngày hệ thống.</summary>
    public const string CodeToAfterSystemDate = "SCAN_TO_AFTER_SYSTEM_DATE";

    /// <summary>Mã: khoảng quá dài.</summary>
    public const string CodeRangeTooLong = "SCAN_RANGE_TOO_LONG";

    /// <summary>Mã: module không có kiểm.</summary>
    public const string CodeModuleInvalid = "SCAN_MODULE_INVALID";

    /// <summary>Mã: mã kiểm không thuộc danh mục.</summary>
    public const string CodeCheckInvalid = "SCAN_CHECK_INVALID";

    /// <summary>Mã: bộ lọc chỉ còn kiểm cột «Không».</summary>
    public const string CodeNoCheck = "SCAN_NO_CHECK";

    /// <summary>Mã: đã có lượt đang chạy.</summary>
    public const string CodeAlreadyRunning = "SCAN_ALREADY_RUNNING";

    /// <summary>Mã: thiếu mã lượt.</summary>
    public const string CodeRunIdRequired = "SCAN_RUN_ID_REQUIRED";

    /// <summary>Mã: lượt hết hạn / của người khác.</summary>
    public const string CodeRunExpired = "SCAN_RUN_EXPIRED";

    /// <summary>Mã: trang sai.</summary>
    public const string CodePageInvalid = "PAGE_INVALID";

    /// <summary>Mã: vượt trần dòng chi tiết.</summary>
    public const string CodeTooLarge = "SCAN_TOO_LARGE";

    /// <summary>Mã: không ghi được nhật ký lõi.</summary>
    public const string CodeLogFailed = "LOG_FAILED";

    /// <summary>Câu SCAN_DATE_INVALID.</summary>
    public const string MsgDateInvalid = "Thiếu khoảng ngày hoặc ngày không hợp lệ.";

    /// <summary>Câu SCAN_FROM_AFTER_TO.</summary>
    public const string MsgFromAfterTo = "Từ ngày không được lớn hơn Đến ngày.";

    /// <summary>Câu SCAN_MODULE_INVALID.</summary>
    public const string MsgModuleInvalid = "Module không có kiểm để rà soát.";

    /// <summary>Câu SCAN_CHECK_INVALID.</summary>
    public const string MsgCheckInvalid = "Mã kiểm không hợp lệ.";

    /// <summary>Câu SCAN_NO_CHECK.</summary>
    public const string MsgNoCheck = "Không có kiểm nào để chạy.";

    /// <summary>Câu SCAN_ALREADY_RUNNING.</summary>
    public const string MsgAlreadyRunning = "Đang có lượt rà soát chạy.";

    /// <summary>Câu SCAN_RUN_ID_REQUIRED.</summary>
    public const string MsgRunIdRequired = "Thiếu mã lượt rà soát.";

    /// <summary>Câu SCAN_RUN_EXPIRED.</summary>
    public const string MsgRunExpired = "Kết quả rà soát đã hết hạn hoặc không tồn tại, hãy chạy lại.";

    /// <summary>Câu SCAN_INTERRUPTED (R-11-06-27).</summary>
    public const string MsgInterrupted = "Lượt rà soát bị gián đoạn, hãy chạy lại.";

    /// <summary>Câu PAGE_INVALID.</summary>
    public const string MsgPageInvalid = "Số trang hoặc cỡ trang không hợp lệ.";

    /// <summary>Câu LOG_FAILED [AI-PROPOSED].</summary>
    public const string MsgLogFailed = "Không ghi được nhật ký thao tác, chưa thực hiện. Thử lại hoặc báo quản lý.";

    /// <summary>Ghi chú dòng UNSUPPORTED: chưa có kiểm đăng ký (module chưa có).</summary>
    public const string NoteNotRegistered = "Chưa rà soát: kiểm chưa được đăng ký (module chưa có trong phần mềm).";

    /// <summary>Ghi chú dòng UNSUPPORTED: kiểm có nhưng chưa hỗ trợ rà soát.</summary>
    public const string NoteNotSupported = "Kiểm này chưa hỗ trợ rà soát theo ngày đã qua — không tính là đạt.";

    /// <summary>Hàm làm gì: số ngày tối đa = min(CF-32 (trống = 31), 31), không nhỏ hơn 1. Tham số: CF-32. Trả về: số ngày. Tác dụng phụ: không.</summary>
    /// <param name="dataScanMaxDays">CF-32 <c>Hotel.DataScanMaxDays</c>.</param>
    /// <returns>Số ngày tối đa.</returns>
    public static int MaxDays(int? dataScanMaxDays) => Math.Clamp(dataScanMaxDays ?? MaxDaysCap, 1, MaxDaysCap);

    /// <summary>Hàm làm gì: khoảng mặc định (R-11-06-5): Đến = D; Từ = D − 7, hoặc D − (max − 1) khi max &lt; 8. Tham số: D, số ngày tối đa. Trả về: (Từ, Đến). Tác dụng phụ: không.</summary>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <param name="maxDays">Số ngày tối đa.</param>
    /// <returns>Khoảng mặc định.</returns>
    public static (DateTime From, DateTime To) DefaultRange(DateTime systemDate, int maxDays)
    {
        var d = systemDate.Date;
        var back = maxDays < DefaultBackDays + 1 ? maxDays - 1 : DefaultBackDays;
        return (d.AddDays(-back), d);
    }

    /// <summary>
    /// Hàm làm gì: kiểm khoảng ngày theo thứ tự R-11-06-29 / R-11-06-6. Tham số: Từ / Đến (có thể trống), ngày hệ thống D, số ngày tối đa. Trả về: (mã, câu) vi phạm đầu tiên hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="maxDays">Số ngày tối đa.</param>
    /// <returns>Vi phạm hoặc null.</returns>
    public static (string Code, string Message)? CheckRange(DateTime? from, DateTime? to, DateTime systemDate, int maxDays)
    {
        if (from is null || to is null)
            return (CodeDateInvalid, MsgDateInvalid);
        var f = from.Value.Date;
        var t = to.Value.Date;
        if (f > t)
            return (CodeFromAfterTo, MsgFromAfterTo);
        if (t > systemDate.Date)
            return (CodeToAfterSystemDate, $"Đến ngày không được lớn hơn ngày hệ thống {NightAuditRules.Day(systemDate)}.");
        if ((t - f).TotalDays + 1 > maxDays)
            return (CodeRangeTooLong, $"Khoảng rà soát tối đa {maxDays} ngày, tính cả hai đầu.");
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm bộ lọc (R-11-06-8, 29): Module phải có kiểm rà soát được; Mã kiểm phải là <c>NA-nn</c> của danh mục; bộ lọc chỉ còn kiểm cột «Không» ⇒ SCAN_NO_CHECK.
    /// Tham số: module, mã kiểm (đã cắt; null = không lọc). Trả về: (mã, câu) vi phạm hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="module">Bộ lọc module.</param>
    /// <param name="checkCode">Bộ lọc mã kiểm.</param>
    /// <returns>Vi phạm hoặc null.</returns>
    public static (string Code, string Message)? CheckFilter(string? module, string? checkCode)
    {
        if (module is not null && !NightAuditScanCatalog.IsScanModule(module))
            return (CodeModuleInvalid, MsgModuleInvalid);
        if (checkCode is not null && !NightAuditScanCatalog.IsCatalogCode(checkCode))
            return (CodeCheckInvalid, MsgCheckInvalid);
        if (!NightAuditScanCatalog.Filter(module, checkCode).Any(x => x.Kind != NightAuditScanKind.None))
            return (CodeNoCheck, MsgNoCheck);
        return null;
    }

    /// <summary>Hàm làm gì: câu SCAN_DAY_DONE. Tham số: ngày. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="day">Ngày.</param>
    /// <returns>Câu.</returns>
    public static string DayDoneMessage(DateTime day) => $"Ngày {NightAuditRules.Day(day)} đã rà soát xong; muốn số mới thì chạy lượt rà soát mới.";

    /// <summary>Hàm làm gì: tuổi tối đa tuyệt đối của lượt (R-11-06-27). Tham số: số ngày, hạn một ngày (CF-31). Trả về: thời lượng. Tác dụng phụ: không.</summary>
    /// <param name="dayCount">Số ngày.</param>
    /// <param name="perDay">CF-31.</param>
    /// <returns>Tuổi tối đa.</returns>
    public static TimeSpan MaxAge(int dayCount, TimeSpan perDay) => TimeSpan.FromTicks(perDay.Ticks * Math.Max(dayCount, 1)) + RunAgeSlack;

    /// <summary>
    /// Hàm làm gì: dòng Close CHƯA bị Mở lại của từng ngày (R-11-06-14): đi từ dòng Close / Reopen mới nhất về trước, mỗi Reopen «che» đúng một Close liền trước (cùng luật
    /// <c>NightAuditLogRepository.GetLatestOpenCloseAsync</c>); SetDate bỏ qua. Một ngày có nhiều Close (đóng, mở lại, đóng lại) ⇒ lấy dòng mới nhất chưa bị Mở lại.
    /// Tham số: các dòng Close / Reopen (bất kỳ thứ tự). Trả về: ngày → dòng Close. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">Các dòng nhật ký.</param>
    /// <returns>Ngày → dòng Close chưa bị Mở lại.</returns>
    public static Dictionary<DateTime, NightAuditLog> OpenClosesByDay(IEnumerable<NightAuditLog> rows)
    {
        var result = new Dictionary<DateTime, NightAuditLog>();
        var pending = 0;
        foreach (var row in rows.Where(x => x.Action is ENightAuditAction.Close or ENightAuditAction.Reopen).OrderByDescending(x => x.Id))
        {
            if (row.Action == ENightAuditAction.Reopen)
            {
                pending++;
                continue;
            }

            if (pending > 0)
            {
                pending--;
                continue;
            }

            result.TryAdd(row.Date.Date, row);
        }

        return result;
    }

    /// <summary>Hàm làm gì: câu tóm tắt của lượt. Tham số: số ngày xong / tổng, số vướng, trạng thái. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="done">Ngày xong.</param>
    /// <param name="total">Tổng ngày.</param>
    /// <param name="issues">Tổng vướng.</param>
    /// <param name="status">Trạng thái lượt.</param>
    /// <returns>Câu.</returns>
    public static string Summary(int done, int total, int issues, string status)
        => status == StatusInterrupted ? MsgInterrupted : $"Đã xong {done} trên {total} ngày, {issues} vướng.";

    /// <summary>Hàm làm gì: câu vượt trần dòng chi tiết (A-131(2)). Tham số: không. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <returns>Câu.</returns>
    public static string TooLargeMessage()
        => $"Kết quả rà soát quá lớn (hơn {MaxStoredIssues.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))} dòng chi tiết), hãy thu hẹp khoảng ngày hoặc lọc theo module / mã kiểm.";
}
