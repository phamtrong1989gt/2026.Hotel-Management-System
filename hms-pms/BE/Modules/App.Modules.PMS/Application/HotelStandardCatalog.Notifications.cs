using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

public static partial class HotelStandardCatalog
{
    /// <summary>17 mẫu thông báo mặc định (F-14-01 R-14-01-22…27): NGUYÊN VĂN bảng dữ liệu khởi tạo của SRS MOD-14 (<c>05_du-lieu.md</c>), cùng nội dung script <c>2026-11-29_seed-mau-thong-bao-theo-khach-san.sql</c>; nạp trước quy tắc. Thứ tự = thứ tự nạp.</summary>
    public static readonly IReadOnlyList<TemplateItem> NotificationTemplates =
    [
        new("TPL_BOOKING_CONFIRMED_EMAIL", "Xác nhận đặt phòng", "EV-01", ENotificationChannel.Email, "Xác nhận đặt phòng {{BookingReference}} tại {{HotelName}}",
            "Kính gửi {{GuestName}}, {{HotelName}} đã nhận đặt phòng {{BookingReference}} của quý khách, nhận phòng ngày {{CheckInDate}}, trả phòng ngày {{CheckOutDate}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}. Trân trọng. {{BookingTerms}}"),
        new("TPL_CHECKIN_REMINDER_EMAIL", "Nhắc nhận phòng", "CHECKIN_REMINDER", ENotificationChannel.Email, "Nhắc lịch nhận phòng tại {{HotelName}}",
            "Kính gửi {{GuestName}}, quý khách có lịch nhận phòng ngày {{CheckInDate}} từ {{CheckInTime}} tại {{HotelName}}, mã đặt phòng {{BookingReference}}. Địa chỉ: {{HotelAddress}}. Liên hệ: {{HotelPhone}}. {{OptOutText}}"),
        new("TPL_WELCOME_CHECKIN_EMAIL", "Chào mừng Check-in", "EV-03", ENotificationChannel.Email, "Chào mừng quý khách đến {{HotelName}}",
            "Kính gửi {{GuestName}}, {{HotelName}} chào mừng quý khách đến phòng {{RoomCode}}. Giờ trả phòng {{CheckOutTime}} ngày {{CheckOutDate}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}. {{OptOutText}}"),
        new("TPL_WELCOME_CHECKIN_SMS", "Chào mừng Check-in", "EV-03", ENotificationChannel.Sms, null,
            "{{HotelName}} chào mừng {{GuestName}} đến phòng {{RoomCode}}. Giờ trả phòng {{CheckOutTime}} ngày {{CheckOutDate}}. Cần hỗ trợ gọi {{HotelPhone}}. {{OptOutText}}"),
        new("TPL_CHECKOUT_REMINDER_SMS", "Nhắc trả phòng", "CHECKOUT_REMINDER", ENotificationChannel.Sms, null,
            "{{HotelName}} nhắc {{GuestName}}: giờ trả phòng {{CheckOutTime}} ngày {{CheckOutDate}}, phòng {{RoomCode}}. Cần gia hạn hoặc hỗ trợ gọi {{HotelPhone}}. {{OptOutText}}"),
        new("TPL_INVOICE_ISSUED_EMAIL", "Hoá đơn điện tử", "EV-12", ENotificationChannel.Email, "Hoá đơn điện tử số {{InvoiceNumber}} từ {{HotelName}}",
            "Kính gửi {{BuyerName}}, {{HotelName}} đã phát hành hoá đơn điện tử số {{InvoiceNumber}}. Mã tra cứu hoá đơn: {{LookupCode}}. Trân trọng."),
        new("TPL_RESERVATION_CANCELLED_EMAIL", "Thông báo huỷ hoặc không đến", "EV-09", ENotificationChannel.Email, "Đặt phòng {{BookingReference}}: {{CancelType}} phòng",
            "Kính gửi {{GuestName}}, {{HotelName}} xác nhận phòng {{RoomTypeName}} của đặt phòng {{BookingReference}} (ngày {{CheckInDate}} và ngày {{CheckOutDate}}) đã ghi nhận: {{CancelType}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}."),
        new("TPL_BIRTHDAY_GREETING_EMAIL", "Chúc mừng sinh nhật", "BIRTHDAY_GREETING", ENotificationChannel.Email, "{{HotelName}} chúc mừng sinh nhật {{GuestName}}",
            "Kính gửi {{GuestName}}, {{HotelName}} xin chúc quý khách sinh nhật vui vẻ và hẹn gặp lại. Liên hệ: {{HotelPhone}}. {{OptOutText}}"),
        new("TPL_STOCK_NEGATIVE_ALERT_INTERNAL", "Cảnh báo tồn kho âm", "EV-13", ENotificationChannel.Internal, "Tồn kho âm: {{ProductName}} tại {{WarehouseName}}",
            "Sản phẩm {{ProductName}} tại kho {{WarehouseName}} của {{HotelName}} có tồn {{CurrentStock}} sau dòng ghi kho ngày {{BusinessDate}}. Kiểm tra nhập kho hoặc điều chỉnh kiểm kê."),
        new("TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL", "Cảnh báo đóng ngày lỗi", "EV-23", ENotificationChannel.Internal, "Đóng ngày lỗi: {{HotelName}}",
            "Đóng ngày {{BusinessDate}} của {{HotelName}} không hoàn tất, chưa đổi gì. Nguyên nhân: {{ErrorReason}}. Thử lại hoặc báo quản lý."),
        new("TPL_RESERVATION_CHANGED_EMAIL", "Đơn đã thay đổi", "EV-20", ENotificationChannel.Email, "Đặt phòng {{BookingReference}} đã thay đổi",
            "Kính gửi {{GuestName}}, {{HotelName}} xác nhận đặt phòng {{BookingReference}} của quý khách đã được thay đổi: phòng {{RoomTypeName}}, nhận phòng ngày {{CheckInDate}}, trả phòng ngày {{CheckOutDate}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}. Trân trọng."),
        new("TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL", "Cảnh báo ca đóng có chênh lệch", "EV-14", ENotificationChannel.Internal, "Ca {{ShiftId}} đóng có chênh lệch {{ShiftDifference}}",
            "Ca {{ShiftId}} tại {{HotelName}} do người dùng {{ShiftUserId}} đóng ngày {{BusinessDate}} có chênh lệch tiền mặt {{ShiftDifference}}. Kiểm tra bảng kê thu chi của ca."),
        new("TPL_HOLD_UNTIL_ALERT_INTERNAL", "Cảnh báo sắp hết hạn giữ phòng", "HOLD_UNTIL", ENotificationChannel.Internal, "Sắp hết hạn giữ phòng: {{BookingReference}}",
            "Đơn {{BookingReference}} tại {{HotelName}} giữ phòng tới {{HoldUntil}}. Liên hệ đối tác để xác nhận hoặc nhả phòng."),
        new("TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL", "Cảnh báo đóng ngày có cảnh báo", "EV-10", ENotificationChannel.Internal, "Đóng ngày có cảnh báo: {{HotelName}} ngày {{BusinessDate}}",
            "Đóng ngày {{BusinessDate}} của {{HotelName}} do người dùng {{CloseUserId}} thực hiện có {{WarningCount}} cảnh báo, trong đó {{HighWarningCount}} cảnh báo cao. Xem chi tiết ở báo cáo Night Audit của khách sạn."),
        new("TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL", "Cảnh báo đơn kênh bán hết phòng", "EV-32", ENotificationChannel.Internal, "Đơn kênh hết phòng: {{RoomTypeName}} đêm {{ShortageDate}}",
            "Đơn kênh {{ChannelOrderCode}} tại {{HotelName}} chưa áp được vì loại phòng {{RoomTypeName}} thiếu {{ShortageRooms}} phòng từ đêm {{ShortageDate}}. Vào danh sách Cần xử lý của kết nối kênh bán để kiểm tra, xếp phòng hoặc quyết định áp dù hết phòng. Đơn khác cùng loại phòng và cùng đêm đầu tiên thiếu trong ngày hệ thống này không báo lại."),
        new("TPL_BOOKING_CONFIRMED_SMS", "Xác nhận đặt phòng (SMS)", "EV-01", ENotificationChannel.Sms, null,
            "{{HotelName}} xác nhận đặt phòng {{BookingReference}} của {{GuestName}}: nhận phòng ngày {{CheckInDate}}, trả phòng ngày {{CheckOutDate}}. Liên hệ {{HotelPhone}}."),
        new("TPL_RESERVATION_CANCELLED_SMS", "Thông báo huỷ hoặc không đến (SMS)", "EV-09", ENotificationChannel.Sms, null,
            "{{HotelName}} xác nhận phòng {{RoomTypeName}} của đặt phòng {{BookingReference}} đã ghi nhận: {{CancelType}}. Liên hệ {{HotelPhone}}."),
    ];

    /// <summary>17 quy tắc thông báo mặc định (F-14-02 R-14-02-19…25), cùng nội dung script <c>2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql</c>; mỗi quy tắc trỏ mẫu CÙNG khách sạn theo <c>TemplateCode</c> (nạp mẫu trước). 11 quy tắc hoạt động.</summary>
    public static readonly IReadOnlyList<RuleItem> NotificationRules =
    [
        new("TPL_BOOKING_CONFIRMED_EMAIL", "EV-01", ENotificationChannel.Email, null, null, true),
        new("TPL_CHECKIN_REMINDER_EMAIL", "CHECKIN_REMINDER", ENotificationChannel.Email, 1, new TimeOnly(9, 0), true),
        new("TPL_WELCOME_CHECKIN_EMAIL", "EV-03", ENotificationChannel.Email, null, null, true),
        new("TPL_WELCOME_CHECKIN_SMS", "EV-03", ENotificationChannel.Sms, null, null, false),
        new("TPL_CHECKOUT_REMINDER_SMS", "CHECKOUT_REMINDER", ENotificationChannel.Sms, 60, null, false),
        new("TPL_INVOICE_ISSUED_EMAIL", "EV-12", ENotificationChannel.Email, null, null, true),
        new("TPL_RESERVATION_CANCELLED_EMAIL", "EV-09", ENotificationChannel.Email, null, null, true),
        new("TPL_BIRTHDAY_GREETING_EMAIL", "BIRTHDAY_GREETING", ENotificationChannel.Email, 0, new TimeOnly(9, 0), false),
        new("TPL_STOCK_NEGATIVE_ALERT_INTERNAL", "EV-13", ENotificationChannel.Internal, null, null, true),
        new("TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL", "EV-23", ENotificationChannel.Internal, null, null, true),
        new("TPL_RESERVATION_CHANGED_EMAIL", "EV-20", ENotificationChannel.Email, null, null, false),
        new("TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL", "EV-14", ENotificationChannel.Internal, null, null, true),
        new("TPL_HOLD_UNTIL_ALERT_INTERNAL", "HOLD_UNTIL", ENotificationChannel.Internal, 60, null, true),
        new("TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL", "EV-10", ENotificationChannel.Internal, null, null, true),
        new("TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL", "EV-32", ENotificationChannel.Internal, null, null, true),
        new("TPL_BOOKING_CONFIRMED_SMS", "EV-01", ENotificationChannel.Sms, null, null, false),
        new("TPL_RESERVATION_CANCELLED_SMS", "EV-09", ENotificationChannel.Sms, null, null, false),
    ];
}
