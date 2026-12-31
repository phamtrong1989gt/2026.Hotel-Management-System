namespace App.Modules.PMS.Persistence;

/// <summary>
/// DANH SÁCH BẢNG tham chiếu khách sạn của DC-12 (R-02-01-37) — MỘT chỗ duy nhất: MỌI bảng ở <c>_architecture/sql-table/*.sql</c> có cột <c>HotelId int</c>, TRỪ chính <c>Hotel</c> (số bảng do gate <c>HotelReferenceTablesTests</c> đo từ DDL; <c>GuestClass</c> thêm 2026-11-26 theo A-97; <c>BookingStatus</c>, <c>ComplaintCategory</c> và <c>Payment</c> thêm cùng đợt).
/// Dùng bởi <see cref="HotelReferenceCounter"/> (đếm theo <c>HotelId</c> của khách sạn đang Ngừng sử dụng).
/// <para><b>[NEEDS CONFIRMATION: QP-5 — nơi giữ danh sách]</b>: MODULES.md QP-5 ghi <c>sql-table/_config.json</c> nhưng tệp đó CHƯA có khoá danh sách ⇒ tạm suy từ DDL và đặt ở đây. Gate <c>HotelReferenceTablesTests</c> so danh sách này với DDL (thêm bảng có <c>HotelId</c>
/// mà quên thêm vào đây ⇒ đỏ). Bảng mới thêm là thêm MỘT dòng ở đây. Tên bảng CHỈ lấy từ hằng này (không từ đầu vào của người dùng) và được kiểm là định danh an toàn trước khi ghép vào câu đếm.</para>
/// <para>Hệ quả vận hành: câu đếm chạy trên MỌI bảng này nên bảng nào CHƯA có trong CSDL thật sẽ làm việc Ngừng sử dụng khách sạn BÁO LỖI RÕ (không nuốt lỗi — fail-closed) cho tới khi script tạo bảng của module đó được chạy.</para>
/// </summary>
public static class HotelReferenceTables
{
    /// <summary>Tên các bảng tham chiếu khách sạn (không schema; schema <c>dbo</c>), sắp theo thứ tự chữ cái.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        "AdvancedNote", "BatchOperation", "BookingStatus", "ChannelChange", "ChannelConnection", "ChannelConnectionState", "ChannelOrder", "ChannelOrderEvent", "ChannelRoomMap", "ChannelSyncLog", "CommandRequest", "Complaint", "ComplaintCategory", "Customer", "CustomerChannelConsent",
        "EInvoice", "EInvoiceItem", "EInvoiceItemSource", "EInvoiceProviderConfig", "EInvoiceProviderConfigValue",
        "EInvoiceProviderLog", "EInvoiceProviderRef", "EInvoiceReservation", "EInvoiceSetting", "EInvoiceTaxRateMap", "EInvoiceTaxSummary",
        "Floor", "FolioPageInfo", "FolioSetting", "GuestClass", "HotelServiceBinding", "NightAuditLog",
        "NotificationAlertSeen", "NotificationBatchItem", "NotificationHotelSetting", "NotificationLog",
        "NotificationRule", "NotificationScheduleState", "NotificationTemplate",
        "Partner", "PartnerGroup", "PartnerReceipt", "PartnerReceiptAllocation", "Payment", "Product",
        "Reservation", "ReservationRoom", "ReservationRoomCustomer", "ReservationRoomPrice",
        "Room", "RoomBlock", "RoomMoveHistory", "RoomType", "Service", "ServiceType",
        "Shift", "ShiftCashMovement", "ShiftCloseRequest", "ShiftDayCut", "ShiftDefinition", "ShiftOpeningEdit", "ShiftSetting",
        "StayDeclaration", "StayDeclarationExport", "StayDeclarationHistory", "StayDeclarationSetting",
        "StockCount", "StockCountLine", "StockMovement", "StockReceipt", "StockSetting", "StockTransfer",
        "TaxAndServiceCharge", "TicketPriceEALCheckIn", "TicketPriceForDay", "TicketPriceForHour", "TicketPriceHourSetting",
        "TimeSystem", "Transaction", "TransactionItem", "Unit", "Warehouse", "Zone",
    ];
}
