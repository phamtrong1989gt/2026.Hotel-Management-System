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
    /// <summary>Hạng khách (MOD-01 · F-01-02) — danh mục dùng chung, bảng <c>dbo.GuestClass</c>.</summary>
    DbSet<GuestClass> GuestClasses => Set<GuestClass>();

    /// <summary>Khách hàng (MOD-03) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>GuestClassId</c> (R-01-02-13, DC-12; luật B1–B2).</summary>
    DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Đơn vị tính (MOD-01 · F-01-03) — danh mục dùng chung, bảng <c>dbo.Unit</c>.</summary>
    DbSet<Unit> Units => Set<Unit>();

    /// <summary>Sản phẩm (MOD-02 · F11) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>UnitId</c> (R-01-03-10, DC-12; luật B1–B2).</summary>
    DbSet<Product> Products => Set<Product>();

    /// <summary>Dịch vụ (MOD-02 · F10) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>UnitId</c> (R-01-03-10, DC-12; luật B1–B2).</summary>
    DbSet<Service> Services => Set<Service>();

    /// <summary>Nguồn đặt phòng (MOD-01 · F-01-04) — danh mục dùng chung, bảng <c>dbo.BookingStatus</c>.</summary>
    DbSet<BookingStatus> BookingStatuses => Set<BookingStatus>();

    /// <summary>Đơn đặt phòng (MOD-06 · M06-F02) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>BookingStatusId</c> (R-01-04-11, DC-12; luật B1–B2).</summary>
    DbSet<Reservation> Reservations => Set<Reservation>();

    /// <summary>Loại khiếu nại (MOD-01 · F-01-06) — danh mục dùng chung, bảng <c>dbo.ComplaintCategory</c>.</summary>
    DbSet<ComplaintCategory> ComplaintCategories => Set<ComplaintCategory>();

    /// <summary>Khiếu nại (MOD-13) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>ComplaintCategoryId</c> (R-01-06-10, DC-12; luật B1–B2).</summary>
    DbSet<Complaint> Complaints => Set<Complaint>();

    /// <summary>Hình thức thanh toán (MOD-01 · F-01-07, module PaymentMethod) — danh mục dùng chung, bảng <c>dbo.Payment</c>; <see cref="Reservation"/> trỏ tới qua <c>PaymentId</c> (R-01-07-11, DC-12).</summary>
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

    /// <summary>Ghi chú nâng cao (MOD-01 · F-01-05, module AdvancedNote #4) — danh mục dùng chung, KHÔNG có <c>HotelId</c>; bảng <c>dbo.AdvancedNote</c>. <see cref="RoomAdvancedNote"/> trỏ tới qua <c>AdvancedNoteId</c> (đếm tham chiếu DC-12).</summary>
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

    /// <summary>Phiếu kiểm kê (MOD-12 · F04, F06) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.StockCount</c>.</summary>
    DbSet<StockCount> StockCounts => Set<StockCount>();

    /// <summary>Sổ biến động kho (MOD-12 · F01…F07) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.StockMovement</c>.</summary>
    DbSet<StockMovement> StockMovements => Set<StockMovement>();

    /// <summary>Phiếu chuyển kho (MOD-12 · F07) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>FromWarehouseId</c> + <c>ToWarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.StockTransfer</c>.</summary>
    DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();

    /// <summary>Dòng chi tiết sản phẩm của giao dịch (MOD-08 · F01, F02, F04, F08) — entity THEO KHÁCH SẠN của module khác; ở module Warehouse CHỈ ĐỌC để đếm <c>WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2); bảng <c>dbo.TransactionItem</c>.</summary>
    DbSet<TransactionItem> TransactionItems => Set<TransactionItem>();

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

    /// <summary>Nhóm đối tác (MOD-03 · F-03-01, module PartnerGroup #18) — entity THEO KHÁCH SẠN; bảng <c>dbo.PartnerGroup</c>. <see cref="Partner"/>, <see cref="Reservation"/> và ba bảng giá trỏ tới qua <c>PartnerGroupId</c> (đếm tham chiếu DC-12).</summary>
    DbSet<PartnerGroup> PartnerGroups => Set<PartnerGroup>();

    /// <summary>Đối tác (MOD-03 · F-03-02) — entity THEO KHÁCH SẠN của module khác (#19 sở hữu); ở module PartnerGroup CHỈ ĐỌC để đếm <c>PartnerGroupId</c> (R-03-01-13, DC-12; luật B1–B2); bảng <c>dbo.Partner</c>.</summary>
    DbSet<Partner> Partners => Set<Partner>();

    /// <summary>Ca định nghĩa (MOD-10 · F-10-09, module ShiftDefinition #25) — entity THEO KHÁCH SẠN; bảng <c>dbo.ShiftDefinition</c>. <see cref="Shift"/> trỏ tới qua <c>ShiftDefinitionId</c> (đếm <c>UsedCount</c>, R-10-09-12).</summary>
    DbSet<ShiftDefinition> ShiftDefinitions => Set<ShiftDefinition>();

    /// <summary>Ca làm việc (MOD-10 · F-10-01…) — entity THEO KHÁCH SẠN của module khác (#26 sở hữu); ở module ShiftDefinition CHỈ ĐỌC TỐI THIỂU để đếm <c>ShiftDefinitionId</c> (R-10-09-12 / 13, DC-12; luật B1–B2); bảng <c>dbo.Shift</c>.</summary>
    DbSet<Shift> Shifts => Set<Shift>();
}