namespace App.Modules.PMS.Domain;

/// <summary>
/// Đổi qua lại giữa <see cref="ENotificationTriggerCode"/> và CHUỖI mã lưu ở cột <c>TriggerCode</c> (<c>nvarchar(50)</c>) của MOD-14 — nơi DUY NHẤT giữ mười bốn chuỗi mã (BR-M14-005).
/// Bảng <c>NotificationRule</c> / <c>NotificationLog</c> giữ chuỗi (còn chứa loại mốc của module khác) nên module dùng chúng đổi qua lớp này.
/// </summary>
public static class NotificationTriggerCodes
{
    /// <summary>Mã Đặt phòng thành công.</summary>
    public const string BookingConfirmed = "EV-01";

    /// <summary>Mã Nhắc trước ngày Check-in.</summary>
    public const string CheckInReminder = "CHECKIN_REMINDER";

    /// <summary>Mã Chào mừng khi Check-in.</summary>
    public const string WelcomeCheckIn = "EV-03";

    /// <summary>Mã Nhắc trước giờ Check-out.</summary>
    public const string CheckOutReminder = "CHECKOUT_REMINDER";

    /// <summary>Mã Hoá đơn điện tử đã phát hành.</summary>
    public const string InvoiceIssued = "EV-12";

    /// <summary>Mã Phòng-đơn bị huỷ hoặc không đến.</summary>
    public const string ReservationCancelled = "EV-09";

    /// <summary>Mã Chúc mừng sinh nhật.</summary>
    public const string BirthdayGreeting = "BIRTHDAY_GREETING";

    /// <summary>Mã Cảnh báo tồn kho âm.</summary>
    public const string StockNegativeAlert = "EV-13";

    /// <summary>Mã Cảnh báo đóng ngày lỗi.</summary>
    public const string NightAuditFailedAlert = "EV-23";

    /// <summary>Mã Đơn đã thay đổi.</summary>
    public const string ReservationChanged = "EV-20";

    /// <summary>Mã Cảnh báo ca đóng có chênh lệch.</summary>
    public const string ShiftDifferenceAlert = "EV-14";

    /// <summary>Mã Nhắc hạn giữ phòng.</summary>
    public const string HoldUntilAlert = "HOLD_UNTIL";

    /// <summary>Mã Cảnh báo đóng ngày có cảnh báo.</summary>
    public const string NightAuditWarningAlert = "EV-10";

    /// <summary>Mã Cảnh báo đơn kênh bán hết phòng.</summary>
    public const string ChannelNoRoomAlert = "EV-32";

    private static readonly IReadOnlyDictionary<ENotificationTriggerCode, string> Codes = new Dictionary<ENotificationTriggerCode, string>
    {
        [ENotificationTriggerCode.BookingConfirmed] = BookingConfirmed,
        [ENotificationTriggerCode.CheckInReminder] = CheckInReminder,
        [ENotificationTriggerCode.WelcomeCheckIn] = WelcomeCheckIn,
        [ENotificationTriggerCode.CheckOutReminder] = CheckOutReminder,
        [ENotificationTriggerCode.InvoiceIssued] = InvoiceIssued,
        [ENotificationTriggerCode.ReservationCancelled] = ReservationCancelled,
        [ENotificationTriggerCode.BirthdayGreeting] = BirthdayGreeting,
        [ENotificationTriggerCode.StockNegativeAlert] = StockNegativeAlert,
        [ENotificationTriggerCode.NightAuditFailedAlert] = NightAuditFailedAlert,
        [ENotificationTriggerCode.ReservationChanged] = ReservationChanged,
        [ENotificationTriggerCode.ShiftDifferenceAlert] = ShiftDifferenceAlert,
        [ENotificationTriggerCode.HoldUntilAlert] = HoldUntilAlert,
        [ENotificationTriggerCode.NightAuditWarningAlert] = NightAuditWarningAlert,
        [ENotificationTriggerCode.ChannelNoRoomAlert] = ChannelNoRoomAlert,
    };

    private static readonly IReadOnlyDictionary<string, ENotificationTriggerCode> Values =
        Codes.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    /// <summary>Hàm làm gì: đổi giá trị enum sang chuỗi mã lưu CSDL. Tham số: <paramref name="trigger"/> — loại thông báo. Trả về: chuỗi mã. Tác dụng phụ: không; giá trị lạ ⇒ ném.</summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <returns>Chuỗi mã.</returns>
    public static string ToCode(ENotificationTriggerCode trigger)
        => Codes.TryGetValue(trigger, out var code) ? code : throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "Loại thông báo không có mã lưu.");

    /// <summary>Hàm làm gì: đổi chuỗi mã đã lưu sang enum. Tham số: <paramref name="code"/> — chuỗi mã. Trả về: giá trị enum; chuỗi lạ ⇒ ném (CHECK của <c>NotificationTemplate</c> chỉ cho mười bốn mã). Tác dụng phụ: không.</summary>
    /// <param name="code">Chuỗi mã.</param>
    /// <returns>Loại thông báo.</returns>
    public static ENotificationTriggerCode FromCode(string code)
        => Values.TryGetValue(code, out var trigger) ? trigger : throw new ArgumentOutOfRangeException(nameof(code), code, "Mã loại thông báo không hợp lệ.");
}
