using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// HÀM THUẦN và hằng của module NotificationLog (#45; F-14-04, F-14-05, F-14-06): kiểm bộ lọc ngày, chuẩn hoá địa chỉ, khoá chống trùng, điều kiện gửi lại / thử lại, giới hạn độ dài.
/// Không đọc CSDL — dịch vụ gọi. Mỗi hàm dẫn mã quy tắc R-14-0x-*.
/// </summary>
public static class NotificationLogRules
{
    /// <summary>Mục đích gửi của PMS ở lõi (DEV CHỐT 2, A-147; R-14-04-57).</summary>
    public const string Purpose = "pms.notification";

    /// <summary>Địa chỉ đã che (R-14-04-45).</summary>
    public const string MaskedAddress = "***";

    /// <summary>Hằng văn bản thay thông điệp lỗi khi che (R-14-04-24).</summary>
    public const string PersonalDataRemoved = "Đã xoá thông tin cá nhân";

    /// <summary>Tên người nhận mặc định khi thiếu (R-14-04-14).</summary>
    public const string DefaultGuestName = "Quý khách";

    /// <summary>Đối tượng nhật ký lõi.</summary>
    public const string LogObject = "NotificationLog";

    /// <summary>Hành động nhật ký K74 (tệp luồng §3).</summary>
    public const string ResendAction = "ResendNotification";

    /// <summary>Độ dài cột.</summary>
    public const int AddressMax = 200, ErrorMessageMax = 1000, ProviderCodeMax = 50, ProviderMessageIdMax = 100, SubjectMax = 200, InternalBodyMax = 2000, RenderContextMax = 2000, ReasonMax = 500, DedupKeyMax = 300;

    /// <summary>Trang mặc định / tối đa (DC-14).</summary>
    public const int DefaultPageSize = 50, MaxPageSize = 100;

    /// <summary>Khoảng ngày tối đa (tính cả hai đầu) và mặc định.</summary>
    public const int MaxRangeDays = 92, DefaultRangeDays = 7;

    /// <summary>Số dòng che tối đa mỗi lượt (R-14-04-47).</summary>
    public const int MaskBatchSize = 1000;

    /// <summary>Trần số EV-17 phát mỗi lượt quét (job / Chạy ngay — vòng sửa 2); phần còn lại để lượt sau.</summary>
    public const int EmitLimitPerRun = 50;

    /// <summary>Khoá đánh dấu HttpContext do job nền dựng tay (NotificationScheduler).</summary>
    public const string JobContextKey = "pms.notification.job";

    /// <summary>Hạn xoá dòng đệm đã gộp (ngày, R-14-05-4).</summary>
    public const int ConsumedBatchRetentionDays = 7;

    /// <summary>Mã lỗi.</summary>
    public const string CodeDateInvalid = "DATE_INVALID", CodeRangeInvalid = "RANGE_INVALID", CodeRangeTooLong = "RANGE_TOO_LONG", CodeSearchTooShort = "SEARCH_TOO_SHORT", CodePageSizeInvalid = "PAGE_SIZE_INVALID",
        CodeNotFound = "NOT_FOUND", CodeResendNotAllowed = "RESEND_NOT_ALLOWED", CodeStateChanged = "STATE_CHANGED", CodeExpired = "EXPIRED", CodeNoConsent = "NO_CONSENT", CodeTemplateInactive = "TEMPLATE_INACTIVE",
        CodeAnonymized = "ANONYMIZED", CodeNoProvider = "NO_PROVIDER", CodeBusy = "BUSY_OR_FOLLOWED", CodeAddressInvalid = "ADDRESS_INVALID", CodeRequired = "REQUIRED", CodeLength = "LENGTH",
        CodeReasonPersonal = "REASON_HAS_PERSONAL_DATA", CodeTypeInvalid = "TYPE_INVALID", CodeNoSystemDate = "NO_SYSTEM_DATE", CodeDataUnreadable = "DATA_UNREADABLE";

    /// <summary>Thông điệp (SRS; câu [AI đề xuất] theo bảng Ngoại lệ của F-14-04 / 05 / 06).</summary>
    public const string MsgDateInvalid = "Ngày không hợp lệ", MsgRangeInvalid = "Đến ngày phải không nhỏ hơn Từ ngày", MsgRangeTooLong = "Khoảng ngày tối đa 92 ngày", MsgSearchTooShort = "Nhập ít nhất 3 ký tự",
        MsgPageSizeInvalid = "Cỡ trang tối đa 100 dòng", MsgNotFound = "Dữ liệu không tồn tại", MsgResendNotAllowed = "Dòng này không đủ điều kiện gửi lại", MsgStateChanged = "Đối tượng đã đổi trạng thái",
        MsgExpired = "Đã quá hạn gửi", MsgNoConsent = "Khách không đồng ý nhận thông báo này", MsgTemplateInactive = "Mẫu không hoạt động", MsgAnonymized = "Khách đã được ẩn danh hoá",
        MsgNoProvider = "Chưa cấu hình tuyến gửi cho thông báo này", MsgBusy = "Thông báo đang được xử lý hoặc đã có dòng nối tiếp", MsgEmailInvalid = "Email không hợp lệ", MsgSmsInvalid = "Số điện thoại không hợp lệ",
        MsgReasonRequired = "Lý do không được để trống", MsgReasonLength = "Lý do tối đa 500 ký tự", MsgReasonPersonal = "Không nhập email hoặc số điện thoại vào lý do",
        MsgProviderFailed = "Nhà cung cấp báo lỗi, dòng mới đã ghi vào nhật ký", MsgResent = "Đã gửi lại thông báo", MsgTypeInvalid = "Loại cảnh báo không hợp lệ",
        MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống", MsgDayNotClosed = "Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày", MsgDataUnreadable = "Không đọc được dữ liệu để dựng nội dung",
        MsgLogIdRequired = "Chưa chọn dòng nhật ký",
        MsgJobNoRoleAtHotel = "Tài khoản chạy job chưa có vai trò ở khách sạn này — quét tự động, tự thử lại, che hết hạn KHÔNG chạy cho khách sạn này",
        MsgJobNotConfigured = "Chưa cấu hình tài khoản chạy job — quét tự động, tự thử lại, che hết hạn KHÔNG chạy";

    /// <summary>Bốn loại mốc của F-14-05 (R-14-05-19).</summary>
    public static IReadOnlyList<string> MilestoneTriggers { get; } =
        [NotificationTriggerCodes.CheckInReminder, NotificationTriggerCodes.CheckOutReminder, NotificationTriggerCodes.BirthdayGreeting, NotificationTriggerCodes.HoldUntilAlert];

    /// <summary>Ba loại mốc theo ngày hệ thống (R-14-05-5, 6).</summary>
    public static IReadOnlyList<string> DayBasedTriggers { get; } =
        [NotificationTriggerCodes.CheckInReminder, NotificationTriggerCodes.CheckOutReminder, NotificationTriggerCodes.BirthdayGreeting];

    /// <summary>Sáu loại cảnh báo vận hành (R-14-06-3).</summary>
    public static IReadOnlyList<string> AlertTriggers { get; } =
        [NotificationTriggerCodes.StockNegativeAlert, NotificationTriggerCodes.NightAuditFailedAlert, NotificationTriggerCodes.NightAuditWarningAlert, NotificationTriggerCodes.ShiftDifferenceAlert, NotificationTriggerCodes.ChannelNoRoomAlert, NotificationTriggerCodes.HoldUntilAlert];

    /// <summary>Biến bắt buộc của R-14-04-15(b).</summary>
    public static IReadOnlySet<string> RequiredVariables { get; } = new HashSet<string>(StringComparer.Ordinal)
        { NotificationVariables.BookingReference, NotificationVariables.CheckInDate, NotificationVariables.CheckOutDate, NotificationVariables.InvoiceNumber, NotificationVariables.LookupCode };

    /// <summary>Hàm làm gì: nhóm nhắc và tiếp thị (kiểm đồng ý — R-14-04-7). Tham số: mã loại. Trả về: có thuộc nhóm. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Mã loại thông báo.</param>
    /// <returns>Có thuộc nhóm nhắc.</returns>
    public static bool NeedsConsent(string trigger) => trigger is NotificationTriggerCodes.WelcomeCheckIn or NotificationTriggerCodes.CheckInReminder or NotificationTriggerCodes.CheckOutReminder or NotificationTriggerCodes.BirthdayGreeting;

    /// <summary>Hàm làm gì: nhóm giao dịch (R-14-04-23, 36). Tham số: mã loại. Trả về: có thuộc nhóm. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Mã loại thông báo.</param>
    /// <returns>Có thuộc nhóm giao dịch.</returns>
    public static bool IsTransactional(string trigger) => trigger is NotificationTriggerCodes.BookingConfirmed or NotificationTriggerCodes.ReservationCancelled or NotificationTriggerCodes.InvoiceIssued or NotificationTriggerCodes.ReservationChanged;

    /// <summary>Hàm làm gì: cắt chuỗi theo độ dài cột. Tham số: giá trị, độ dài. Trả về: chuỗi đã cắt hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="max">Độ dài tối đa.</param>
    /// <returns>Chuỗi đã cắt.</returns>
    public static string? Cut(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];

    /// <summary>
    /// Hàm làm gì: kiểm và đổi khoảng ngày của bộ lọc (R-14-04-52, R-14-06-19): yyyy-MM-dd, bắt buộc, không ngược, ≤ 92 ngày tính cả hai đầu; <paramref name="toExclusive"/> = ngày sau <c>ToDate</c> (tức tới 23:59:59).
    /// Tham số: chuỗi từ / đến. Trả về: <c>null</c> khi hợp lệ, ngược lại (mã, câu, ô). Tác dụng phụ: không.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="fromAt">Mốc đầu.</param>
    /// <param name="toExclusive">Mốc cuối (không gồm).</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static (string Code, string Message, string Field)? ValidateRange(string? from, string? to, out DateTime fromAt, out DateTime toExclusive)
    {
        fromAt = default;
        toExclusive = default;
        if (!TryDate(from, out var f))
            return (CodeDateInvalid, MsgDateInvalid, "FromDate");
        if (!TryDate(to, out var t))
            return (CodeDateInvalid, MsgDateInvalid, "ToDate");
        if (t < f)
            return (CodeRangeInvalid, MsgRangeInvalid, "ToDate");
        if ((t - f).TotalDays + 1 > MaxRangeDays)
            return (CodeRangeTooLong, MsgRangeTooLong, "ToDate");
        fromAt = f;
        toExclusive = t.AddDays(1);
        return null;
    }

    /// <summary>Hàm làm gì: đọc ngày ĐÚNG dạng yyyy-MM-dd (R-14-04-52 — dạng khác coi là sai). Tham số: chuỗi, ngày đọc được. Trả về: đọc được. Tác dụng phụ: không.</summary>
    /// <param name="value">Chuỗi ngày.</param>
    /// <param name="date">Ngày đọc được.</param>
    /// <returns>Đọc được hay không.</returns>
    private static bool TryDate(string? value, out DateTime date)
        => DateTime.TryParseExact(value?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>
    /// Hàm làm gì: chuẩn hoá Email theo R-14-04-16 (bỏ khoảng trắng hai đầu; không khoảng trắng trong; đúng một <c>@</c>; hai phần không rỗng; phần sau có dấu chấm không ở đầu / cuối; ≤ 200).
    /// Tham số: địa chỉ thô. Trả về: địa chỉ đã chuẩn hoá hoặc <c>null</c> khi sai. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Địa chỉ thô.</param>
    /// <returns>Email hoặc null.</returns>
    public static string? NormalizeEmail(string? value)
    {
        var email = value?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > AddressMax || email.Any(char.IsWhiteSpace))
            return null;
        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1)
            return null;
        var domain = email[(at + 1)..];
        var dot = domain.IndexOf('.');
        return dot > 0 && !domain.StartsWith('.') && !domain.EndsWith('.') ? email : null;
    }

    /// <summary>
    /// Hàm làm gì: chuẩn hoá số SMS theo R-14-04-17 (bỏ khoảng trắng / chấm / gạch / ngoặc; <c>+</c> bỏ dấu; <c>00</c> bỏ; <c>0</c> → <c>84</c>; còn lại chỉ chữ số, 9–15 chữ số).
    /// Tham số: số thô. Trả về: số quốc tế hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Số thô.</param>
    /// <returns>Số đã chuẩn hoá hoặc null.</returns>
    public static string? NormalizeSms(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var s = new string(value.Where(c => !char.IsWhiteSpace(c) && c is not ('.' or '-' or '(' or ')')).ToArray());
        if (s.StartsWith('+'))
            s = s[1..];
        else if (s.StartsWith("00", StringComparison.Ordinal))
            s = s[2..];
        else if (s.StartsWith('0'))
            s = "84" + s[1..];
        return s.Length is >= 9 and <= 15 && s.All(char.IsAsciiDigit) ? s : null;
    }

    /// <summary>Hàm làm gì: chuẩn hoá địa chỉ theo kênh. Tham số: kênh, địa chỉ thô. Trả về: địa chỉ hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="channel">Kênh.</param>
    /// <param name="value">Địa chỉ thô.</param>
    /// <returns>Địa chỉ hoặc null.</returns>
    public static string? NormalizeAddress(ENotificationChannel channel, string? value)
        => channel switch { ENotificationChannel.Email => NormalizeEmail(value), ENotificationChannel.Sms => NormalizeSms(value), _ => null };

    /// <summary>Hàm làm gì: lý do chứa dạng email hoặc ≥ 9 chữ số liên tiếp (R-14-04-42). Tham số: lý do. Trả về: có dữ liệu cá nhân. Tác dụng phụ: không.</summary>
    /// <param name="reason">Lý do.</param>
    /// <returns>Có dữ liệu cá nhân.</returns>
    public static bool ReasonHasPersonalData(string reason)
    {
        if (reason.Contains('@'))
            return true;
        var run = 0;
        foreach (var c in reason)
        {
            if (char.IsWhiteSpace(c) || c is '.' or '-' or '(' or ')' or '+')
                continue;   // «0912 345 678», «0912.345.678» vẫn là số điện thoại (R-14-04-42)
            run = char.IsAsciiDigit(c) ? run + 1 : 0;
            if (run >= 9)
                return true;
        }
        return false;
    }

    /// <summary>Hàm làm gì: chuỗi tìm toàn chữ số ⇒ chuẩn hoá như SMS (R-14-04-51). Tham số: chuỗi tìm. Trả về: chuỗi dùng để so. Tác dụng phụ: không.</summary>
    /// <param name="search">Chuỗi tìm.</param>
    /// <returns>Chuỗi đã chuẩn hoá.</returns>
    public static string NormalizeSearch(string search)
    {
        var s = search.Trim();
        return s.Length > 0 && s.All(c => char.IsAsciiDigit(c) || c == '+') ? NormalizeSms(s) ?? s : s;
    }

    /// <summary>Hàm làm gì: bỏ hậu tố <c>#A…</c>, <c>#BOUNCE</c>, <c>#F…</c> để lấy khoá gốc (R-14-04-11, 30). Tham số: khoá. Trả về: khoá gốc. Tác dụng phụ: không.</summary>
    /// <param name="dedupKey">Khoá đầy đủ.</param>
    /// <returns>Khoá gốc.</returns>
    public static string BaseKey(string dedupKey)
    {
        var i = dedupKey.IndexOf('#', StringComparison.Ordinal);
        return i < 0 ? dedupKey : dedupKey[..i];
    }

    /// <summary>Hàm làm gì: khoá của lần thử lại / gửi lại (R-14-04-11). Tham số: khoá nguồn, số lần. Trả về: khoá gốc + <c>#A&lt;n&gt;</c>. Tác dụng phụ: không.</summary>
    /// <param name="dedupKey">Khoá nguồn.</param>
    /// <param name="attemptNo">Số lần mới.</param>
    /// <returns>Khoá mới.</returns>
    public static string AttemptKey(string dedupKey, int attemptNo)
    {
        var suffix = "#A" + attemptNo.ToString(CultureInfo.InvariantCulture);
        var baseKey = BaseKey(dedupKey);
        return (baseKey.Length + suffix.Length <= DedupKeyMax ? baseKey : baseKey[..(DedupKeyMax - suffix.Length)]) + suffix;   // cắt khoá gốc, GIỮ hậu tố (cột 300)
    }

    /// <summary>Hàm làm gì: dựng khoá <c>&lt;Trigger&gt;:&lt;Phạm vi&gt;:&lt;Kênh&gt;:&lt;Người nhận&gt;</c> (R-14-04-9). Tham số: các phần. Trả về: khoá. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Mã loại.</param>
    /// <param name="scope">Phạm vi (R-14-04-10).</param>
    /// <param name="channel">Kênh (null ⇒ <c>-</c>).</param>
    /// <param name="recipientKey">Khoá người nhận.</param>
    /// <returns>Khoá chống trùng.</returns>
    public static string DedupKey(string trigger, string scope, ENotificationChannel? channel, string recipientKey)
        => $"{trigger}:{scope}:{(channel is null ? "-" : ((byte)channel.Value).ToString(CultureInfo.InvariantCulture))}:{recipientKey}";

    /// <summary>Hàm làm gì: tiền tố khoá của một (loại, phạm vi, kênh) để bỏ ứng viên đã có dòng (R-14-05-14). Tham số: như <see cref="DedupKey"/>. Trả về: tiền tố. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Mã loại.</param>
    /// <param name="scope">Phạm vi.</param>
    /// <param name="channel">Kênh.</param>
    /// <returns>Tiền tố.</returns>
    public static string DedupPrefix(string trigger, string scope, ENotificationChannel? channel) => DedupKey(trigger, scope, channel, string.Empty);

    /// <summary>Hàm làm gì: ngày dạng yyyy-MM-dd trong khoá. Tham số: ngày. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi ngày.</returns>
    public static string Day(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: băm SHA-256 dạng hex thường. Tham số: chuỗi. Trả về: 64 ký tự. Tác dụng phụ: không.</summary>
    /// <param name="value">Chuỗi.</param>
    /// <returns>Băm hex.</returns>
    public static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    /// <summary>Hàm làm gì: khoá chống lặp gửi cho lõi theo TỪNG dòng (DEV CHỐT 2; R-14-04-26 — băm DedupKey đầy đủ). Tham số: khoá. Trả về: ≤ 100 ký tự. Tác dụng phụ: không.</summary>
    /// <param name="dedupKey">DedupKey đầy đủ của dòng sẽ ghi.</param>
    /// <returns>IdempotencyKey.</returns>
    public static string IdempotencyKey(string dedupKey) => "pms-ntf:" + Hash(dedupKey);

    /// <summary>Hàm làm gì: tên khoá ứng dụng theo (khách sạn, khoá nguồn) (R-14-04-13). Tham số: khách sạn, khoá nguồn. Trả về: ≤ 255 ký tự. Tác dụng phụ: không.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="sourceKey">Khoá nguồn.</param>
    /// <returns>Tên khoá.</returns>
    public static string LockResource(int hotelId, string sourceKey) => $"PMS:NTF:{hotelId.ToString(CultureInfo.InvariantCulture)}:{Hash(sourceKey)}";

    /// <summary>Hàm làm gì: thời gian chờ khoá gửi đầu (R-14-04-13: HttpTimeoutSeconds × MaxFallbackAttempts + 5, mặc định 35 s). Tham số: hai cấu hình của lõi. Trả về: thời gian chờ. Tác dụng phụ: không.</summary>
    /// <param name="httpTimeoutSeconds">Messaging:HttpTimeoutSeconds.</param>
    /// <param name="maxFallbackAttempts">Messaging:MaxFallbackAttempts.</param>
    /// <returns>Thời gian chờ.</returns>
    public static TimeSpan LockTimeout(int httpTimeoutSeconds, int maxFallbackAttempts)
        => TimeSpan.FromSeconds(Math.Clamp(httpTimeoutSeconds <= 0 ? 10 : httpTimeoutSeconds, 1, 300) * Math.Clamp(maxFallbackAttempts <= 0 ? 3 : maxFallbackAttempts, 1, 10) + 5);

    /// <summary>
    /// Hàm làm gì: điều kiện nút Gửi lại (R-14-04-35). Tham số: dòng, có dòng nối tiếp, RetryCount, RetryWindowHours, giờ dòng gửi đầu của chuỗi, bây giờ. Trả về: được gửi lại. Tác dụng phụ: không.
    /// </summary>
    /// <param name="row">Dòng nguồn.</param>
    /// <param name="hasFollowUp">Đã có dòng nối tiếp.</param>
    /// <param name="retryCount">RetryCount.</param>
    /// <param name="retryWindowHours">RetryWindowHours.</param>
    /// <param name="chainStart">CreatedDate của dòng gửi đầu.</param>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <returns>Được gửi lại.</returns>
    public static bool CanResend(NotificationLog row, bool hasFollowUp, int retryCount, int retryWindowHours, DateTime chainStart, DateTime now)
    {
        if (hasFollowUp || row.IsAddressMasked || row.Channel is not ((byte)ENotificationChannel.Email or (byte)ENotificationChannel.Sms))
            return false;
        var status = (ENotificationLogStatus)row.Status;
        if (status == ENotificationLogStatus.Bounced)
            return true;
        if (status != ENotificationLogStatus.Failed)
            return false;
        if (row.IsManualResend || row.ReasonCode == NotificationReasonCodes.UnknownResult)
            return true;   // DEV CHỐT 2: KHONG_RO_KET_QUA không tự thử lại ⇒ gửi lại tay ngay
        return row.AttemptNo >= 1 + retryCount || chainStart.AddHours(retryWindowHours) <= now;
    }

    /// <summary>
    /// Hàm làm gì: điều kiện nút Gửi lại tới địa chỉ khác (R-14-04-36): như <see cref="CanResend"/>, cộng dòng Skipped nhóm giao dịch với lý do địa chỉ / nhà cung cấp / mẫu, và dòng Sent nhóm giao dịch.
    /// Tham số: như <see cref="CanResend"/>. Trả về: được gửi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="row">Dòng nguồn.</param>
    /// <param name="hasFollowUp">Đã có dòng nối tiếp.</param>
    /// <param name="retryCount">RetryCount.</param>
    /// <param name="retryWindowHours">RetryWindowHours.</param>
    /// <param name="chainStart">CreatedDate của dòng gửi đầu.</param>
    /// <param name="now">Bây giờ.</param>
    /// <returns>Được gửi.</returns>
    public static bool CanResendOther(NotificationLog row, bool hasFollowUp, int retryCount, int retryWindowHours, DateTime chainStart, DateTime now)
    {
        if (CanResend(row, hasFollowUp, retryCount, retryWindowHours, chainStart, now))
            return true;
        if (hasFollowUp || row.IsAddressMasked || row.Channel is not ((byte)ENotificationChannel.Email or (byte)ENotificationChannel.Sms) || row.TemplateId is null || !IsTransactional(row.TriggerCode))
            return false;
        var status = (ENotificationLogStatus)row.Status;
        return status == ENotificationLogStatus.Sent
            || (status == ENotificationLogStatus.Skipped && row.ReasonCode is NotificationReasonCodes.NoAddress or NotificationReasonCodes.NoProvider or NotificationReasonCodes.NoAdapter
                or NotificationReasonCodes.TemplateInactive or NotificationReasonCodes.RouteNotConfigured);
    }

    /// <summary>
    /// Hàm làm gì: điều kiện tự thử lại một dòng Failed (R-14-04-30, 31; DEV CHỐT 2 — KHONG_RO_KET_QUA không thử lại). Tham số: dòng, RetryCount, RetryIntervalMinutes, RetryWindowHours, giờ dòng gửi đầu, bây giờ.
    /// Trả về: còn tự thử lại. Tác dụng phụ: không. (Điều kiện «chưa có dòng nối tiếp» dịch vụ kiểm riêng.)
    /// </summary>
    /// <param name="row">Dòng Failed.</param>
    /// <param name="retryCount">RetryCount.</param>
    /// <param name="intervalMinutes">RetryIntervalMinutes.</param>
    /// <param name="windowHours">RetryWindowHours.</param>
    /// <param name="chainStart">CreatedDate của dòng gửi đầu.</param>
    /// <param name="now">Bây giờ.</param>
    /// <returns>Còn tự thử lại.</returns>
    public static bool IsRetryDue(NotificationLog row, int retryCount, int intervalMinutes, int windowHours, DateTime chainStart, DateTime now)
        => retryCount > 0
           && row.Status == (byte)ENotificationLogStatus.Failed
           && row.ReasonCode != NotificationReasonCodes.UnknownResult
           && row.Channel is (byte)ENotificationChannel.Email or (byte)ENotificationChannel.Sms
           && !row.IsManualResend && !row.IsAddressMasked
           && row.AttemptNo < 1 + retryCount
           && row.CreatedDate.AddMinutes(intervalMinutes) <= now
           && chainStart.AddHours(windowHours) > now;

    /// <summary>Hàm làm gì: lấy ngày mục tiêu <c>@yyyy-MM-dd</c> ở phạm vi của khoá nhắc. Tham số: khoá. Trả về: ngày hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="dedupKey">Khoá.</param>
    /// <returns>Ngày mục tiêu.</returns>
    public static DateTime? TargetDateOf(string dedupKey)
    {
        var parts = BaseKey(dedupKey).Split(':');
        if (parts.Length < 2)
            return null;
        var at = parts[1].LastIndexOf('@');
        return at >= 0 && DateTime.TryParseExact(parts[1][(at + 1)..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    }
}
