namespace App.Modules.PMS.Domain;

/// <summary>
/// Tên, nghĩa và giá trị xem trước CỐ ĐỊNH của mọi biến mẫu thông báo (R-14-01-9, R-14-01-11, R-14-01-18; BR-M14-050 định dạng ngày dd/MM/yyyy, giờ HH:mm). KHÔNG có biến số giấy tờ của khách (R-14-01-10, BR-M14-006).
/// Giá trị thật khi gửi do việc gửi (#45) cấp — dùng cùng tên biến.
/// </summary>
public static class NotificationVariables
{
    /// <summary>Tên khách sạn.</summary>
    public const string HotelName = "HotelName";

    /// <summary>Địa chỉ khách sạn.</summary>
    public const string HotelAddress = "HotelAddress";

    /// <summary>Điện thoại khách sạn.</summary>
    public const string HotelPhone = "HotelPhone";

    /// <summary>Email khách sạn.</summary>
    public const string HotelEmail = "HotelEmail";

    /// <summary>Điều khoản chung và chính sách huỷ.</summary>
    public const string BookingTerms = "BookingTerms";

    /// <summary>Họ tên người nhận.</summary>
    public const string GuestName = "GuestName";

    /// <summary>Tên người mua hoá đơn.</summary>
    public const string BuyerName = "BuyerName";

    /// <summary>Mã đặt phòng.</summary>
    public const string BookingReference = "BookingReference";

    /// <summary>Ngày nhận phòng.</summary>
    public const string CheckInDate = "CheckInDate";

    /// <summary>Ngày trả phòng.</summary>
    public const string CheckOutDate = "CheckOutDate";

    /// <summary>Giờ nhận phòng.</summary>
    public const string CheckInTime = "CheckInTime";

    /// <summary>Giờ trả phòng.</summary>
    public const string CheckOutTime = "CheckOutTime";

    /// <summary>Mã phòng.</summary>
    public const string RoomCode = "RoomCode";

    /// <summary>Tên loại phòng.</summary>
    public const string RoomTypeName = "RoomTypeName";

    /// <summary>Loại huỷ.</summary>
    public const string CancelType = "CancelType";

    /// <summary>Số hoá đơn.</summary>
    public const string InvoiceNumber = "InvoiceNumber";

    /// <summary>Mã tra cứu hoá đơn.</summary>
    public const string LookupCode = "LookupCode";

    /// <summary>Tên sản phẩm.</summary>
    public const string ProductName = "ProductName";

    /// <summary>Tên kho.</summary>
    public const string WarehouseName = "WarehouseName";

    /// <summary>Tồn hiện tại.</summary>
    public const string CurrentStock = "CurrentStock";

    /// <summary>Ngày hệ thống.</summary>
    public const string BusinessDate = "BusinessDate";

    /// <summary>Nguyên nhân lỗi đóng ngày.</summary>
    public const string ErrorReason = "ErrorReason";

    /// <summary>Hướng dẫn từ chối nhận thông báo.</summary>
    public const string OptOutText = "OptOutText";

    /// <summary>Mã ca.</summary>
    public const string ShiftId = "ShiftId";

    /// <summary>Người đóng ca.</summary>
    public const string ShiftUserId = "ShiftUserId";

    /// <summary>Chênh lệch tiền mặt của ca.</summary>
    public const string ShiftDifference = "ShiftDifference";

    /// <summary>Hạn giữ phòng.</summary>
    public const string HoldUntil = "HoldUntil";

    /// <summary>Số cảnh báo.</summary>
    public const string WarningCount = "WarningCount";

    /// <summary>Số cảnh báo cao.</summary>
    public const string HighWarningCount = "HighWarningCount";

    /// <summary>Người Đóng ngày.</summary>
    public const string CloseUserId = "CloseUserId";

    /// <summary>Mã đơn kênh.</summary>
    public const string ChannelOrderCode = "ChannelOrderCode";

    /// <summary>Ngày thiếu phòng.</summary>
    public const string ShortageDate = "ShortageDate";

    /// <summary>Số phòng thiếu.</summary>
    public const string ShortageRooms = "ShortageRooms";

    /// <summary>Mọi biến theo tên (so phân biệt hoa thường).</summary>
    public static IReadOnlyDictionary<string, NotificationVariableDefinition> All { get; } = new NotificationVariableDefinition[]
    {
        new(HotelName, "Tên khách sạn", "Khách sạn Mẫu"),
        new(HotelAddress, "Địa chỉ khách sạn", "12 Đường Mẫu, Quận 1"),
        new(HotelPhone, "Điện thoại khách sạn", "0900000000"),
        new(HotelEmail, "Email khách sạn", "lienhe@khachsanmau.example"),
        new(BookingTerms, "Điều khoản chung và chính sách huỷ của khách sạn", "Huỷ miễn phí trước ngày nhận 2 ngày. Huỷ muộn tính phí 1 đêm.", ENotificationChannel.Email, true),
        new(GuestName, "Họ tên người nhận (trống thì \"Quý khách\")", "Nguyễn Văn A"),
        new(BuyerName, "Tên người mua hoá đơn (trống thì \"Quý khách\")", "Công ty Mẫu"),
        new(BookingReference, "Mã đặt phòng", "BK-2026-00001"),
        new(CheckInDate, "Ngày nhận phòng (dd/MM/yyyy)", "15/11/2026"),
        new(CheckOutDate, "Ngày trả phòng (dd/MM/yyyy)", "17/11/2026"),
        new(CheckInTime, "Giờ chuẩn nhận phòng (HH:mm)", "14:00"),
        new(CheckOutTime, "Giờ chuẩn trả phòng (HH:mm)", "12:00"),
        new(RoomCode, "Mã phòng (nhiều phòng nối bằng dấu phẩy)", "201"),
        new(RoomTypeName, "Tên loại phòng", "Deluxe"),
        new(CancelType, "Loại thao tác: Huỷ hoặc Không đến", "Huỷ"),
        new(InvoiceNumber, "Số hoá đơn", "0000123"),
        new(LookupCode, "Mã tra cứu hoá đơn", "TC123456"),
        new(ProductName, "Tên sản phẩm", "Nước suối"),
        new(WarehouseName, "Tên kho", "Kho chính"),
        new(CurrentStock, "Tồn hiện tại của kho", "-2"),
        new(BusinessDate, "Ngày hệ thống hoặc ngày đóng liên quan (dd/MM/yyyy)", "14/11/2026"),
        new(ErrorReason, "Nguyên nhân đóng ngày lỗi", "Lỗi ghi dữ liệu"),
        new(OptOutText, "Hướng dẫn từ chối nhận thông báo", "Để ngừng nhận thông báo này, vui lòng liên hệ 0900000000."),
        new(ShiftId, "Mã ca", "12"),
        new(ShiftUserId, "Tên hiển thị của người dùng đã bấm đóng ca", "Lê Thu Hà"),
        new(ShiftDifference, "Chênh lệch tiền mặt của ca", "-50.000"),
        new(HoldUntil, "Hạn giữ phòng (dd/MM/yyyy HH:mm)", "10/12/2026 18:00"),
        new(WarningCount, "Số vướng mức Cảnh báo khi đóng ngày", "3"),
        new(HighWarningCount, "Số vướng mức Cảnh báo cao", "1"),
        new(CloseUserId, "Tên hiển thị của người dùng đã bấm Đóng ngày", "Lê Thu Hà"),
        new(ChannelOrderCode, "Mã đơn của kênh bán", "HL-6007"),
        new(ShortageDate, "Ngày đầu tiên thiếu phòng (dd/MM/yyyy)", "10/12/2026"),
        new(ShortageRooms, "Số phòng thiếu", "1"),
    }.ToDictionary(x => x.Name, StringComparer.Ordinal);
}
