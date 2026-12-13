using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Mã, thông điệp và hằng số của Đóng ngày / Mở lại ngày / Nhật ký (MOD-11 đợt 2 — F-11-02 «Ngoại lệ & mã lỗi», F-11-03, F-11-04). Thông điệp theo SRS (trích ở tệp chức năng); tên mã có [AI đề xuất] theo tệp chức năng.
/// Danh sách 30 cặp kiểm BẮT BUỘC của NA-32 (R-11-02-19) ở <see cref="RequiredClosePairs"/>.
/// </summary>
public static class NightAuditRules
{
    /// <summary>Module của MOD-11 (chủ cổng; kiểm sẵn).</summary>
    public const string ModuleNightAudit = "MOD-11";

    /// <summary>Độ dài tối đa của ghi chú / lý do (R-11-02-29, R-11-03-9).</summary>
    public const int NoteMaxLength = 500;

    /// <summary>Độ dài tối thiểu của lý do cho mã kiểm mức Cảnh báo cần lý do (R-11-02-28).</summary>
    public const int CheckReasonMinLength = 10;

    /// <summary>Số dòng mặc định / tối đa của một trang Vướng và nhật ký (DC-14; R-11-02-8, R-11-04-18).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Số dòng tối đa của một trang.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Thời gian giữ bản lưu tạm kể từ lần đọc cuối (R-11-02-7).</summary>
    public static readonly TimeSpan PreviewSlidingExpiration = TimeSpan.FromMinutes(60);

    // ── Mã kiểm sẵn (R-11-02-11) ──

    /// <summary>NA-01 — ngày sau khi đóng so với ngày đồng hồ.</summary>
    public const string CheckClock = "NA-01";

    /// <summary>NA-09 — kiểm trả lỗi (không có dòng kết quả riêng).</summary>
    public const string CheckError = "NA-09";

    /// <summary>NA-10 — kiểm quá hạn (không có dòng kết quả riêng).</summary>
    public const string CheckTimeout = "NA-10";

    /// <summary>NA-32 — thiếu dòng kết quả của cặp bắt buộc.</summary>
    public const string CheckRegistration = "NA-32";

    /// <summary>NA-33 — sự kiện chưa giao quá 15 phút.</summary>
    public const string CheckEvents = "NA-33";

    /// <summary>NA-37 — ngày hệ thống trễ.</summary>
    public const string CheckLag = "NA-37";

    // ── Mã vướng ──

    /// <summary>NA-01 phần Chặn.</summary>
    public const string IssueAfterCloseBeyondClock = "NGAY_SAU_DONG_VUOT_DONG_HO";

    /// <summary>NA-01 phần Cảnh báo.</summary>
    public const string IssueCloseBeforeMidnight = "DONG_TRUOC_NUA_DEM";

    /// <summary>NA-37.</summary>
    public const string IssueSystemDateLag = "NGAY_HE_THONG_TRE";

    /// <summary>NA-09.</summary>
    public const string IssueCheckError = "KIEM_TRA_LOI";

    /// <summary>NA-10.</summary>
    public const string IssueCheckTimeout = "QUA_THOI_GIAN";

    /// <summary>NA-32.</summary>
    public const string IssueNotRegistered = "KIEM_TRA_KHONG_DANG_KY";

    /// <summary>GATE-06 kiểm sẵn: dòng mới nhất không phải Close (R-11-03-4).</summary>
    public const string IssueLatestNotClose = "DONG_CUOI_KHONG_PHAI_DONG_NGAY";

    /// <summary>GATE-06 kiểm sẵn: quá hạn CF-30 hoặc CF-30 bằng 0 (R-11-03-6…8).</summary>
    public const string IssueReopenExpired = "QUA_THOI_HAN_MO_LAI";

    // ── Mã kết quả lệnh ──

    /// <summary>Chưa có ngày hệ thống (C1, Q-73).</summary>
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";

    /// <summary>Đầu vào ngày mong đợi sai.</summary>
    public const string CodeErrInput = "ERR-INPUT";

    /// <summary>Ngày hệ thống đã đổi.</summary>
    public const string CodeErrDay = "ERR-DAY";

    /// <summary>Chờ khoá quá hạn.</summary>
    public const string CodeErrBusy = "ERR-BUSY";

    /// <summary>Thiếu <c>RequestId</c>.</summary>
    public const string CodeRequestIdInvalid = "REQUEST_ID_INVALID";

    /// <summary>Ghi chú quá dài.</summary>
    public const string CodeNoteTooLong = "NOTE_TOO_LONG";

    /// <summary>Danh sách lý do sai.</summary>
    public const string CodeCheckReasonInvalid = "CHECK_REASON_INVALID";

    /// <summary>Còn vướng Chặn (GATE-05) / còn vướng (GATE-06).</summary>
    public const string CodeGateBlocked = "GATE_BLOCKED";

    /// <summary>Lỗi ghi (EV-23 <c>GHI_LOI</c> ở Đóng ngày).</summary>
    public const string CodeWriteFailed = "WRITE_FAILED";

    /// <summary><c>ExpectedLogId</c> thiếu.</summary>
    public const string CodeExpectedLogInvalid = "EXPECTED_LOG_INVALID";

    /// <summary>Thiếu lý do mở lại ngày.</summary>
    public const string CodeReasonRequired = "REASON_REQUIRED";

    /// <summary>Lọc nhật ký: khoảng ngày ngược.</summary>
    public const string CodeRangeInvalid = "RANGE_INVALID";

    /// <summary>Lọc nhật ký: giá trị lọc sai.</summary>
    public const string CodeFilterInvalid = "FILTER_INVALID";

    /// <summary>Mã lý do lưu theo <c>RequestId</c>: thiếu lý do mã kiểm (Đóng ngày).</summary>
    public const string ReasonMissingCheckReasons = "MISSING_CHECK_REASON";

    /// <summary>Mã lý do lưu theo <c>RequestId</c>: dòng nhật ký mới nhất đã đổi (Mở lại ngày).</summary>
    public const string ReasonLatestLogChanged = "LATEST_LOG_CHANGED";

    /// <summary>Mã lý do lưu theo <c>RequestId</c>: ngày của dòng Close mới nhất lệch ngày hệ thống − 1 (R-11-04-22).</summary>
    public const string ReasonLogDateMismatch = "LOG_DATE_MISMATCH";

    /// <summary>Hàm làm gì: câu khi nhật ký và ngày hệ thống lệch (R-11-04-22) [AI-PROPOSED chữ]. Tham số: ngày dòng Close, ngày hệ thống. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="closeDate">Ngày của dòng Close mới nhất.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Câu thông báo.</returns>
    public static string LogDateMismatchMessage(DateTime closeDate, DateTime systemDate)
        => $"Nhật ký đóng ngày (ngày {Day(closeDate)}) không khớp ngày hệ thống {Day(systemDate)} nên không mở lại ngày được. Cần hỗ trợ kỹ thuật.";

    /// <summary>Mã nguyên nhân EV-23 (R-11-02-46).</summary>
    public const string FailureLockTimeout = "HET_HAN_CHO_KHOA";

    /// <summary>Mã nguyên nhân EV-23: lỗi ghi.</summary>
    public const string FailureWrite = "GHI_LOI";

    /// <summary>Mã nguyên nhân EV-23: lỗi khác.</summary>
    public const string FailureOther = "LOI_KHAC";

    // ── Thông điệp ──

    /// <summary>R-11-02-5, R-11-03-3.</summary>
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";

    /// <summary>R-11-02-30.</summary>
    public const string MsgErrInput = "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ";

    /// <summary>R-11-02-30.</summary>
    public const string MsgRequestIdInvalid = "Mã lệnh không hợp lệ";

    /// <summary>R-11-02-31, R-11-03-23.</summary>
    public const string MsgNoteTooLong = "Ghi chú tối đa 500 ký tự.";

    /// <summary>R-11-02-35, R-11-03-20.</summary>
    public const string MsgErrBusy = "Hệ thống đang bận, thử lại sau ít phút";

    /// <summary>R-11-02-46.</summary>
    public const string MsgCloseFailed = "Đóng ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý.";

    /// <summary>R-11-03-28.</summary>
    public const string MsgReopenFailed = "Mở lại ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý.";

    /// <summary>R-11-03-23.</summary>
    public const string MsgExpectedLogInvalid = "Mã dòng nhật ký không hợp lệ";

    /// <summary>R-11-03-9.</summary>
    public const string MsgReasonRequired = "Vui lòng nhập lý do mở lại ngày.";

    /// <summary>R-11-03-21.</summary>
    public const string MsgDataChanged = "Dữ liệu đã đổi so với lúc bạn mở màn hình. Tải lại màn hình rồi làm lại.";

    /// <summary>R-11-03-4.</summary>
    public const string MsgLatestNotClose = "Chỉ mở lại được ngày vừa đóng gần nhất. Dòng nhật ký mới nhất của khách sạn không phải Đóng ngày.";

    /// <summary>R-11-03-8 (H = 0).</summary>
    public const string MsgReopenNotAllowed = "Khách sạn này không cho mở lại ngày. Sai sót sau khi đóng ngày sửa bằng giao dịch điều chỉnh. Quản trị viên khách sạn nhập Thời hạn mở lại ngày lớn hơn 0 giờ ở cấu hình khách sạn để dùng Mở lại ngày.";

    /// <summary>R-11-04-20.</summary>
    public const string MsgRangeInvalid = "Từ ngày không được lớn hơn Đến ngày.";

    /// <summary>R-11-04-20.</summary>
    public const string MsgFilterInvalid = "Bộ lọc không hợp lệ.";

    /// <summary>R-11-04-21.</summary>
    public const string MsgLogEmpty = "Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào.";

    /// <summary>Không có dòng nhật ký (R-11-04 «Ngoại lệ»).</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";

    /// <summary>
    /// 30 cặp (mã kiểm, module) BẮT BUỘC của GATE-05 (dev 2026-12-13: hoá đơn điện tử không liên quan đóng ngày — không có NA-30 / MOD-09) — DANH MỤC của đặc tả (không phải danh sách «module đã có»: mức Chặn / Cảnh báo của NA-32 suy từ kiểm đã đăng ký, A-122 / A-123(2)) (R-11-02-19; R-11-02-9: K = 31 + NA-01, NA-32, NA-33, NA-37): MOD-06 ×5 (F-06-07), MOD-07 ×2 (F-07-04), MOD-08 ×13 (F-08-09, R-08-09-44), MOD-10 ×5 (F-10-07, R-10-07-14), MOD-12 ×4 (F-12-05), MOD-09 ×1 (F-09-06), MOD-05 ×1 (F-05-02). NA-21 có hai cặp; NA-36 (MOD-16) KHÔNG bắt buộc.
    /// </summary>
    public static readonly IReadOnlyList<(string CheckCode, string Module)> RequiredClosePairs =
    [
        ("NA-02", "MOD-06"), ("NA-03", "MOD-06"), ("NA-04", "MOD-06"), ("NA-25", "MOD-06"), ("NA-26", "MOD-06"),
        ("NA-05", "MOD-07"), ("NA-31", "MOD-07"),
        ("NA-06", "MOD-08"), ("NA-07", "MOD-08"), ("NA-15", "MOD-08"), ("NA-16", "MOD-08"), ("NA-17", "MOD-08"), ("NA-18", "MOD-08"), ("NA-19", "MOD-08"),
        ("NA-20", "MOD-08"), ("NA-21", "MOD-08"), ("NA-22", "MOD-08"), ("NA-23", "MOD-08"), ("NA-24", "MOD-08"), ("NA-34", "MOD-08"),
        ("NA-08", "MOD-10"), ("NA-11", "MOD-10"), ("NA-12", "MOD-10"), ("NA-13", "MOD-10"), ("NA-14", "MOD-10"),
        ("NA-21", "MOD-12"), ("NA-27", "MOD-12"), ("NA-28", "MOD-12"), ("NA-29", "MOD-12"),
        ("NA-35", "MOD-05"),
    ];

    /// <summary>Hàm làm gì: định dạng ngày <c>dd/MM/yyyy</c>. Tham số: <paramref name="date"/> — ngày. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi ngày.</returns>
    public static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: định dạng thời điểm <c>dd/MM/yyyy HH:mm</c>. Tham số: <paramref name="time"/> — thời điểm. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="time">Thời điểm.</param>
    /// <returns>Chuỗi thời điểm.</returns>
    public static string Time(DateTime time) => time.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: bỏ khoảng trắng đầu / cuối, chuỗi rỗng ⇒ <c>null</c>. Tham số: <paramref name="value"/> — chuỗi thô. Trả về: chuỗi đã cắt hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="value">Chuỗi thô.</param>
    /// <returns>Chuỗi đã cắt hoặc null.</returns>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Hàm làm gì: lý do mã kiểm hợp lệ (10–500 ký tự sau khi cắt — R-11-02-28). Tham số: <paramref name="reason"/> — lý do thô. Trả về: hợp lệ hay không. Tác dụng phụ: không.</summary>
    /// <param name="reason">Lý do thô.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsValidCheckReason(string? reason) => Clean(reason) is { Length: >= CheckReasonMinLength and <= NoteMaxLength };

    /// <summary>Hàm làm gì: mã mức dùng ở API / bản lưu tạm. Tham số: <paramref name="level"/> — mức. Trả về: <c>BLOCK</c> · <c>HIGH</c> · <c>REASON</c> · <c>WARN</c>. Tác dụng phụ: không.</summary>
    /// <param name="level">Mức.</param>
    /// <returns>Mã mức.</returns>
    public static string LevelCode(NightAuditIssueLevel level) => level switch
    {
        NightAuditIssueLevel.Block => "BLOCK",
        NightAuditIssueLevel.HighWarning => "HIGH",
        NightAuditIssueLevel.ReasonWarning => "REASON",
        _ => "WARN",
    };

    /// <summary>Hàm làm gì: R-11-02-15 — «Không thể đóng ngày [D]: còn [N] vướng mức Chặn.». Tham số: ngày D, số vướng Chặn. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày D.</param>
    /// <param name="blockCount">Số vướng Chặn.</param>
    /// <returns>Câu thông báo.</returns>
    public static string CloseBlockedMessage(DateTime date, int blockCount) => $"Không thể đóng ngày {Day(date)}: còn {blockCount} vướng mức Chặn.";

    /// <summary>Hàm làm gì: R-11-03-12 — «Không thể mở lại ngày [D]: còn [N] vướng.». Tham số: ngày D (Close mới nhất), số vướng. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày được mở lại.</param>
    /// <param name="count">Số vướng.</param>
    /// <returns>Câu thông báo.</returns>
    public static string ReopenBlockedMessage(DateTime date, int count) => $"Không thể mở lại ngày {Day(date)}: còn {count} vướng.";

    /// <summary>Hàm làm gì: R-11-02-37 / R-11-03-21 — ERR-DAY. Tham số: ngày mong đợi, ngày hiện tại. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="expected">Ngày client thấy.</param>
    /// <param name="actual">Ngày hiện tại.</param>
    /// <returns>Câu thông báo.</returns>
    public static string DayChangedMessage(DateTime expected, DateTime actual) => $"Ngày hệ thống đã đổi từ {Day(expected)} sang {Day(actual)}. Tải lại màn hình rồi làm lại.";

    /// <summary>Hàm làm gì: R-11-02-39 — thiếu lý do. Tham số: các mã kiểm thiếu. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="codes">Mã kiểm thiếu lý do.</param>
    /// <returns>Câu thông báo.</returns>
    public static string MissingReasonMessage(IEnumerable<string> codes) => $"Còn mã kiểm cần lý do từ 10 đến 500 ký tự: {string.Join(", ", codes)}. Tải lại màn hình rồi nhập lý do.";

    /// <summary>Hàm làm gì: R-11-02-31 — mã kiểm lặp. Tham số: mã. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã kiểm.</param>
    /// <returns>Câu thông báo.</returns>
    public static string DuplicateReasonMessage(string code) => $"Mã kiểm {code} xuất hiện hai lần trong danh sách lý do";

    /// <summary>Hàm làm gì: R-11-02-31 — lý do quá dài. Tham số: mã. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã kiểm.</param>
    /// <returns>Câu thông báo.</returns>
    public static string ReasonTooLongMessage(string code) => $"Lý do của mã kiểm {code} tối đa 500 ký tự.";

    /// <summary>Hàm làm gì: R-11-02 bước 7 — thành công. Tham số: ngày vừa đóng. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="closed">Ngày vừa đóng.</param>
    /// <returns>Câu thông báo.</returns>
    public static string ClosedMessage(DateTime closed) => $"Đã đóng ngày {Day(closed)}. Ngày hệ thống hiện tại là {Day(closed.AddDays(1))}.";

    /// <summary>Hàm làm gì: R-11-03 bước 6 — thành công. Tham số: ngày được mở lại. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="reopened">Ngày được mở lại.</param>
    /// <returns>Câu thông báo.</returns>
    public static string ReopenedMessage(DateTime reopened) => $"Đã mở lại ngày {Day(reopened)}. Ngày hệ thống hiện tại là {Day(reopened)}.";

    /// <summary>Hàm làm gì: R-11-03-8 — quá hạn (H &gt; 0). Tham số: ngày D, giờ đóng, số giờ H, hạn. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày được mở lại.</param>
    /// <param name="closedAt">Giờ đóng.</param>
    /// <param name="hours">Số giờ CF-30.</param>
    /// <param name="deadline">Hạn.</param>
    /// <returns>Câu thông báo.</returns>
    public static string ReopenExpiredMessage(DateTime date, DateTime closedAt, int hours, DateTime deadline)
        => $"Đã quá thời hạn mở lại ngày: ngày {Day(date)} đóng lúc {Time(closedAt)}, chỉ mở lại được trong {hours} giờ, hạn là {Time(deadline)}. Sai sót sau thời hạn này sửa bằng giao dịch điều chỉnh, không mở lại ngày.";

    /// <summary>
    /// Hàm làm gì: tên đọc được của mã module trong câu gửi người dùng (dev 2026-12-13: «MOD-10» không nói được là gì) — cùng bộ tên với giao diện (`night-audit.module.*`).
    /// Tham số: mã `MOD-nn` (hoặc tên sẵn). Trả về: tên; không phải mã đã biết thì giữ nguyên chuỗi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="module">Mã module.</param>
    /// <returns>Tên module.</returns>
    public static string ModuleName(string module) => module switch
    {
        "MOD-01" => "Danh mục chung",
        "MOD-02" => "Cấu hình khách sạn",
        "MOD-03" => "Khách và đối tác",
        "MOD-04" => "Bảng giá",
        "MOD-05" => "Sơ đồ phòng",
        "MOD-06" => "Đặt phòng",
        "MOD-07" => "Khai báo lưu trú",
        "MOD-08" => "Folio",
        "MOD-09" => "Hoá đơn điện tử",
        "MOD-10" => "Ca làm việc",
        "MOD-11" => "Đóng ngày",
        "MOD-12" => "Kho",
        "MOD-13" => "Khiếu nại",
        "MOD-14" => "Thông báo",
        "MOD-15" => "Báo cáo",
        "MOD-16" => "Kênh bán",
        _ => module,
    };

    /// <summary>Hàm làm gì: NA-09 / NA-10 (R-11-02-10). Tham số: module. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="module">Module.</param>
    /// <returns>Câu thông báo.</returns>
    public static string CheckFailedMessage(string module) => $"Không kiểm tra được điều kiện của {ModuleName(module)}";

    /// <summary>Hàm làm gì: NA-32 (R-11-02-19) — câu nêu cặp thiếu [AI-PROPOSED chữ]. Tham số: mã kiểm, module. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="checkCode">Mã kiểm.</param>
    /// <param name="module">Module.</param>
    /// <returns>Câu thông báo.</returns>
    public static string NotRegisteredMessage(string checkCode, string module) => $"Thiếu kết quả kiểm {checkCode} của {ModuleName(module)}: kiểm bắt buộc chưa được đăng ký nên chưa thể đóng ngày.";

    /// <summary>Hàm làm gì: NA-32 nhánh CẢNH BÁO (A-122) — module chủ chưa sinh nên chưa đăng ký kiểm. Tham số: mã kiểm, module. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="checkCode">Mã kiểm.</param>
    /// <param name="module">Module.</param>
    /// <returns>Câu thông báo.</returns>
    public static string NotYetBuiltMessage(string checkCode, string module) => $"Chưa kiểm {checkCode} của {ModuleName(module)}: module này chưa có trong phần mềm nên kiểm chưa được đăng ký (chỉ cảnh báo).";

    /// <summary>Mã kiểm sẵn của GATE-06 khi Sửa ngày hệ thống: module trong danh mục đăng ký kiểm chưa có kiểm (A-138 (2) — kiểu NA-32, CHỈ cảnh báo) [AI-PROPOSED].</summary>
    public const string CheckSetDateRegistration = "KIEM_SUA_NGAY_CHUA_DANG_KY";

    /// <summary>Các module đăng ký kiểm vào GATE-06 của Sửa ngày hệ thống (F-11-05 «Tiền điều kiện»: MOD-08, MOD-06, MOD-07, MOD-10, MOD-12, MOD-09).</summary>
    public static readonly IReadOnlyList<string> RequiredSetDateModules = ["MOD-06", "MOD-07", "MOD-08", "MOD-10", "MOD-12"];

    /// <summary>Hàm làm gì: câu cảnh báo module chưa đăng ký kiểm GATE-06 của Sửa ngày (A-138 (2)). Tham số: module, FromDate. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="module">Module.</param>
    /// <param name="fromDate">FromDate.</param>
    /// <returns>Câu thông báo.</returns>
    public static string SetDateNotRegisteredMessage(string module, DateTime fromDate)
        => $"Chưa kiểm dữ liệu của {ModuleName(module)} từ ngày {Day(fromDate)}: module này chưa đăng ký kiểm sửa ngày hệ thống (chưa có trong phần mềm) — chỉ cảnh báo, không chặn.";
}
