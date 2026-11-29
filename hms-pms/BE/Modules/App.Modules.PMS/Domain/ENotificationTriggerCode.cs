using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại thông báo (MOD-14, BR-M14-005; <c>enums.md</c> ◐ tên giá trị trong mã do AI đặt). CSDL lưu CHUỖI mã của SRS (<c>EV-01</c>, <c>CHECKIN_REMINDER</c>…, xem <see cref="NotificationTriggerCodes"/>), không lưu số;
/// giá trị mới chỉ thêm ở cuối (CR-02) kèm nới CHECK của bảng <c>NotificationTemplate</c> bằng script migration và khai ở <see cref="NotificationTriggerCatalog"/> (R-14-01-5).
/// </summary>
[CategoryEnum]
public enum ENotificationTriggerCode
{
    /// <summary>Đặt phòng thành công (<c>EV-01</c>).</summary>
    [Display(Name = "Đặt phòng thành công")]
    BookingConfirmed = 1,

    /// <summary>Nhắc trước ngày Check-in (<c>CHECKIN_REMINDER</c>).</summary>
    [Display(Name = "Nhắc trước ngày Check-in")]
    CheckInReminder = 2,

    /// <summary>Chào mừng khi Check-in (<c>EV-03</c>).</summary>
    [Display(Name = "Chào mừng khi Check-in")]
    WelcomeCheckIn = 3,

    /// <summary>Nhắc trước giờ Check-out (<c>CHECKOUT_REMINDER</c>).</summary>
    [Display(Name = "Nhắc trước giờ Check-out")]
    CheckOutReminder = 4,

    /// <summary>Hoá đơn điện tử đã phát hành (<c>EV-12</c>).</summary>
    [Display(Name = "Hoá đơn điện tử đã phát hành")]
    InvoiceIssued = 5,

    /// <summary>Phòng-đơn bị huỷ hoặc không đến (<c>EV-09</c>).</summary>
    [Display(Name = "Phòng-đơn bị huỷ hoặc không đến")]
    ReservationCancelled = 6,

    /// <summary>Chúc mừng sinh nhật, tuỳ chọn (<c>BIRTHDAY_GREETING</c>).</summary>
    [Display(Name = "Chúc mừng sinh nhật (tuỳ chọn)")]
    BirthdayGreeting = 7,

    /// <summary>Cảnh báo tồn kho âm (<c>EV-13</c>).</summary>
    [Display(Name = "Cảnh báo tồn kho âm")]
    StockNegativeAlert = 8,

    /// <summary>Cảnh báo đóng ngày lỗi (<c>EV-23</c>).</summary>
    [Display(Name = "Cảnh báo đóng ngày lỗi")]
    NightAuditFailedAlert = 9,

    /// <summary>Đơn đã thay đổi, mặc định tắt (<c>EV-20</c>).</summary>
    [Display(Name = "Đơn đã thay đổi (mặc định tắt)")]
    ReservationChanged = 10,

    /// <summary>Cảnh báo ca đóng có chênh lệch (<c>EV-14</c>).</summary>
    [Display(Name = "Cảnh báo ca đóng có chênh lệch")]
    ShiftDifferenceAlert = 11,

    /// <summary>Nhắc hạn giữ phòng (<c>HOLD_UNTIL</c>).</summary>
    [Display(Name = "Nhắc hạn giữ phòng")]
    HoldUntilAlert = 12,

    /// <summary>Cảnh báo đóng ngày có cảnh báo (<c>EV-10</c>).</summary>
    [Display(Name = "Cảnh báo đóng ngày có cảnh báo")]
    NightAuditWarningAlert = 13,

    /// <summary>Cảnh báo đơn kênh bán hết phòng (<c>EV-32</c>).</summary>
    [Display(Name = "Cảnh báo đơn kênh bán hết phòng")]
    ChannelNoRoomAlert = 14,
}
