namespace App.Modules.PMS.Domain;

/// <summary>
/// DANH MỤC CỐ ĐỊNH 14 loại thông báo (SRS MOD-14 <c>01_quy-tac-chung.md</c>, bảng "Danh mục loại thông báo" và "Biến cho phép"): nhóm, kênh cho phép, biến được dùng (R-14-01-5, R-14-01-6, R-14-01-9 … R-14-01-12).
/// Dữ liệu ở mã, không lưu bảng; thêm loại là thêm CUỐI kèm nới CHECK của <c>NotificationTemplate</c> bằng script migration. #43 / #45 dùng lại.
/// </summary>
public static class NotificationTriggerCatalog
{
    private static readonly ENotificationChannel[] EmailOrSms = [ENotificationChannel.Email, ENotificationChannel.Sms];
    private static readonly ENotificationChannel[] EmailOnly = [ENotificationChannel.Email];
    private static readonly ENotificationChannel[] InternalOnly = [ENotificationChannel.Internal];

    private static readonly string[] HotelVariables =
        [NotificationVariables.HotelName, NotificationVariables.HotelAddress, NotificationVariables.HotelPhone, NotificationVariables.HotelEmail];

    /// <summary>Mười bốn định nghĩa theo thứ tự của enum.</summary>
    public static IReadOnlyList<NotificationTriggerDefinition> All { get; } =
    [
        Define(ENotificationTriggerCode.BookingConfirmed, ENotificationTriggerGroup.Transaction, EmailOrSms,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.BookingReference, NotificationVariables.CheckInDate, NotificationVariables.CheckOutDate, NotificationVariables.BookingTerms]),
        Define(ENotificationTriggerCode.CheckInReminder, ENotificationTriggerGroup.ReminderMarketing, EmailOrSms,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.BookingReference, NotificationVariables.CheckInDate, NotificationVariables.CheckInTime, NotificationVariables.CheckOutDate, NotificationVariables.OptOutText]),
        Define(ENotificationTriggerCode.WelcomeCheckIn, ENotificationTriggerGroup.ReminderMarketing, EmailOrSms,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.BookingReference, NotificationVariables.RoomCode, NotificationVariables.CheckOutDate, NotificationVariables.CheckOutTime, NotificationVariables.OptOutText]),
        Define(ENotificationTriggerCode.CheckOutReminder, ENotificationTriggerGroup.ReminderMarketing, EmailOrSms,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.BookingReference, NotificationVariables.RoomCode, NotificationVariables.CheckOutDate, NotificationVariables.CheckOutTime, NotificationVariables.OptOutText]),
        Define(ENotificationTriggerCode.InvoiceIssued, ENotificationTriggerGroup.Transaction, EmailOnly,
            [.. HotelVariables, NotificationVariables.BuyerName, NotificationVariables.InvoiceNumber, NotificationVariables.LookupCode]),
        Define(ENotificationTriggerCode.ReservationCancelled, ENotificationTriggerGroup.Transaction, EmailOrSms,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.BookingReference, NotificationVariables.RoomTypeName, NotificationVariables.CancelType, NotificationVariables.CheckInDate, NotificationVariables.CheckOutDate]),
        Define(ENotificationTriggerCode.BirthdayGreeting, ENotificationTriggerGroup.ReminderMarketing, EmailOrSms,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.OptOutText]),
        Define(ENotificationTriggerCode.StockNegativeAlert, ENotificationTriggerGroup.Operations, InternalOnly,
            [NotificationVariables.HotelName, NotificationVariables.ProductName, NotificationVariables.WarehouseName, NotificationVariables.CurrentStock, NotificationVariables.BusinessDate]),
        Define(ENotificationTriggerCode.NightAuditFailedAlert, ENotificationTriggerGroup.Operations, InternalOnly,
            [NotificationVariables.HotelName, NotificationVariables.BusinessDate, NotificationVariables.ErrorReason]),
        Define(ENotificationTriggerCode.ReservationChanged, ENotificationTriggerGroup.Transaction, EmailOnly,
            [.. HotelVariables, NotificationVariables.GuestName, NotificationVariables.BookingReference, NotificationVariables.RoomTypeName, NotificationVariables.CheckInDate, NotificationVariables.CheckOutDate]),
        Define(ENotificationTriggerCode.ShiftDifferenceAlert, ENotificationTriggerGroup.Operations, InternalOnly,
            [NotificationVariables.HotelName, NotificationVariables.ShiftId, NotificationVariables.ShiftUserId, NotificationVariables.ShiftDifference, NotificationVariables.BusinessDate]),
        Define(ENotificationTriggerCode.HoldUntilAlert, ENotificationTriggerGroup.Operations, InternalOnly,
            [NotificationVariables.HotelName, NotificationVariables.BookingReference, NotificationVariables.HoldUntil]),
        Define(ENotificationTriggerCode.NightAuditWarningAlert, ENotificationTriggerGroup.Operations, InternalOnly,
            [NotificationVariables.HotelName, NotificationVariables.BusinessDate, NotificationVariables.WarningCount, NotificationVariables.HighWarningCount, NotificationVariables.CloseUserId]),
        Define(ENotificationTriggerCode.ChannelNoRoomAlert, ENotificationTriggerGroup.Operations, InternalOnly,
            [NotificationVariables.HotelName, NotificationVariables.ChannelOrderCode, NotificationVariables.RoomTypeName, NotificationVariables.ShortageDate, NotificationVariables.ShortageRooms]),
    ];

    private static readonly IReadOnlyDictionary<ENotificationTriggerCode, NotificationTriggerDefinition> ByTrigger = All.ToDictionary(x => x.Trigger);

    /// <summary>Hàm làm gì: tìm định nghĩa của một loại. Tham số: <paramref name="trigger"/> — loại. Trả về: định nghĩa, hoặc null khi giá trị không thuộc danh mục. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <returns>Định nghĩa hoặc null.</returns>
    public static NotificationTriggerDefinition? Find(ENotificationTriggerCode trigger) => ByTrigger.GetValueOrDefault(trigger);

    private static NotificationTriggerDefinition Define(ENotificationTriggerCode trigger, ENotificationTriggerGroup group, ENotificationChannel[] channels, string[] variables)
        => new(trigger, group, channels, variables);
}
