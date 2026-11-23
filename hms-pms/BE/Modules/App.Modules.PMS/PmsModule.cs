using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PTCore.Application;
using PTCore.Domain.SeedWork;
using PTCore.Modules.Category.Application;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS;

/// <summary>
/// Module registrar — nghiệp vụ của phần mềm PMS (database vai trò Operational, ca B). Mỗi entity mới: thêm repository (<c>AddRoutedRepository</c>) + dịch vụ (<c>AddRoleService</c>, + cache danh mục nếu có) ở đây — xem <c>README.md</c>.
/// Hiện có: hợp đồng bắt buộc của lõi (<see cref="IDepartmentUsageChecker"/>) + MOD-01 · F-01-02 Hạng khách (<c>GuestClass</c>) + MOD-01 · F-01-03 Đơn vị tính (<c>MeasureUnit</c>, entity <c>Unit</c>)
/// + MOD-01 · F-01-04 Nguồn đặt phòng (<c>BookingStatus</c>, có Xuất / Nhập Excel + thao tác hàng loạt)
/// + MOD-01 · F-01-06 Loại khiếu nại (<c>ComplaintCategory</c>, cùng khuôn BookingStatus)
/// + MOD-01 · F-01-07 Hình thức thanh toán (<c>PaymentMethod</c>, entity <c>Payment</c>, cùng khuôn BookingStatus)
/// + MOD-02 · F-02-01 Khách sạn (<c>Hotel</c>, module #7: K77, <c>IHotelResolver</c> THẬT, đếm tham chiếu DC-12, H3 <c>IEventPublisher</c> tối thiểu; kèm model + repository <c>TaxAndServiceCharge</c> / <c>Warehouse</c> cho K77)
/// + MOD-02 · F-02-09 Loại dịch vụ (<c>ServiceType</c>, module #13: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel + hàng loạt; ba thuộc tính khoá khi đã có dịch vụ)
/// + MOD-02 · F-02-02 Khu vực (<c>Zone</c>, module #8: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel + hàng loạt; chặn đổi Loại khi còn phòng, chặn Ngừng sử dụng khi còn tầng / phòng đang Sử dụng; kèm model + repository <c>Floor</c> / <c>Room</c> chỉ để đếm)
/// + MOD-02 · F-02-03 Tầng (<c>Floor</c>, module #9: THEO KHÁCH SẠN — repository có phạm vi H1; KHÔNG Xuất / Nhập Excel; hàng loạt; khoá ngoại <c>ZoneId</c> bất biến, chặn thêm / bật lại dưới khu vực Ngừng sử dụng, chặn Ngừng sử dụng khi còn phòng đang Sử dụng, chặn xoá khi còn phòng; hàm đọc <c>CountByFloorAsync</c> thêm vào repository <c>Room</c>)
/// + MOD-02 · F-02-04 Loại phòng (<c>RoomType</c>, module #10: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel + hàng loạt; chặn Ngừng sử dụng khi còn phòng đang Sử dụng, chặn xoá khi còn tham chiếu ở 8 cột của 7 bảng; kèm model + repository <c>ReservationRoom</c> / <c>RoomMoveHistory</c> / <c>TicketPriceForDay</c> / <c>TicketPriceForHour</c> / <c>TicketPriceEALCheckIn</c> / <c>NightAuditAvailability</c> chỉ để đếm)
/// + MOD-01 · F-01-05 Ghi chú nâng cao (<c>AdvancedNote</c>, module #4: danh mục dùng chung, hàng loạt, KHÔNG Xuất / Nhập Excel; kèm model + repository <c>RoomAdvancedNote</c> chỉ để đếm)
/// + MOD-02 · F-02-16 Danh mục kho (<c>Warehouse</c>, module #14: THEO KHÁCH SẠN — repository có phạm vi H1; KHÔNG Xuất / Nhập Excel; hàng loạt; Kho chính <c>KHO_CHINH</c> khoá Mã / không ngừng / không xoá, chặn Ngừng sử dụng khi là kho xuất của dịch vụ đang Sử dụng, chặn xoá khi còn tham chiếu ở 5 bảng; kèm model + repository <c>StockCount</c> / <c>StockMovement</c> / <c>StockTransfer</c> / <c>TransactionItem</c> chỉ để đếm)
/// + MOD-10 · F-10-09 Danh mục ca (<c>ShiftDefinition</c>, module #25: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel; KHÔNG xoá / hàng loạt; chống gửi trùng <c>RequestId</c> qua lớp dùng chung <c>CommandRequestGuard</c>, khoá lạc quan <c>ExpectedUpdatedDate</c>, xác nhận <c>ConfirmUsed</c>; kèm model + repository chỉ đọc <c>Shift</c> để đếm <c>UsedCount</c>)
/// + mô hình chỉ đọc <c>Customer</c> (MOD-03), <c>Product</c> · <c>Service</c> (MOD-02), <c>Reservation</c> (MOD-06), <c>Complaint</c> (MOD-13) — luật B1–B2.
/// </summary>
public static class PmsModule
{
    /// <summary>
    /// Hàm làm gì: đăng ký toàn bộ module nghiệp vụ PMS vào DI — hợp đồng bắt buộc của lõi (<see cref="IDepartmentUsageChecker"/>: <c>DepartmentService</c> của module Category xin nó để chặn xóa đơn vị còn được tham chiếu;
    /// bản cài <see cref="PmsDepartmentUsage"/> báo đơn vị đang gắn khách sạn qua <c>Hotel.DepartmentMappingId</c>), hạ tầng NGỮ CẢNH KHÁCH SẠN H1 (<see cref="HotelScopeServiceCollectionExtensions.AddHotelScope"/>: <c>IHotelContext</c> + bộ lọc 403 / 400 + <c>IHotelResolver</c> mặc định,
    /// bị bản THẬT của module Hotel đè),
    /// registry danh mục <c>categoryData</c>, và repository + dịch vụ của từng entity.
    /// Tham số: <paramref name="services"/> — bộ đăng ký DI. Trả về: chính <paramref name="services"/> để nối lệnh. Tác dụng phụ: thêm dịch vụ vào DI.
    /// </summary>
    /// <param name="services">Bộ đăng ký DI.</param>
    /// <returns>Chính <paramref name="services"/> để nối lệnh.</returns>
    public static IServiceCollection AddPmsModule(this IServiceCollection services)
    {
        services.AddScoped<IDepartmentUsageChecker, PmsDepartmentUsage>();

        // ── H1 Ngữ cảnh khách sạn (hạ tầng, A-82 / A-83): IHotelContext + bộ lọc 403 / 400 + IHotelResolver mặc định (module Hotel #7 đăng ký bản thật). Repository có phạm vi kế thừa HotelScopedRepository<,> — xem README ──
        services.AddHotelScope();

        // ── Registry danh mục (1 / module): tự dò [CategorySql] trong namespace Domain → categoryData.GuestClasses, Units, BookingStatuses, ComplaintCategories, Payments ──
        services.AddScoped<IModuleCategoryRegistry, PmsCategoryRegistry>();

        // ── MOD-01 · F-01-02 Hạng khách (GuestClass) ── repository gắn route + dịch vụ nhận ILogService / ITransactionExecutor của Operational + cache danh mục ĐÓNG (bản mở của Platform nhận context Core)
        services.AddRoutedRepository<IGuestClassRepository, GuestClassRepository>(RepositoryRole.Operational);
        services.AddRoleService<IGuestClassService, GuestClassService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<GuestClass>(services);

        // ── MOD-03 Khách hàng (Customer) — CHỈ model + repository (luật B1–B2): GuestClass đếm Customer.GuestClassId; dịch vụ / controller do module Khách hàng sinh sau ──
        services.AddRoutedRepository<ICustomerRepository, CustomerRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-03 Đơn vị tính (MeasureUnit; entity gốc Unit) ── cùng khuôn GuestClass: repository gắn route + dịch vụ + cache danh mục ĐÓNG (categoryData.Units)
        services.AddRoutedRepository<IUnitRepository, UnitRepository>(RepositoryRole.Operational);
        services.AddRoleService<IUnitService, UnitService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<Unit>(services);

        // ── MOD-02 Sản phẩm (Product) · Dịch vụ (Service) — CHỈ model + repository (luật B1–B2): MeasureUnit đếm Product.UnitId / Service.UnitId (DC-12); dịch vụ / controller do module Sản phẩm / Dịch vụ sinh sau ──
        services.AddRoutedRepository<IProductRepository, ProductRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IServiceRepository, ServiceRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-04 Nguồn đặt phòng (BookingStatus) ── cùng khuôn GuestClass + Xuất / Nhập Excel + thao tác hàng loạt: repository gắn route + dịch vụ (nhận IBatchActionExecutor) + cache danh mục ĐÓNG (categoryData.BookingStatuses)
        services.AddRoutedRepository<IBookingStatusRepository, BookingStatusRepository>(RepositoryRole.Operational);
        services.AddRoleService<IBookingStatusService, BookingStatusService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<BookingStatus>(services);
        services.AddKeyedScoped<IImportService, BookingStatusImportService>("BookingStatus");   // Nhập Excel (R-01-04-19): khoá = tên controller, controller nhận bằng [FromKeyedServices("BookingStatus")]

        // ── MOD-06 Đơn đặt phòng (Reservation) — CHỈ model + repository (luật B1–B2): BookingStatus đếm Reservation.BookingStatusId (DC-12); dịch vụ / controller do module Đặt phòng sinh sau ──
        services.AddRoutedRepository<IReservationRepository, ReservationRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-06 Loại khiếu nại (ComplaintCategory) ── cùng khuôn BookingStatus (Xuất / Nhập Excel + thao tác hàng loạt): repository gắn route + dịch vụ (nhận IBatchActionExecutor) + cache danh mục ĐÓNG (categoryData.ComplaintCategories)
        services.AddRoutedRepository<IComplaintCategoryRepository, ComplaintCategoryRepository>(RepositoryRole.Operational);
        services.AddRoleService<IComplaintCategoryService, ComplaintCategoryService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<ComplaintCategory>(services);
        services.AddKeyedScoped<IImportService, ComplaintCategoryImportService>("ComplaintCategory");   // Nhập Excel (R-01-06-17): khoá = tên controller, controller nhận bằng [FromKeyedServices("ComplaintCategory")]

        // ── MOD-13 Khiếu nại (Complaint) — CHỈ model + repository (luật B1–B2): ComplaintCategory đếm Complaint.ComplaintCategoryId (DC-12); dịch vụ / controller do module Khiếu nại và đền bù sinh sau ──
        services.AddRoutedRepository<IComplaintRepository, ComplaintRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-07 Hình thức thanh toán (PaymentMethod; entity gốc Payment — D-02) ── cùng khuôn BookingStatus (Xuất / Nhập Excel + thao tác hàng loạt): repository gắn route + dịch vụ (nhận IBatchActionExecutor) + cache danh mục ĐÓNG (categoryData.Payments).
        // Đếm tham chiếu dùng lại IReservationRepository đã đăng ký ở khối MOD-06 phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IPaymentRepository, PaymentRepository>(RepositoryRole.Operational);
        services.AddRoleService<IPaymentService, PaymentService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<Payment>(services);
        services.AddKeyedScoped<IImportService, PaymentImportService>("PaymentMethod");   // Nhập Excel (R-01-07-20): khoá = tên CONTROLLER PaymentMethod (KHÔNG theo entity Payment — GAP G2), controller nhận bằng [FromKeyedServices("PaymentMethod")]

        // ── MOD-02 · F-02-01 Khách sạn (Hotel; entity gốc Hotel — module #7) ── dữ liệu CHUNG (không HotelId, không IHotelScoped), KHÔNG categoryData / cache danh mục.
        // Hotel: repository thường + dịch vụ (nhận ITransactionExecutor / ILogService ⇒ AddRoleService). Dịch vụ cần IDbContextFactory<HotelLookupDbContext> (resolver, bộ đếm DC-12, PmsDepartmentUsage) — HOST đăng ký cùng chuỗi kết nối Operational (App.Api.PMS ProjectComposition).
        services.AddRoutedRepository<IHotelRepository, HotelRepository>(RepositoryRole.Operational);
        services.AddRoleService<IHotelService, HotelService>(RepositoryRole.Operational);

        // ── MOD-02 TaxAndServiceCharge · Warehouse — CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO): K77 ghi ba mức thuế phí + Kho chính cho khách sạn MỚI bằng AddForNewHotelAsync (H1b — repository override AllowNewHotelWrites); chủ chức năng F-02-13 / F-02-16 sinh sau ──
        // Entity THEO KHÁCH SẠN ⇒ repository kế thừa HotelScopedRepository; KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<ITaxAndServiceChargeRepository, TaxAndServiceChargeRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IWarehouseRepository, WarehouseRepository>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-09 Loại dịch vụ (ServiceType; module #13) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); hai enum EServiceTypeNature / EServiceTypePaymentKind vào categoryData nhờ [CategoryEnum] (registry tự dò). Đếm tham chiếu dùng lại IServiceRepository đã đăng ký ở khối MOD-02 phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IServiceTypeRepository, ServiceTypeRepository>(RepositoryRole.Operational);
        services.AddRoleService<IServiceTypeService, ServiceTypeService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, ServiceTypeImportService>("ServiceType");   // Nhập Excel (PRD §5.14): khoá = tên controller, controller nhận bằng [FromKeyedServices("ServiceType")]

        // ── MOD-02 · F-02-02 Khu vực (Zone; module #8) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); enum EZoneType vào categoryData nhờ [CategoryEnum] (registry tự dò).
        services.AddRoutedRepository<IZoneRepository, ZoneRepository>(RepositoryRole.Operational);
        services.AddRoleService<IZoneService, ZoneService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, ZoneImportService>("Zone");   // Nhập Excel (PRD §5.14): khoá = tên controller, controller nhận bằng [FromKeyedServices("Zone")]

        // ── MOD-02 Floor · Room — CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO): Zone đếm Floor.ZoneId / Room.ZoneId (DC-12); module Loại phòng (#10) dùng lại Room; chủ chức năng F-02-03 / F-02-05 sinh sau ──
        // Entity THEO KHÁCH SẠN ⇒ repository kế thừa HotelScopedRepository (mặc định đóng ghi hẹp khách sạn mới); KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IFloorRepository, FloorRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IRoomRepository, RoomRepository>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-03 Tầng (Floor; module #9) ── THEO KHÁCH SẠN (H1, A-84): repository tầng + phòng ĐÃ đăng ký ở khối Floor · Room phía trên (luật B2 — không đăng ký lại) + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + thao tác hàng loạt; KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) nên KHÔNG IImportService keyed.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Khoá ngoại ZoneId kiểm bằng IZoneRepository đã đăng ký ở khối Khu vực phía trên (RequireSameHotelAsync — A-84 mục 2).
        services.AddRoleService<IFloorService, FloorService>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-04 Loại phòng (RoomType; module #10) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Đếm tham chiếu dùng lại IRoomRepository đã đăng ký ở khối Floor · Room phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IRoomTypeRepository, RoomTypeRepository>(RepositoryRole.Operational);
        services.AddRoleService<IRoomTypeService, RoomTypeService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, RoomTypeImportService>("RoomType");   // Nhập Excel (PRD §5.14): khoá = tên controller, controller nhận bằng [FromKeyedServices("RoomType")]

        // ── MOD-02 · F-02-05 Phòng (Room; module #11) + F-02-07 Phòng thông nhau (RoomConnection) + F-02-08 Ghi chú nâng cao gắn phòng (RoomAdvancedNote) — BA controller, MỘT lượt (A-90 mục 1) ──
        // Room (IRoomRepository) ĐÃ đăng ký ở khối Floor · Room phía trên; RoomAdvancedNote (IRoomAdvancedNoteRepository) ĐÃ đăng ký ở khối AdvancedNote (luật B2 — không đăng ký lại). THÊM: RoomConnection (sở hữu, bảng nối thuần ⇒ repository thường)
        // + ba bảng chi-doc để ĐẾM tham chiếu theo RoomId (R-02-05-14, DC-12): ReservationRoomPrice · RoomBlock · StayDeclaration (có HotelId ⇒ HotelScopedRepository; KHÔNG AddOperationalCategoryCache — gate HotelScopeArchitectureTests).
        // KHÔNG đăng ký BatchOperation / BatchOperationItem / CommandRequest (khung lô DC-13 hoãn — A-90 mục 2). Hàng loạt dùng IBatchActionExecutor CHUẨN của lõi (đồng bộ, mỗi phòng một giao dịch).
        // GATE-08 = IRoomChangeGate (A-90 mục 4): bản mặc định «chưa có bên đăng ký ⇒ mọi phòng Hợp lệ, ghi log» (TryAdd để MOD-06 #28 đè bằng bản thật). EV-31 phát qua IEventPublisher (H3; hiện ghi log, outbox chờ A-55).
        services.AddRoutedRepository<IRoomConnectionRepository, RoomConnectionRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IReservationRoomPriceRepository, ReservationRoomPriceRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IRoomBlockRepository, RoomBlockRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IStayDeclarationRepository, StayDeclarationRepository>(RepositoryRole.Operational);
        services.AddScoped<IRoomReferenceCounter, RoomReferenceCounter>();
        services.TryAddScoped<IRoomChangeGate, AllowAllRoomChangeGate>();
        services.AddRoleService<IRoomService, RoomService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, RoomImportService>("Room");   // Nhập Excel (PRD §5.14): khoá = tên controller, controller nhận bằng [FromKeyedServices("Room")]
        services.AddRoleService<IRoomConnectionService, RoomConnectionService>(RepositoryRole.Operational);
        services.AddRoleService<IRoomAdvancedNoteService, RoomAdvancedNoteService>(RepositoryRole.Operational);

        // ── MOD-06 ReservationRoom · RoomMoveHistory · MOD-04 TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn · MOD-11 NightAuditAvailability — CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO): RoomType đếm RoomTypeId (DC-12); dịch vụ / controller do module Đặt phòng / Bảng giá / Đóng ngày sinh sau ──
        // Năm bảng có HotelId ⇒ repository kế thừa HotelScopedRepository (mặc định đóng ghi hẹp khách sạn mới); NightAuditAvailability KHÔNG có HotelId (khoá chính tổ hợp) ⇒ repository thường. KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IReservationRoomRepository, ReservationRoomRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IRoomMoveHistoryRepository, RoomMoveHistoryRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITicketPriceForDayRepository, TicketPriceForDayRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITicketPriceForHourRepository, TicketPriceForHourRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITicketPriceEALCheckInRepository, TicketPriceEALCheckInRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<INightAuditAvailabilityRepository, NightAuditAvailabilityRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-05 Ghi chú nâng cao (AdvancedNote; module #4) ── danh mục DÙNG CHUNG (KHÔNG HotelId) cùng khuôn BookingStatus nhưng KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22): repository gắn route + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + cache danh mục ĐÓNG (categoryData.AdvancedNotes); enum EAdvancedNoteType vào categoryData nhờ [CategoryEnum] (registry tự dò).
        services.AddRoutedRepository<IAdvancedNoteRepository, AdvancedNoteRepository>(RepositoryRole.Operational);
        services.AddRoleService<IAdvancedNoteService, AdvancedNoteService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<AdvancedNote>(services);

        // ── MOD-02 RoomAdvancedNote — CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO): AdvancedNote đếm RoomAdvancedNote.AdvancedNoteId (DC-12); chủ chức năng F-02-08 sinh sau. Bảng nối thuần KHÔNG HotelId, khoá chính ghép ⇒ repository thường ──
        services.AddRoutedRepository<IRoomAdvancedNoteRepository, RoomAdvancedNoteRepository>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-16 Danh mục kho (Warehouse; module #14) ── THEO KHÁCH SẠN (H1, A-84): repository kho ĐÃ đăng ký ở khối «TaxAndServiceCharge · Warehouse» phía trên (module Hotel #7, luật B2 — không đăng ký lại; giữ đường ghi hẹp H1b của K77) + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService).
        // KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) nên KHÔNG IImportService keyed. KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Đếm tham chiếu dùng lại IServiceRepository đã đăng ký ở khối MOD-02 phía trên (luật B2).
        services.AddRoleService<IWarehouseService, WarehouseService>(RepositoryRole.Operational);

        // ── MOD-12 StockCount · StockMovement · StockTransfer · MOD-08 TransactionItem — CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO): Warehouse đếm WarehouseId (DC-12; StockTransfer hai cột kho); chủ chức năng MOD-12 / MOD-08 sinh sau ──
        // Bốn bảng có HotelId ⇒ repository kế thừa HotelScopedRepository (mặc định đóng ghi hẹp khách sạn mới); KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IStockCountRepository, StockCountRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IStockMovementRepository, StockMovementRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IStockTransferRepository, StockTransferRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITransactionItemRepository, TransactionItemRepository>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-10 Dịch vụ (Service; module #15) · F-02-12 Gán dịch vụ cấu hình (HotelServiceBinding) ── THEO KHÁCH SẠN (H1, A-84): repository dịch vụ ĐÃ đăng ký ở khối «Product · Service» phía trên (luật B2 — không đăng ký lại; nay kế thừa HotelScopedRepository);
        // dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel. KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests).
        // HotelServiceBinding: khoá tổ hợp, repository + dịch vụ riêng. ProductsService · TimeSystem · Transaction · PartnerReceipt: CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO) để ĐẾM / đọc ngày.
        services.AddRoutedRepository<IHotelServiceBindingRepository, HotelServiceBindingRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IProductsServiceRepository, ProductsServiceRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITimeSystemRepository, TimeSystemRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITransactionRepository, TransactionRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IPartnerReceiptRepository, PartnerReceiptRepository>(RepositoryRole.Operational);
        services.AddRoleService<IServiceService, ServiceService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, ServiceImportService>("Service");   // Nhập Excel: khoá = tên controller, controller nhận bằng [FromKeyedServices("Service")]
        services.AddRoleService<IHotelServiceBindingService, HotelServiceBindingService>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-06 Khoá phòng (RoomBlock; module #12) + khoá hàng loạt (R-02-05-40) ── MỘT controller `RoomBlock` (A-91). THEO KHÁCH SẠN (H1, A-84): repository khoá phòng (IRoomBlockRepository) ĐÃ đăng ký ở khối Room (module #11, luật B2 — không đăng ký lại).
        // THÊM: CommandRequest (chống gửi trùng DC-08 — bảng nền tảng, entity THEO KHÁCH SẠN, khoá tổ hợp ⇒ HotelScopedRepository; KHÔNG AddOperationalCategoryCache — gate HotelScopeArchitectureTests) + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService).
        // GATE-08 (IRoomChangeGate.CheckBlockAsync) dùng bản mặc định ĐÃ TryAdd ở khối Room; EV-21 qua IEventPublisher (TryAdd ở cuối). KHÔNG Nhập Excel nên KHÔNG IImportService keyed.
        services.AddRoutedRepository<ICommandRequestRepository, CommandRequestRepository>(RepositoryRole.Operational);
        services.AddRoleService<IRoomBlockService, RoomBlockService>(RepositoryRole.Operational);

        // ── MOD-02 · F-02-13 Mức thuế phí (TaxAndServiceCharge; module #17) ── THEO KHÁCH SẠN (H1, A-84): repository ITaxAndServiceChargeRepository ĐÃ đăng ký ở khối Hotel (module #7, luật B2 — không đăng ký lại) + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); enum ETaxServiceChargeType vào categoryData nhờ [CategoryEnum] (registry tự dò). Đọc Hotel (hai cột mặc định) qua IHotelRepository ĐÃ đăng ký.
        services.AddRoleService<ITaxAndServiceChargeService, TaxAndServiceChargeService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, TaxAndServiceChargeImportService>("TaxAndServiceCharge");   // Nhập Excel: khoá = tên controller, controller nhận bằng [FromKeyedServices("TaxAndServiceCharge")]

        // ── MOD-10 · F-10-09 Danh mục ca (ShiftDefinition; module #25) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel; KHÔNG xoá, KHÔNG hàng loạt.
        // Shift: CHỈ model + repository CHỈ ĐỌC TỐI THIỂU để đếm UsedCount theo ShiftDefinitionId (luật B1–B2; module #26 sở hữu). CommandRequest dùng nguyên repository của #12 (chống gửi trùng qua lớp dùng chung CommandRequestGuard — tự dựng trong dịch vụ, KHÔNG đăng ký DI).
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IShiftDefinitionRepository, ShiftDefinitionRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftRepository, ShiftRepository>(RepositoryRole.Operational);
        services.AddRoleService<IShiftDefinitionService, ShiftDefinitionService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, ShiftDefinitionImportService>("ShiftDefinition");   // Nhập Excel: khoá = tên controller, controller nhận bằng [FromKeyedServices("ShiftDefinition")]

        // ── IHotelResolver THẬT (A-83; thay NotConfiguredHotelResolver mà AddHotelScope đăng ký bằng TryAdd — đăng ký SAU nên thắng) ── đọc Hotel.DepartmentMappingId bằng HotelLookupDbContext RIÊNG; cache theo đơn vị ≤ 5 phút (singleton), xoá bởi K77 / đổi Code.
        services.AddSingleton<HotelResolverCache>();
        services.AddSingleton<IHotelResolverCacheInvalidator>(sp => sp.GetRequiredService<HotelResolverCache>());
        services.AddScoped<IHotelResolver, HotelResolver>();

        // ── DC-12 (đếm tham chiếu khi Ngừng sử dụng khách sạn) — bộ đếm kết nối RIÊNG, danh sách 70 bảng ở HotelReferenceTables (QP-5 chờ dev) ──
        services.AddScoped<IHotelReferenceCounter>(sp => new HotelReferenceCounter(sp.GetRequiredService<IDbContextFactory<HotelLookupDbContext>>()));

        // ── H3 tối thiểu (D-04): IEventPublisher bản đầu CHỈ GHI LOG (chưa outbox — A-55 chờ lõi); TryAdd để bản outbox của lõi về sau đè được. EV-18 chưa có bên nhận (MOD-11 #24) ──
        services.TryAddScoped<IEventPublisher, LoggingEventPublisher>();

        // ── MOD-03 · F-03-01 Nhóm đối tác (PartnerGroup; module #18) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt;
        // ô lọc Khách sạn ĐỌC CHÉO CHỈ-ĐỌC qua ICrossHotelReadRepository<PartnerGroup> (đường tường minh của H1 — KHÔNG nới repository mặc định).
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Đếm tham chiếu dùng lại IReservationRepository / ITicketPrice*Repository / IHotelRepository đã đăng ký ở các khối phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IPartnerGroupRepository, PartnerGroupRepository>(RepositoryRole.Operational);
        services.AddRoleService<IPartnerGroupService, PartnerGroupService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, PartnerGroupImportService>("PartnerGroup");   // Nhập Excel (PRD §5.15): khoá = tên controller, controller nhận bằng [FromKeyedServices("PartnerGroup")]

        // ── MOD-03 Partner — CHỈ model + repository (luật B1–B2; KHÔNG controller / dịch vụ / DTO): PartnerGroup đếm Partner.PartnerGroupId (DC-12); chủ chức năng F-03-02 (module #19) sinh sau ──
        // Entity THEO KHÁCH SẠN ⇒ repository kế thừa HotelScopedRepository (mặc định đóng ghi hẹp khách sạn mới); KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IPartnerRepository, PartnerRepository>(RepositoryRole.Operational);

        return services;
    }

    /// <summary>
    /// Hàm làm gì: đăng ký ĐÓNG <see cref="ICategoryCacheService{T}"/> cho một entity danh mục của module trên database Operational. Tham số: <paramref name="services"/> — bộ đăng ký DI.
    /// Trả về: không. Tác dụng phụ: thêm <see cref="CategoryCacheService{T}"/> vai trò Operational vào DI.
    /// </summary>
    /// <typeparam name="TEntity">Entity danh mục có <c>[CategorySql]</c>.</typeparam>
    /// <param name="services">Bộ đăng ký DI.</param>
    private static void AddOperationalCategoryCache<TEntity>(IServiceCollection services) where TEntity : class, IAggregateRoot
        => services.AddRoleService<ICategoryCacheService<TEntity>, CategoryCacheService<TEntity>>(RepositoryRole.Operational);
}
