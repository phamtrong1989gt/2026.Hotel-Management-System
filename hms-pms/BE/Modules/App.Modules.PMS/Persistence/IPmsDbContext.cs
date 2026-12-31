using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Slice interface — bề mặt <c>DbSet</c> của module PMS (default impl — <c>OperationalContext</c> không phải khai DbSet). Mỗi entity một dòng dưới đây.
/// <para>Thêm entity mới: khai <c>DbSet&lt;X&gt; Xs =&gt; Set&lt;X&gt;();</c> ở đây và đặt lớp <c>IEntityTypeConfiguration&lt;X&gt;</c> trong <c>Persistence/Configurations</c>
/// (<c>OperationalContext</c> nạp cả assembly này; bảng của phần mềm nằm ở <c>dbo</c> — khai tường minh <c>ToTable("X", "dbo")</c>).</para>
/// </summary>
public interface IPmsDbContext : IDbContext
{
    /// <summary>Hạng khách (MOD-01 · F-01-02) — entity THEO KHÁCH SẠN (A-97), bảng <c>dbo.GuestClass</c>.</summary>
    DbSet<GuestClass> GuestClasses => Set<GuestClass>();

    /// <summary>Khách hàng (MOD-03 · F-03-03, module Customer #20) — entity THEO KHÁCH SẠN, dữ liệu cá nhân; bảng <c>dbo.Customer</c>. Module GuestClass đếm <c>GuestClassId</c> trong khách sạn.</summary>
    DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Đơn vị tính (MOD-01 · F-01-03) — entity THEO KHÁCH SẠN (A-97), bảng <c>dbo.Unit</c>.</summary>
    DbSet<Unit> Units => Set<Unit>();

    /// <summary>Sản phẩm (MOD-02 · F11) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>UnitId</c> (R-01-03-10, DC-12; luật B1–B2).</summary>
    DbSet<Product> Products => Set<Product>();

    /// <summary>Dịch vụ (MOD-02 · F10) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>UnitId</c> (R-01-03-10, DC-12; luật B1–B2).</summary>
    DbSet<Service> Services => Set<Service>();

    /// <summary>Nguồn đặt phòng (MOD-01 · F-01-04) — entity THEO KHÁCH SẠN (A-97), bảng <c>dbo.BookingStatus</c>.</summary>
    DbSet<BookingStatus> BookingStatuses => Set<BookingStatus>();

    /// <summary>Đơn đặt phòng (MOD-06 · M06-F02) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>BookingStatusId</c> / <c>PaymentId</c> trong khách sạn (R-01-04-11, R-01-07-11, DC-12; luật B1–B2).</summary>
    DbSet<Reservation> Reservations => Set<Reservation>();

    /// <summary>Loại khiếu nại (MOD-01 · F-01-06) — entity THEO KHÁCH SẠN (A-97), bảng <c>dbo.ComplaintCategory</c>.</summary>
    DbSet<ComplaintCategory> ComplaintCategories => Set<ComplaintCategory>();

    /// <summary>Khiếu nại (MOD-13) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>ComplaintCategoryId</c> trong khách sạn (R-01-06-10, DC-12; luật B1–B2).</summary>
    DbSet<Complaint> Complaints => Set<Complaint>();

    /// <summary>Hình thức thanh toán (MOD-01 · F-01-07, module PaymentMethod) — entity THEO KHÁCH SẠN (A-97), bảng <c>dbo.Payment</c>; <see cref="Reservation"/> của cùng khách sạn trỏ tới qua <c>PaymentId</c> (R-01-07-11, DC-12).</summary>
    DbSet<Payment> Payments => Set<Payment>();

    /// <summary>Khách sạn (MOD-02 · F-02-01, module Hotel) — dữ liệu CHUNG toàn công ty, KHÔNG có <c>HotelId</c>; bảng <c>dbo.Hotel</c>. Cài <c>IHotelRoot</c> (H1b).</summary>
    DbSet<Hotel> Hotels => Set<Hotel>();

    /// <summary>Mức thuế / phí (MOD-02 · F13) — entity THEO KHÁCH SẠN của module khác; ở module Hotel K77 ghi ba mức mặc định, hai ô mức mặc định đọc; bảng <c>dbo.TaxAndServiceCharge</c>.</summary>
    DbSet<TaxAndServiceCharge> TaxAndServiceCharges => Set<TaxAndServiceCharge>();

    /// <summary>Kho (MOD-02 · F16) — entity THEO KHÁCH SẠN của module khác; ở module Hotel K77 tạo Kho chính <c>KHO_CHINH</c>; bảng <c>dbo.Warehouse</c>.</summary>
    DbSet<Warehouse> Warehouses => Set<Warehouse>();

    /// <summary>Loại dịch vụ (MOD-02 · F-02-09, module ServiceType #13) — entity THEO KHÁCH SẠN; bảng <c>dbo.ServiceType</c>. <see cref="Service"/> trỏ tới qua <c>ServiceTypeId</c> (đếm tham chiếu DC-12).</summary>
    DbSet<ServiceType> ServiceTypes => Set<ServiceType>();

    /// <summary>Khu vực (MOD-02 · F-02-02, module Zone #8) — entity THEO KHÁCH SẠN; bảng <c>dbo.Zone</c>. <see cref="Floor"/> / <see cref="Room"/> trỏ tới qua <c>ZoneId</c> (đếm tham chiếu DC-12).</summary>
    DbSet<Zone> Zones => Set<Zone>();

    /// <summary>Tầng (MOD-02 · F-02-03) — entity THEO KHÁCH SẠN của module khác; ở module Zone CHỈ ĐỌC để đếm <c>ZoneId</c> (R-02-02-11/13/14, DC-12; luật B1–B2); bảng <c>dbo.Floor</c>.</summary>
    DbSet<Floor> Floors => Set<Floor>();

    /// <summary>Phòng (MOD-02 · F-02-05) — entity THEO KHÁCH SẠN của module khác; ở module Zone CHỈ ĐỌC để đếm <c>ZoneId</c> (R-02-02-10/11/13/14, DC-12), module Loại phòng (#10) dùng lại để đếm <c>RoomTypeId</c>; bảng <c>dbo.Room</c>.</summary>
    DbSet<Room> Rooms => Set<Room>();

    /// <summary>Loại phòng (MOD-02 · F-02-04, module RoomType #10) — entity THEO KHÁCH SẠN; bảng <c>dbo.RoomType</c>. <see cref="Room"/> và sáu bảng chi-doc dưới đây trỏ tới qua <c>RoomTypeId</c> (đếm tham chiếu DC-12).</summary>
    DbSet<RoomType> RoomTypes => Set<RoomType>();

    /// <summary>Phòng-đơn (MOD-06 · M06-F02) — entity THEO KHÁCH SẠN của module khác; ở module Loại phòng CHỈ ĐỌC để đếm <c>RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2); bảng <c>dbo.ReservationRoom</c>.</summary>
    DbSet<ReservationRoom> ReservationRooms => Set<ReservationRoom>();

    /// <summary>Lịch sử đổi phòng (MOD-06 · M06-F06) — entity THEO KHÁCH SẠN của module khác; ở module Loại phòng CHỈ ĐỌC để đếm <c>FromRoomTypeId</c> + <c>ToRoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2); bảng <c>dbo.RoomMoveHistory</c>.</summary>
    DbSet<RoomMoveHistory> RoomMoveHistories => Set<RoomMoveHistory>();

    /// <summary>Giá theo ngày (MOD-04 · F01) — entity THEO KHÁCH SẠN của module khác; ở module Loại phòng CHỈ ĐỌC để đếm <c>RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2); bảng <c>dbo.TicketPriceForDay</c>.</summary>
    DbSet<TicketPriceForDay> TicketPriceForDays => Set<TicketPriceForDay>();

    /// <summary>Giá theo giờ — tiêu đề (MOD-04 · F02) — entity THEO KHÁCH SẠN của module khác; ở module Loại phòng CHỈ ĐỌC để đếm <c>RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2); bảng <c>dbo.TicketPriceForHour</c>.</summary>
    DbSet<TicketPriceForHour> TicketPriceForHours => Set<TicketPriceForHour>();

    /// <summary>Phụ phí đến sớm / về muộn — tiêu đề (MOD-04 · F03) — entity THEO KHÁCH SẠN của module khác; ở module Loại phòng CHỈ ĐỌC để đếm <c>RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2); bảng <c>dbo.TicketPriceEALCheckIn</c>.</summary>
    DbSet<TicketPriceEALCheckIn> TicketPriceEALCheckIns => Set<TicketPriceEALCheckIn>();

    /// <summary>Số phòng khả dụng chốt lúc Đóng ngày (MOD-11 · F02) — KHÔNG có <c>HotelId</c> (không theo khách sạn), khoá chính tổ hợp; ở module Loại phòng CHỈ ĐỌC để đếm <c>RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2); bảng <c>dbo.NightAuditAvailability</c>.</summary>
    DbSet<NightAuditAvailability> NightAuditAvailabilities => Set<NightAuditAvailability>();

    /// <summary>Nhật ký đóng ngày (MOD-11 · F-11-02 / 03 / 04, module #24 đợt 2) — entity THEO KHÁCH SẠN, CHỈ GHI THÊM (R-11-02-52); bảng <c>dbo.NightAuditLog</c>.</summary>
    DbSet<NightAuditLog> NightAuditLogs => Set<NightAuditLog>();

    /// <summary>Ghi chú nâng cao (MOD-01 · F-01-05, module AdvancedNote #4) — entity THEO KHÁCH SẠN (A-97), bảng <c>dbo.AdvancedNote</c>. <see cref="RoomAdvancedNote"/> trỏ tới qua <c>AdvancedNoteId</c> (đếm tham chiếu DC-12).</summary>
    DbSet<AdvancedNote> AdvancedNotes => Set<AdvancedNote>();

    /// <summary>Ghi chú nâng cao gắn phòng (MOD-02 · F08) — bảng nối thuần KHÔNG <c>HotelId</c>, khoá chính ghép <c>(RoomId, AdvancedNoteId)</c>; ở module AdvancedNote CHỈ ĐỌC để đếm <c>AdvancedNoteId</c> (R-01-05-11, DC-12; luật B1–B2); bảng <c>dbo.RoomAdvancedNote</c>.</summary>
    DbSet<RoomAdvancedNote> RoomAdvancedNotes => Set<RoomAdvancedNote>();

    /// <summary>Phòng thông nhau (MOD-02 · F-02-07, module RoomConnection #11) — bảng nối thuần KHÔNG <c>HotelId</c>, KHÔNG <c>Id</c>, khoá chính ghép <c>(RoomId, ConnectedRoomId)</c> với <c>RoomId &lt; ConnectedRoomId</c>; bảng <c>dbo.RoomConnection</c>.</summary>
    DbSet<RoomConnection> RoomConnections => Set<RoomConnection>();

    /// <summary>Dòng giá theo đêm của phòng-đơn (MOD-06) — entity THEO KHÁCH SẠN của module khác; ở module Phòng (#11) CHỈ ĐỌC để đếm <c>RoomId</c> (R-02-05-14, DC-12; luật B1–B2); bảng <c>dbo.ReservationRoomPrice</c>.</summary>
    DbSet<ReservationRoomPrice> ReservationRoomPrices => Set<ReservationRoomPrice>();

    /// <summary>Khoá phòng (MOD-02 · F-02-06, module #12) — entity THEO KHÁCH SẠN; ở module Phòng (#11) CHỈ ĐỌC để đếm <c>RoomId</c> (R-02-05-14, DC-12; luật B1–B2); bảng <c>dbo.RoomBlock</c>.</summary>
    DbSet<RoomBlock> RoomBlocks => Set<RoomBlock>();

    /// <summary>Khoá chống gửi trùng của lệnh ghi (DC-08; MOD-02 · F-02-06 R-02-06-10 / 11, module #12 RoomBlock) — bảng NỀN TẢNG ứng dụng, entity THEO KHÁCH SẠN, khoá chính tổ hợp (<c>HotelId</c>, <c>RequestId</c>); bảng <c>dbo.CommandRequest</c>.</summary>
    DbSet<CommandRequest> CommandRequests => Set<CommandRequest>();

    /// <summary>Hồ sơ khai báo lưu trú (MOD-07) — entity THEO KHÁCH SẠN của module khác; ở module Phòng (#11) CHỈ ĐỌC để đếm <c>RoomId</c> (R-02-05-14, DC-12; luật B1–B2); bảng <c>dbo.StayDeclaration</c>.</summary>
    DbSet<StayDeclaration> StayDeclarations => Set<StayDeclaration>();

    /// <summary>Lịch sử đổi trạng thái hồ sơ khai báo (MOD-07, module #37) — entity THEO KHÁCH SẠN, chỉ ghi thêm; bảng <c>dbo.StayDeclarationHistory</c>.</summary>
    DbSet<StayDeclarationHistory> StayDeclarationHistories => Set<StayDeclarationHistory>();

    /// <summary>Lô xuất file khai báo lưu trú (MOD-07 · F-07-02, module #37) — entity THEO KHÁCH SẠN; bảng <c>dbo.StayDeclarationExport</c>.</summary>
    DbSet<StayDeclarationExport> StayDeclarationExports => Set<StayDeclarationExport>();

    /// <summary>Phiếu kiểm kê (MOD-12 · F04, F06) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.StockCount</c>.</summary>
    DbSet<StockCount> StockCounts => Set<StockCount>();

    /// <summary>Sổ biến động kho (MOD-12 · F01…F07) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.StockMovement</c>.</summary>
    DbSet<StockMovement> StockMovements => Set<StockMovement>();

    /// <summary>Phiếu chuyển kho (MOD-12 · F07) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>FromWarehouseId</c> + <c>ToWarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.StockTransfer</c>.</summary>
    DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();

    /// <summary>Phiếu nhập kho (MOD-12 · F-12-03, A-197; module Stock #38) — entity THEO KHÁCH SẠN; dòng của phiếu là các dòng <see cref="StockMovement"/> mang <c>StockReceiptId</c>; bảng <c>dbo.StockReceipt</c>.</summary>
    DbSet<StockReceipt> StockReceipts => Set<StockReceipt>();

    /// <summary>Cấu hình kho theo khách sạn (MOD-12 · F06 — CF-21; module #38 tạo model + repository, F-12-06 #39 dùng) — MỘT hàng mỗi khách sạn; bảng <c>dbo.StockSetting</c>.</summary>
    DbSet<StockSetting> StockSettings => Set<StockSetting>();

    /// <summary>Dòng chi tiết sản phẩm của giao dịch (MOD-08 · F01, F02, F04, F08) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.TransactionItem</c>.</summary>
    DbSet<TransactionItem> TransactionItems => Set<TransactionItem>();

    /// <summary>Cấu hình Folio của khách sạn (MOD-08 · F-08-10, #31) — MỘT hàng mỗi khách sạn; bảng <c>dbo.FolioSetting</c>.</summary>
    DbSet<FolioSetting> FolioSettings => Set<FolioSetting>();

    /// <summary>Thông tin khách của bill (MOD-08 · F-08-01, #31); bảng <c>dbo.FolioPageInfo</c>.</summary>
    DbSet<FolioPageInfo> FolioPageInfos => Set<FolioPageInfo>();

    /// <summary>Gán dịch vụ cấu hình (MOD-02 · F-02-12, module HotelServiceBinding) — entity THEO KHÁCH SẠN, khoá chính tổ hợp (HotelId, BindingCode); bảng <c>dbo.HotelServiceBinding</c>. Module Dịch vụ đọc để chặn Ngừng sử dụng / xoá khi đang gán (R-02-10-36).</summary>
    DbSet<HotelServiceBinding> HotelServiceBindings => Set<HotelServiceBinding>();

    /// <summary>Liên kết sản phẩm ↔ dịch vụ (MOD-02 · F-02-11) — bảng của module khác; ở module Dịch vụ CHỈ để đếm (khoá BillType) và xoá cùng dịch vụ (R-02-10-20/37); khoá chính tổ hợp, không HotelId; bảng <c>dbo.ProductsService</c>.</summary>
    DbSet<ProductsService> ProductsServices => Set<ProductsService>();

    /// <summary>Ngày hệ thống (MOD-11) — entity THEO KHÁCH SẠN của module khác; ở module Dịch vụ CHỈ ĐỌC cho nhãn hiệu lực (R-02-10-33); bảng <c>dbo.TimeSystem</c>.</summary>
    DbSet<TimeSystem> TimeSystems => Set<TimeSystem>();

    /// <summary>Giao dịch tiền (MOD-08) — entity THEO KHÁCH SẠN của module khác; ở module Dịch vụ CHỈ ĐỌC để đếm <c>ServiceId</c> (DC-12); bảng <c>dbo.[Transaction]</c>.</summary>
    DbSet<Transaction> Transactions => Set<Transaction>();

    /// <summary>Phiếu thu đối tác (MOD-08) — entity THEO KHÁCH SẠN của module khác; ở module Dịch vụ CHỈ ĐỌC để đếm <c>ServiceId</c> (DC-12); bảng <c>dbo.PartnerReceipt</c>.</summary>
    DbSet<PartnerReceipt> PartnerReceipts => Set<PartnerReceipt>();

    /// <summary>Dòng phân bổ phiếu thu công nợ đối tác (MOD-08 · F-08-11, module #32) — entity THEO KHÁCH SẠN, CHỈ GHI THÊM; bảng <c>dbo.PartnerReceiptAllocation</c>.</summary>
    DbSet<PartnerReceiptAllocation> PartnerReceiptAllocations => Set<PartnerReceiptAllocation>();

    /// <summary>Nhóm đối tác (MOD-03 · F-03-01, module PartnerGroup #18) — entity THEO KHÁCH SẠN; bảng <c>dbo.PartnerGroup</c>. <see cref="Partner"/>, <see cref="Reservation"/> và ba bảng giá trỏ tới qua <c>PartnerGroupId</c> (đếm tham chiếu DC-12).</summary>
    DbSet<PartnerGroup> PartnerGroups => Set<PartnerGroup>();

    /// <summary>Đối tác (MOD-03 · F-03-02) — entity THEO KHÁCH SẠN của module khác (#19 sở hữu); ở module PartnerGroup CHỈ ĐỌC để đếm <c>PartnerGroupId</c> (R-03-01-13, DC-12; luật B1–B2); bảng <c>dbo.Partner</c>.</summary>
    DbSet<Partner> Partners => Set<Partner>();

    /// <summary>Ca định nghĩa (MOD-10 · F-10-09, module ShiftDefinition #25) — entity THEO KHÁCH SẠN; bảng <c>dbo.ShiftDefinition</c>. <see cref="Shift"/> trỏ tới qua <c>ShiftDefinitionId</c> (đếm <c>UsedCount</c>, R-10-09-12).</summary>
    DbSet<ShiftDefinition> ShiftDefinitions => Set<ShiftDefinition>();

    /// <summary>Ca làm việc (MOD-10 · F-10-01…) — entity THEO KHÁCH SẠN của module khác (#26 sở hữu); ở module ShiftDefinition CHỈ ĐỌC TỐI THIỂU để đếm <c>ShiftDefinitionId</c> (R-10-09-12 / 13, DC-12; luật B1–B2); bảng <c>dbo.Shift</c>.</summary>
    DbSet<Shift> Shifts => Set<Shift>();

    /// <summary>Dòng phiếu kiểm kê (MOD-12 · F04, F06) — entity THEO KHÁCH SẠN của module khác; ở module Sản phẩm CHỈ ĐỌC để đếm <c>ProductId</c> (R-02-11-19, DC-12; luật B1–B2); bảng <c>dbo.StockCountLine</c>.</summary>
    DbSet<StockCountLine> StockCountLines => Set<StockCountLine>();

    /// <summary>Đồng ý nhận thông báo theo kênh của khách (MOD-03 · F-03-04, module Customer #20) — entity THEO KHÁCH SẠN, khoá tổ hợp (CustomerId, Channel); bảng <c>dbo.CustomerChannelConsent</c>.</summary>
    DbSet<CustomerChannelConsent> CustomerChannelConsents => Set<CustomerChannelConsent>();

    /// <summary>Khách của phòng-đơn (MOD-06) — entity THEO KHÁCH SẠN của module khác; ở module Customer CHỈ ĐỌC để đếm <c>CustomerId</c> (DC-12); bảng <c>dbo.ReservationRoomCustomer</c>.</summary>
    DbSet<ReservationRoomCustomer> ReservationRoomCustomers => Set<ReservationRoomCustomer>();

    /// <summary>Nhật ký gửi thông báo (MOD-14) — entity THEO KHÁCH SẠN của module khác; ở module Customer CHỈ ĐỌC để đếm <c>CustomerId</c> (DC-12); bảng <c>dbo.NotificationLog</c>.</summary>
    DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    /// <summary>Quy tắc thông báo (MOD-14 · F-14-02, #43 sở hữu) — entity THEO KHÁCH SẠN; module Mẫu thông báo (#42) CHỈ ĐỌC để đếm <c>TemplateId</c> (DC-12); bảng <c>dbo.NotificationRule</c>.</summary>
    DbSet<NotificationRule> NotificationRules => Set<NotificationRule>();

    /// <summary>Mẫu thông báo (MOD-14 · F-14-01, module NotificationTemplate #42) — entity THEO KHÁCH SẠN; bảng <c>dbo.NotificationTemplate</c>.</summary>
    DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();

    /// <summary>Tham số gửi thông báo của khách sạn (MOD-14 · F-14-03, module NotificationSetting #44) — MỘT hàng mỗi khách sạn; entity THEO KHÁCH SẠN; bảng <c>dbo.NotificationHotelSetting</c>.</summary>
    DbSet<NotificationHotelSetting> NotificationHotelSettings => Set<NotificationHotelSetting>();

    /// <summary>Vùng đệm lô thông báo (MOD-14 · F-14-02 / F-14-05, module NotificationLog #45 sở hữu) — entity THEO KHÁCH SẠN; bảng <c>dbo.NotificationBatchItem</c>.</summary>
    DbSet<NotificationBatchItem> NotificationBatchItems => Set<NotificationBatchItem>();

    /// <summary>Trạng thái quét theo lịch (MOD-14 · F-14-05, module NotificationLog #45) — entity THEO KHÁCH SẠN; bảng <c>dbo.NotificationScheduleState</c>.</summary>
    DbSet<NotificationScheduleState> NotificationScheduleStates => Set<NotificationScheduleState>();

    /// <summary>Mốc đã xem cảnh báo vận hành theo người dùng (MOD-14 · F-14-06, module NotificationLog #45) — entity THEO KHÁCH SẠN; bảng <c>dbo.NotificationAlertSeen</c>.</summary>
    DbSet<NotificationAlertSeen> NotificationAlertSeens => Set<NotificationAlertSeen>();

    /// <summary>Mốc giờ lệch của phụ phí đến sớm / về muộn (MOD-04 · F-04-03, module TicketPriceEarlyLate #23) — KHÔNG có <c>HotelId</c>, khách sạn theo tiêu đề cha (R-04-03-21); bảng <c>dbo.TicketPriceEALCheckInItem</c>.</summary>
    DbSet<TicketPriceEALCheckInItem> TicketPriceEALCheckInItems => Set<TicketPriceEALCheckInItem>();

    /// <summary>Tham số giá theo giờ của khách sạn (MOD-04 · F-04-02) — entity THEO KHÁCH SẠN, chủ bảng là module #22; module phụ phí #23 chỉ đọc cách chọn mốc; bảng <c>dbo.TicketPriceHourSetting</c>.</summary>
    DbSet<TicketPriceHourSetting> TicketPriceHourSettings => Set<TicketPriceHourSetting>();

    /// <summary>Mốc giờ của giá theo giờ (MOD-04 · F-04-02, module TicketPriceForHour #22) — KHÔNG có <c>HotelId</c>, khách sạn theo tiêu đề cha (R-04-02-20); bảng <c>dbo.TicketPriceForHourItem</c>.</summary>
    DbSet<TicketPriceForHourItem> TicketPriceForHourItems => Set<TicketPriceForHourItem>();

    /// <summary>Cấu hình khai báo lưu trú của khách sạn (MOD-07 · F-07-05, module DeclarationSetting #36) — MỘT hàng mỗi khách sạn; entity THEO KHÁCH SẠN; bảng <c>dbo.StayDeclarationSetting</c>.</summary>
    DbSet<StayDeclarationSetting> StayDeclarationSettings => Set<StayDeclarationSetting>();

    /// <summary>Cấu hình nhà cung cấp hoá đơn điện tử (MOD-09 · F-09-04, module EInvoiceProvider #33) — entity THEO KHÁCH SẠN, khoá mã hoá ở cột <c>ApiSecretEnc</c>; bảng <c>dbo.EInvoiceProviderConfig</c>.</summary>
    DbSet<EInvoiceProviderConfig> EInvoiceProviderConfigs => Set<EInvoiceProviderConfig>();

    /// <summary>Khoá riêng của cấu hình nhà cung cấp (#33) — entity THEO KHÁCH SẠN, giá trị mã hoá ở cột <c>ValueEnc</c>; bảng <c>dbo.EInvoiceProviderConfigValue</c>.</summary>
    DbSet<EInvoiceProviderConfigValue> EInvoiceProviderConfigValues => Set<EInvoiceProviderConfigValue>();

    /// <summary>Thiết lập hoá đơn điện tử của khách sạn (#33) — MỘT hàng mỗi khách sạn; bảng <c>dbo.EInvoiceSetting</c>.</summary>
    DbSet<EInvoiceSetting> EInvoiceSettings => Set<EInvoiceSetting>();

    /// <summary>Ánh xạ mức thuế sang loại thuế suất (MOD-09 · F-09-05, #33) — entity THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceTaxRateMap</c>.</summary>
    DbSet<EInvoiceTaxRateMap> EInvoiceTaxRateMaps => Set<EInvoiceTaxRateMap>();

    /// <summary>Hoá đơn điện tử (MOD-09 · F-09-01…03) — entity THEO KHÁCH SẠN của chức năng khác; ở #33 CHỈ ĐỌC (R-09-04-14, -39; luật B1–B2); bảng <c>dbo.EInvoice</c>.</summary>
    DbSet<EInvoice> EInvoices => Set<EInvoice>();

    /// <summary>Nguồn tra cứu mã số thuế dùng chung mọi khách sạn (quyết định EInvoice #41); bảng <c>dbo.EInvoiceTaxLookupSource</c>.</summary>
    DbSet<EInvoiceTaxLookupSource> EInvoiceTaxLookupSources => Set<EInvoiceTaxLookupSource>();

    /// <summary>Dòng hoá đơn điện tử (MOD-09 · F-09-01…03, module EInvoice #34) — entity THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceItem</c>.</summary>
    DbSet<EInvoiceItem> EInvoiceItems => Set<EInvoiceItem>();

    /// <summary>Nguồn dòng gộp của hoá đơn (#34) — THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceItemSource</c>.</summary>
    DbSet<EInvoiceItemSource> EInvoiceItemSources => Set<EInvoiceItemSource>();

    /// <summary>Bill của hoá đơn + khoá bill INV-13 (#34) — THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceReservation</c>.</summary>
    DbSet<EInvoiceReservation> EInvoiceReservations => Set<EInvoiceReservation>();

    /// <summary>Tổng hợp thuế của hoá đơn (#34) — THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceTaxSummary</c>.</summary>
    DbSet<EInvoiceTaxSummary> EInvoiceTaxSummaries => Set<EInvoiceTaxSummary>();

    /// <summary>Nhật ký gọi nhà cung cấp hoá đơn (dùng chung #34 / #35, chỉ ghi thêm) — THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceProviderLog</c>.</summary>
    DbSet<EInvoiceProviderLog> EInvoiceProviderLogs => Set<EInvoiceProviderLog>();

    /// <summary>Mã tham chiếu nhà cung cấp của hoá đơn (dùng chung, chỉ ghi thêm) — THEO KHÁCH SẠN; bảng <c>dbo.EInvoiceProviderRef</c>.</summary>
    DbSet<EInvoiceProviderRef> EInvoiceProviderRefs => Set<EInvoiceProviderRef>();

    /// <summary>Lịch sử Sửa tiền đầu ca (MOD-10 · F-10-01, module Shift #26) — entity THEO KHÁCH SẠN, chỉ ghi thêm; bảng <c>dbo.ShiftOpeningEdit</c>.</summary>
    DbSet<ShiftOpeningEdit> ShiftOpeningEdits => Set<ShiftOpeningEdit>();

    /// <summary>Yêu cầu đóng ca chờ duyệt (MOD-10 · F-10-02 / F-10-03, #26) — entity THEO KHÁCH SẠN; bảng <c>dbo.ShiftCloseRequest</c>.</summary>
    DbSet<ShiftCloseRequest> ShiftCloseRequests => Set<ShiftCloseRequest>();

    /// <summary>Tham số kiểm soát ca (MOD-10 · F-10-06, #26) — MỘT hàng mỗi khách sạn; bảng <c>dbo.ShiftSetting</c>.</summary>
    DbSet<ShiftSetting> ShiftSettings => Set<ShiftSetting>();

    /// <summary>Mốc đóng ngày / mở lại ngày ghi vào ca (MOD-10 · F-10-07, A-126: chỉ ghi thêm bởi bên nhận EV-10 / EV-11; báo cáo bàn giao và GATE-06 đọc); bảng <c>dbo.ShiftDayCut</c>.</summary>
    DbSet<ShiftDayCut> ShiftDayCuts => Set<ShiftDayCut>();

    /// <summary>Khoản Nộp két / Chi tiền mặt trong ca (MOD-10 · F-10-08, module #27 sở hữu; ở #26 CHỈ ĐỌC); bảng <c>dbo.ShiftCashMovement</c>.</summary>
    DbSet<ShiftCashMovement> ShiftCashMovements => Set<ShiftCashMovement>();

    /// <summary>Lô thao tác hàng loạt (DC-13, SM-09) — bảng NỀN TẢNG dùng chung, entity THEO KHÁCH SẠN, tạo ở module #30 Housekeeping (A-117); bảng <c>dbo.BatchOperation</c> (khoá cột <c>BatchId</c>).</summary>
    DbSet<BatchOperation> BatchOperations => Set<BatchOperation>();

    /// <summary>Một dòng của lô (DC-13) — bảng NỀN TẢNG dùng chung, KHÔNG <c>HotelId</c> (phạm vi thừa hưởng từ lô), khoá tổ hợp (<c>BatchId</c>, <c>ItemNo</c>); bảng <c>dbo.BatchOperationItem</c>.</summary>
    DbSet<BatchOperationItem> BatchOperationItems => Set<BatchOperationItem>();

    /// <summary>Cấu hình kết nối Hotel Link (MOD-16, module ChannelConfig #49) — MỘT hàng mỗi khách sạn; bảng <c>dbo.ChannelConnection</c>.</summary>
    DbSet<ChannelConnection> ChannelConnections => Set<ChannelConnection>();

    /// <summary>Tình trạng chạy của kết nối kênh bán (#49) — bảng <c>dbo.ChannelConnectionState</c>.</summary>
    DbSet<ChannelConnectionState> ChannelConnectionStates => Set<ChannelConnectionState>();

    /// <summary>Ghép loại phòng với kênh bán (#49) — bảng <c>dbo.ChannelRoomMap</c>.</summary>
    DbSet<ChannelRoomMap> ChannelRoomMaps => Set<ChannelRoomMap>();

    /// <summary>Nhật ký gọi Hotel Link (#49, chỉ thêm) — bảng <c>dbo.ChannelSyncLog</c>.</summary>
    DbSet<ChannelSyncLog> ChannelSyncLogs => Set<ChannelSyncLog>();

    /// <summary>Hộp thư đơn nhận từ Hotel Link (MOD-16, module ChannelOrder #50) — bảng <c>dbo.ChannelOrder</c>.</summary>
    DbSet<ChannelOrder> ChannelOrders => Set<ChannelOrder>();

    /// <summary>Lịch sử xử lý đơn kênh (#50, chỉ thêm) — bảng <c>dbo.ChannelOrderEvent</c>.</summary>
    DbSet<ChannelOrderEvent> ChannelOrderEvents => Set<ChannelOrderEvent>();
}
