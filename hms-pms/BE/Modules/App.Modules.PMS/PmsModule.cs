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
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS;

/// <summary>
/// Module registrar — nghiệp vụ của phần mềm PMS (database vai trò Operational, ca B). Mỗi entity mới: thêm repository (<c>AddRoutedRepository</c>) + dịch vụ (<c>AddRoleService</c>, + cache danh mục nếu có) ở đây — xem <c>README.md</c>.
/// Hiện có: hợp đồng bắt buộc của lõi (<see cref="IDepartmentUsageChecker"/>) + MOD-01 · F-01-02 Hạng khách (<c>GuestClass</c>) + MOD-01 · F-01-03 Đơn vị tính (<c>MeasureUnit</c>, entity <c>Unit</c>)
/// + MOD-01 · F-01-04 Nguồn đặt phòng (<c>BookingStatus</c>, THEO KHÁCH SẠN — A-97; có Xuất / Nhập Excel + thao tác hàng loạt)
/// + MOD-01 · F-01-06 Loại khiếu nại (<c>ComplaintCategory</c>, THEO KHÁCH SẠN — A-97; cùng khuôn BookingStatus)
/// + MOD-01 · F-01-07 Hình thức thanh toán (<c>PaymentMethod</c>, entity <c>Payment</c>, THEO KHÁCH SẠN — A-97; cùng khuôn BookingStatus)
/// + MOD-02 · F-02-01 Khách sạn (<c>Hotel</c>, module #7: K77, <c>IHotelResolver</c> THẬT, đếm tham chiếu DC-12, H3 <c>IEventPublisher</c>; kèm model + repository <c>TaxAndServiceCharge</c> / <c>Warehouse</c> cho K77)
/// + MOD-02 · F-02-09 Loại dịch vụ (<c>ServiceType</c>, module #13: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel + hàng loạt; ba thuộc tính khoá khi đã có dịch vụ)
/// + MOD-02 · F-02-02 Khu vực (<c>Zone</c>, module #8: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel + hàng loạt; chặn đổi Loại khi còn phòng, chặn Ngừng sử dụng khi còn tầng / phòng đang Sử dụng; kèm model + repository <c>Floor</c> / <c>Room</c> chỉ để đếm)
/// + MOD-02 · F-02-03 Tầng (<c>Floor</c>, module #9: THEO KHÁCH SẠN — repository có phạm vi H1; KHÔNG Xuất / Nhập Excel; hàng loạt; khoá ngoại <c>ZoneId</c> bất biến, chặn thêm / bật lại dưới khu vực Ngừng sử dụng, chặn Ngừng sử dụng khi còn phòng đang Sử dụng, chặn xoá khi còn phòng; hàm đọc <c>CountByFloorAsync</c> thêm vào repository <c>Room</c>)
/// + MOD-02 · F-02-04 Loại phòng (<c>RoomType</c>, module #10: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel + hàng loạt; chặn Ngừng sử dụng khi còn phòng đang Sử dụng, chặn xoá khi còn tham chiếu ở 8 cột của 7 bảng; kèm model + repository <c>ReservationRoom</c> / <c>RoomMoveHistory</c> / <c>TicketPriceForDay</c> / <c>TicketPriceForHour</c> / <c>TicketPriceEALCheckIn</c> / <c>NightAuditAvailability</c> chỉ để đếm)
/// + MOD-01 · F-01-05 Ghi chú nâng cao (<c>AdvancedNote</c>, module #4: THEO KHÁCH SẠN — A-97; hàng loạt, KHÔNG Xuất / Nhập Excel; kèm model + repository <c>RoomAdvancedNote</c> chỉ để đếm)
/// + MOD-02 · F-02-16 Danh mục kho (<c>Warehouse</c>, module #14: THEO KHÁCH SẠN — repository có phạm vi H1; KHÔNG Xuất / Nhập Excel; hàng loạt; Kho chính <c>KHO_CHINH</c> khoá Mã / không ngừng / không xoá, chặn Ngừng sử dụng khi là kho xuất của dịch vụ đang Sử dụng, chặn xoá khi còn tham chiếu ở 5 bảng; kèm model + repository <c>StockCount</c> / <c>StockMovement</c> / <c>StockTransfer</c> / <c>TransactionItem</c> chỉ để đếm)
/// + MOD-10 · F-10-09 Danh mục ca (<c>ShiftDefinition</c>, module #25: THEO KHÁCH SẠN — repository có phạm vi H1; Xuất / Nhập Excel; KHÔNG xoá / hàng loạt; chống gửi trùng <c>RequestId</c> qua lớp dùng chung <c>CommandRequestGuard</c>, khoá lạc quan <c>ExpectedUpdatedDate</c>, xác nhận <c>ConfirmUsed</c>; kèm model + repository chỉ đọc <c>Shift</c> để đếm <c>UsedCount</c>)
/// + MOD-11 · F-11-01 Ngày hệ thống (<c>NightAudit</c>, module #24 đợt 1: bên nhận EV-18 tạo <c>TimeSystem</c>, VW-01 <c>ITimeSystemView</c>, một endpoint đọc; F-11-02…06 HOÃN).
/// + MOD-03 · F-03-03 / F-03-04 Khách hàng (<c>Customer</c>, module #20: THEO KHÁCH SẠN, dữ liệu cá nhân; Xuất (quyền riêng) / Nhập Excel; đọc chéo chỉ đọc; CMD-04 / CMD-09, VW-09 / VW-18; tạo đối tác từ khách).
/// + MOD-02 · F-02-10 Dịch vụ (<c>Service</c>, module #15) · F-02-11 Sản phẩm (<c>Product</c>, module #16): THEO KHÁCH SẠN, có dịch vụ / controller riêng (xem hai khối đăng ký phía dưới)
/// + mô hình chỉ đọc <c>Reservation</c> (MOD-06), <c>Complaint</c> (MOD-13) — luật B1–B2.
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

        // ── Registry danh mục (1 / module): tự dò [CategorySql] + [CategoryEnum] trong namespace Domain → categoryData. Từ A-97 KHÔNG còn entity [CategorySql] (sáu danh mục MOD-01 theo khách sạn) — registry vẫn nạp các enum ──
        services.AddScoped<IModuleCategoryRegistry, PmsCategoryRegistry>();

        // ── MOD-01 · F-01-02 Hạng khách (GuestClass) ── THEO KHÁCH SẠN (A-97): repository có phạm vi gắn route + dịch vụ nhận ILogService / ITransactionExecutor của Operational.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); ô chọn ở module khác nạp qua API có phạm vi.
        services.AddRoutedRepository<IGuestClassRepository, GuestClassRepository>(RepositoryRole.Operational);
        services.AddRoleService<IGuestClassService, GuestClassService>(RepositoryRole.Operational);

        // ── MOD-03 Khách hàng (Customer) — repository của bảng khách (module #20 Customer sở hữu, dịch vụ ở khối cuối); GuestClass dùng lại để đếm Customer.GuestClassId trong khách sạn (A-97) ──
        services.AddRoutedRepository<ICustomerRepository, CustomerRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-03 Đơn vị tính (MeasureUnit; entity gốc Unit) ── THEO KHÁCH SẠN (A-97): repository có phạm vi gắn route + dịch vụ nhận ILogService / ITransactionExecutor của Operational.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); ô chọn ở module Sản phẩm / Dịch vụ nạp qua API có phạm vi (SearchUnits).
        services.AddRoutedRepository<IUnitRepository, UnitRepository>(RepositoryRole.Operational);
        services.AddRoleService<IUnitService, UnitService>(RepositoryRole.Operational);

        // ── MOD-02 Sản phẩm (Product) · Dịch vụ (Service) — repository đăng ký ở đây (MeasureUnit đếm Product.UnitId / Service.UnitId — DC-12); dịch vụ nghiệp vụ / nhập Excel đăng ký ở khối module #15 / #16 phía dưới ──
        services.AddRoutedRepository<IProductRepository, ProductRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IServiceRepository, ServiceRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-04 Nguồn đặt phòng (BookingStatus) ── THEO KHÁCH SẠN (A-97): repository có phạm vi gắn route + dịch vụ (nhận IBatchActionExecutor) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); ô chọn ở module Đặt phòng nạp qua API có phạm vi.
        services.AddRoutedRepository<IBookingStatusRepository, BookingStatusRepository>(RepositoryRole.Operational);
        services.AddRoleService<IBookingStatusService, BookingStatusService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, BookingStatusImportService>("BookingStatus");   // Nhập Excel (R-01-04-19): khoá = tên controller, controller nhận bằng [FromKeyedServices("BookingStatus")]

        // ── MOD-06 Đơn đặt phòng (Reservation) — CHỈ model + repository (luật B1–B2): BookingStatus đếm Reservation.BookingStatusId trong khách sạn (DC-12, A-97 — lọc HotelId tường minh); dịch vụ / controller do module Đặt phòng sinh sau ──
        services.AddRoutedRepository<IReservationRepository, ReservationRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-06 Loại khiếu nại (ComplaintCategory) ── THEO KHÁCH SẠN (A-97): repository có phạm vi gắn route + dịch vụ (nhận IBatchActionExecutor) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); ô chọn ở module Khiếu nại nạp qua API có phạm vi.
        services.AddRoutedRepository<IComplaintCategoryRepository, ComplaintCategoryRepository>(RepositoryRole.Operational);
        services.AddRoleService<IComplaintCategoryService, ComplaintCategoryService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, ComplaintCategoryImportService>("ComplaintCategory");   // Nhập Excel (R-01-06-17): khoá = tên controller, controller nhận bằng [FromKeyedServices("ComplaintCategory")]

        // ── MOD-13 Khiếu nại (Complaint) — CHỈ model + repository (luật B1–B2): ComplaintCategory đếm Complaint.ComplaintCategoryId trong khách sạn (DC-12, A-97 — lọc HotelId tường minh); dịch vụ / controller do module Khiếu nại và đền bù sinh sau ──
        services.AddRoutedRepository<IComplaintRepository, ComplaintRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-07 Hình thức thanh toán (PaymentMethod; entity gốc Payment — D-02) ── THEO KHÁCH SẠN (A-97): repository có phạm vi gắn route + dịch vụ (nhận IBatchActionExecutor) + Xuất / Nhập Excel + thao tác hàng loạt.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); ô chọn ở module Đặt phòng nạp qua API có phạm vi.
        // Đếm tham chiếu Reservation.PaymentId (lọc HotelId tường minh) dùng lại IReservationRepository đã đăng ký ở khối MOD-06 phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IPaymentRepository, PaymentRepository>(RepositoryRole.Operational);
        services.AddRoleService<IPaymentService, PaymentService>(RepositoryRole.Operational);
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

        // ── MOD-01 · F-01-05 Ghi chú nâng cao (AdvancedNote; module #4) ── THEO KHÁCH SẠN (A-97): repository có phạm vi gắn route + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22).
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests); ô chọn ở module Phòng nạp qua API có phạm vi. Enum EAdvancedNoteType vẫn vào categoryData nhờ [CategoryEnum] (registry tự dò).
        services.AddRoutedRepository<IAdvancedNoteRepository, AdvancedNoteRepository>(RepositoryRole.Operational);
        services.AddRoleService<IAdvancedNoteService, AdvancedNoteService>(RepositoryRole.Operational);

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

        // ── DC-12 (đếm tham chiếu khi Ngừng sử dụng khách sạn) — bộ đếm kết nối RIÊNG, danh sách bảng ở HotelReferenceTables (QP-5 chờ dev) ──
        services.AddScoped<IHotelReferenceCounter>(sp => new HotelReferenceCounter(sp.GetRequiredService<IDbContextFactory<HotelLookupDbContext>>()));

        // ── H3 (D-04; dev chốt 2026-11-26): IEventPublisher gọi ĐỒNG BỘ mọi IEventHandler<T> đã đăng ký, trong scope / giao dịch của nơi phát (chưa outbox — A-55 chờ lõi); TryAdd để bản outbox của lõi về sau đè được. Scoped — bên nhận dùng chung DbContext của request.
        services.TryAddScoped<IEventPublisher, InProcessEventPublisher>();

        // ── MOD-11 · F-11-01 Ngày hệ thống (NightAudit; module #24, đợt 1) ── bên nhận EV-18 (tạo TimeSystem, H1b) + VW-01 (ITimeSystemView) + dịch vụ CHỈ ĐỌC (không ILogService / ITransactionExecutor ⇒ AddScoped). Repository ITimeSystemRepository ĐÃ đăng ký ở khối Service (luật B2).
        services.AddScoped<IEventHandler<HotelCreatedEvent>, NightAuditHotelCreatedHandler>();
        // ── A-107 · bên nhận EV-18 thứ hai: nạp BỘ DANH MỤC + CẤU HÌNH CHUẨN (HotelStandardCatalog) cho khách sạn MỚI — ĐỒNG BỘ trong giao dịch K77, ghi bằng đường H1b theo cặp (gate HotelScopeArchitectureTests); repository của các bảng đích đã đăng ký ở các khối module tương ứng (luật B2).
        services.AddScoped<IEventHandler<HotelCreatedEvent>, HotelDefaultsHotelCreatedHandler>();
        services.AddScoped<ITimeSystemView, TimeSystemView>();
        services.AddScoped<INightAuditService, NightAuditService>();

        // ── MOD-03 · F-03-01 Nhóm đối tác (PartnerGroup; module #18) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt;
        // ô lọc Khách sạn ĐỌC CHÉO CHỈ-ĐỌC qua ICrossHotelReadRepository<PartnerGroup> (đường tường minh của H1 — KHÔNG nới repository mặc định).
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Đếm tham chiếu dùng lại IReservationRepository / ITicketPrice*Repository / IHotelRepository đã đăng ký ở các khối phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IPartnerGroupRepository, PartnerGroupRepository>(RepositoryRole.Operational);
        services.AddRoleService<IPartnerGroupService, PartnerGroupService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, PartnerGroupImportService>("PartnerGroup");   // Nhập Excel (PRD §5.15): khoá = tên controller, controller nhận bằng [FromKeyedServices("PartnerGroup")]

        // ── MOD-03 Partner — repository của bảng đối tác (module #19 Partner sở hữu, dịch vụ ở khối ngay dưới); PartnerGroup (#18) dùng lại để đếm Partner.PartnerGroupId (DC-12) ──
        // Entity THEO KHÁCH SẠN ⇒ repository kế thừa HotelScopedRepository (mặc định đóng ghi hẹp khách sạn mới); KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IPartnerRepository, PartnerRepository>(RepositoryRole.Operational);

        // ── MOD-03 · F-03-02 Đối tác (Partner; module #19) ── dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + hàng loạt; ô lọc Khách sạn đọc chéo CHỈ-ĐỌC qua ICrossHotelReadRepository<Partner>.
        // IPartnerDirectory = hợp đồng VW-09 phần đối tác cho module khác (CHỈ ĐỌC, R-03-02-25/26). Repository đối tác đã đăng ký ở dòng trên; nhóm / đơn / phiếu thu / khách sạn dùng lại đăng ký sẵn (luật B2). KHÔNG cache danh mục (A-84).
        services.AddRoleService<IPartnerService, PartnerService>(RepositoryRole.Operational);
        services.AddRoleService<IPartnerDirectory, PartnerDirectory>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, PartnerImportService>("Partner");   // Nhập Excel (R-03-02-34): khoá = tên controller

        // ── MOD-02 · F-02-11 Sản phẩm (Product; module #16) ── THEO KHÁCH SẠN (H1, A-84): repository sản phẩm ĐÃ đăng ký ở khối «Product · Service» (nay HotelScopedRepository), bảng nối / dịch vụ / đơn vị / kho / ba bảng đếm đã đăng ký ở các khối phía trên (luật B2 — không đăng ký lại).
        // StockCountLine: CHỈ model + repository CHỈ ĐỌC để đếm ProductId (luật B1–B2; MOD-12 sở hữu). Dịch vụ nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService + Xuất / Nhập Excel. KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IStockCountLineRepository, StockCountLineRepository>(RepositoryRole.Operational);
        services.AddRoleService<IProductService, ProductService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, ProductImportService>("Product");   // Nhập Excel (R-02-11-26): khoá = tên controller, controller nhận bằng [FromKeyedServices("Product")]

        // ── MOD-03 · F-03-03 / F-03-04 Khách hàng (Customer; module #20) ── THEO KHÁCH SẠN (H1, A-84), dữ liệu cá nhân. Repository khách đã đăng ký ở khối trên; thêm đồng ý + hai bảng chi-doc đếm tham chiếu DC-12 (luật B1–B2).
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Dịch vụ có nhật ký / giao dịch ⇒ AddRoleService.
        services.AddRoutedRepository<ICustomerChannelConsentRepository, CustomerChannelConsentRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IReservationRoomCustomerRepository, ReservationRoomCustomerRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<INotificationLogRepository, NotificationLogRepository>(RepositoryRole.Operational);
        services.AddScoped<CustomerInputValidator>();
        services.AddScoped<CustomerReferenceCounter>();
        services.AddRoleService<ICustomerCommands, CustomerCommands>(RepositoryRole.Operational);      // CMD-04 / CMD-09 cho module khác (không endpoint)
        services.AddRoleService<ICustomerDirectory, CustomerDirectory>(RepositoryRole.Operational);    // VW-09 / VW-18 (CHỈ ĐỌC)
        services.AddRoleService<ICustomerExportSource, CustomerExportSource>(RepositoryRole.Operational);
        AddCustomerPartnerGateway(services);
        services.AddRoleService<ICustomerService, CustomerService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, CustomerImportService>("Customer");   // Nhập Excel (R-03-03-63): khoá = tên controller

        // ── MOD-04 · F-04-01 Giá theo ngày (TicketPriceForDay; module #21) ── THEO KHÁCH SẠN (H1, A-84): repository ITicketPriceForDayRepository ĐÃ đăng ký ở khối «chỉ model + repository» phía trên (luật B2 — không đăng ký lại); loại phòng / nhóm đối tác dùng lại đăng ký sẵn.
        // Dịch vụ có nhật ký + giao dịch ⇒ AddRoleService; IDayPriceLookup = VW-08 phần giá ngày (dịch vụ NỘI BỘ, không controller, CHỈ ĐỌC — A-98); bộ đếm tham chiếu DC-12 mặc định trả 0, TryAdd để module giữ khoá ngoại về sau đè. KHÔNG Xuất / Nhập Excel; KHÔNG AddOperationalCategoryCache.
        services.AddRoleService<ITicketPriceForDayService, TicketPriceForDayService>(RepositoryRole.Operational);
        services.AddScoped<IDayPriceLookup, DayPriceLookup>();
        services.TryAddScoped<IDayPriceReferenceCounter, NoDayPriceReferenceCounter>();

        // ── MOD-04 · F-04-03 Phụ phí đến sớm và về muộn (TicketPriceEarlyLate; module #23) ── THEO KHÁCH SẠN (H1, A-84): repository ITicketPriceEALCheckInRepository ĐÃ đăng ký ở khối «chỉ model + repository» (B2 — không đăng ký lại).
        // THÊM: repository mốc TicketPriceEALCheckInItem (không HotelId ⇒ repository thường) và TicketPriceHourSetting (bảng của #22 — CHỈ model + repository, #22 dùng lại, KHÔNG đăng ký lần hai). IEarlyLatePriceLookup = phần phụ phí của VW-08 (dịch vụ NỘI BỘ, không controller, CHỈ ĐỌC — A-98);
        // bộ đếm tham chiếu DC-12 mặc định trả rỗng, TryAdd để module giữ khoá ngoại về sau đè. KHÔNG Xuất / Nhập Excel; KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<ITicketPriceEALCheckInItemRepository, TicketPriceEALCheckInItemRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<ITicketPriceHourSettingRepository, TicketPriceHourSettingRepository>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceEALCheckInService, TicketPriceEALCheckInService>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceEALCheckInItemService, TicketPriceEALCheckInItemService>(RepositoryRole.Operational);
        services.AddRoleService<IEarlyLatePriceLookup, EarlyLatePriceLookup>(RepositoryRole.Operational);
        services.TryAddScoped<ITicketPriceEALReferenceCounter, NoTicketPriceEALReferenceCounter>();

        // ── MOD-04 · F-04-02 Giá theo giờ (TicketPriceForHour; module #22) ── THEO KHÁCH SẠN (H1, A-84): repository ITicketPriceForHourRepository ĐÃ đăng ký ở khối «chỉ model + repository» và ITicketPriceHourSettingRepository ĐÃ đăng ký ở khối #23 (luật B2 — không đăng ký lại).
        // THÊM: repository mốc TicketPriceForHourItem (không HotelId ⇒ repository thường). IHourPriceLookup = phần giá giờ của VW-08 (dịch vụ NỘI BỘ, không controller, CHỈ ĐỌC — A-98; đọc giá ngày qua repository của #21, không phụ thuộc dịch vụ của #21);
        // bộ đếm tham chiếu DC-12 mặc định trả rỗng, TryAdd để module giữ khoá ngoại về sau đè. KHÔNG Xuất / Nhập Excel; KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<ITicketPriceForHourItemRepository, TicketPriceForHourItemRepository>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceForHourService, TicketPriceForHourService>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceForHourItemService, TicketPriceForHourItemService>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceHourSettingService, TicketPriceHourSettingService>(RepositoryRole.Operational);
        services.AddRoleService<IHourPriceLookup, HourPriceLookup>(RepositoryRole.Operational);
        services.TryAddScoped<ITicketPriceForHourReferenceCounter, NoTicketPriceForHourReferenceCounter>();

        // ── MOD-07 · F-07-05 Hạn khai báo và thời hạn lưu (DeclarationSetting; module #36) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository (MỘT hàng mỗi khách sạn) + dịch vụ (nhận ITransactionExecutor ⇒ AddRoleService).
        // Dùng lại đăng ký sẵn (luật B2): IStayDeclarationRepository (#11, thêm hàm đếm khách), IHotelRepository, ICommandRequestRepository (#12), INationalityRepository của lõi (chỉ đọc). KHÔNG Nhập / Xuất Excel; KHÔNG AddOperationalCategoryCache (cache lõi theo TÊN KIỂU — gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IStayDeclarationSettingRepository, StayDeclarationSettingRepository>(RepositoryRole.Operational);
        services.AddRoleService<IDeclarationSettingService, DeclarationSettingService>(RepositoryRole.Operational);

        // ── MOD-12 · F-12-07 Chuyển kho (StockTransfer; module #40) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IStockTransferRepository / IStockMovementRepository (#14), IProductRepository, IWarehouseRepository,
        // IUnitRepository, IHotelRepository, ICommandRequestRepository (#12), IEventPublisher (H3), ITimeSystemView (VW-01). THÊM: khoá hàng TX-28 = CÙNG thể hiện StockTransferRepository (một DbContext / giao dịch của dịch vụ).
        // Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG Excel / hàng loạt nên KHÔNG IImportService; KHÔNG AddOperationalCategoryCache (gate HotelScopeArchitectureTests).
        services.AddScoped<IStockTransferRowLock>(sp => (IStockTransferRowLock)sp.GetRequiredService<IStockTransferRepository>());
        services.AddRoleService<IStockTransferService, StockTransferService>(RepositoryRole.Operational);

        // ── MOD-10 · F-10-01…06 Ca làm việc (Shift; module #26, ĐỢT 1 — F-10-07 hoãn) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IShiftRepository (#25, thêm khoá hàng TX-14), ITransactionRepository, IShiftDefinitionRepository, IHotelRepository, ICommandRequestRepository, IEventPublisher.
        // THÊM: 5 repository (ShiftOpeningEdit / ShiftCloseRequest / ShiftSetting / ShiftDayCut / ShiftCashMovement — hai bảng cuối CHỈ model + repository), khoá hàng TX-14 = CÙNG thể hiện ShiftRepository, cổng đọc tiền mặt ITransactionCashReader (#31 sẽ thay) và dịch vụ (nhận ILogService / ITransactionExecutor ⇒ AddRoleService).
        // KHÔNG Excel / hàng loạt nên KHÔNG IImportService; KHÔNG AddOperationalCategoryCache (gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IShiftOpeningEditRepository, ShiftOpeningEditRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftCloseRequestRepository, ShiftCloseRequestRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftSettingRepository, ShiftSettingRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftDayCutRepository, ShiftDayCutRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftCashMovementRepository, ShiftCashMovementRepository>(RepositoryRole.Operational);
        services.AddScoped<IShiftRowLock>(sp => (IShiftRowLock)sp.GetRequiredService<IShiftRepository>());
        services.AddScoped<ITransactionCashReader, TransactionCashReader>();
        services.AddRoleService<IShiftService, ShiftService>(RepositoryRole.Operational);

        // ── MOD-08 · F-08-01, 02, 03, 04, 10 Folio / sổ giao dịch (Folio; module #31, ĐỢT 1 — A-110; F-08-05…09, 11 hoãn) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): ITransactionRepository (#15 / #26, thêm hàm tổng theo bill + khoá hàng TX-05 / TX-07),
        // ITransactionItemRepository, IReservation* / IRoom / IService / IServiceType / IHotelServiceBinding / IProduct / IProductsService / IWarehouse / IPartner / IShift / IHotel / ICommandRequest, ITimeSystemView (VW-01).
        // THÊM: hai repository (FolioSetting / FolioPageInfo), khoá hàng = CÙNG thể hiện TransactionRepository (một DbContext / giao dịch của dịch vụ) và dịch vụ (nhận ILogService / ITransactionExecutor ⇒ AddRoleService).
        // KHÔNG Excel / hàng loạt nên KHÔNG IImportService; KHÔNG AddOperationalCategoryCache (gate HotelScopeArchitectureTests); KHÔNG phát EV-05 / EV-06 / EV-26 (A-110 mục 4).
        services.AddRoutedRepository<IFolioSettingRepository, FolioSettingRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IFolioPageInfoRepository, FolioPageInfoRepository>(RepositoryRole.Operational);
        services.AddScoped<IFolioRowLock>(sp => (IFolioRowLock)sp.GetRequiredService<ITransactionRepository>());
        services.AddRoleService<IFolioService, FolioService>(RepositoryRole.Operational);
        // ĐỢT 2 (A-111): VW-06 / VW-22 (IFolioBalanceView) và kiểm GATE-03 / GATE-04 (IFolioCheckoutGate) công bố cho module khác DƯỚI DẠNG DỊCH VỤ TRONG TIẾN TRÌNH (CHỈ ĐỌC — không khoá, không nhật ký; KHÔNG ILogService / ITransactionExecutor ⇒ AddScoped). Reservation #28 đợt 3 sẽ gọi; ĐỢT 2 KHÔNG sửa Reservation.
        services.AddScoped<IFolioBalanceView, FolioBalanceView>();
        services.AddScoped<IFolioCheckoutGate, FolioCheckoutGate>();

        // ── MOD-06 Đặt phòng (Reservation; module #28, ĐỢT 1: F-06-01, 02, 03, 05, 09) ── THEO KHÁCH SẠN (H1, A-84). Reservation CHUYỂN sang IHotelScoped (repository HotelScopedRepository, đã đăng ký ở khối MOD-06 phía trên).
        // Dùng lại đăng ký sẵn (luật B2): IReservation* / IPartner* / IRoom* / IZone / IFloor / IRoomConnection / IPayment / IBookingStatus / IGuestClass / IHotel / IHotelServiceBinding / ICommandRequest / IRoomBlock, ITimeSystemView (VW-01),
        // IDayPriceLookup / IHourPriceLookup (VW-08), ICustomerDirectory / ICustomerCommands (VW-09, CMD-04, CMD-09), IEventPublisher (H3). THÊM: khoá hàng TX-01/02/03/10 và bộ cấp BookingReference = CÙNG thể hiện ReservationRepository
        // (một DbContext / giao dịch của dịch vụ); IReservationAvailability (VW-02). Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG AddOperationalCategoryCache.
        services.AddScoped<IReservationRowLock>(sp => (IReservationRowLock)sp.GetRequiredService<IReservationRepository>());
        services.AddScoped<IBookingReferenceSequence>(sp => (IBookingReferenceSequence)sp.GetRequiredService<IReservationRepository>());
        services.AddScoped<IReservationAvailability, ReservationAvailability>();
        services.AddRoleService<IReservationService, ReservationService>(RepositoryRole.Operational);

        // ── MOD-09 · F-09-04 / F-09-05 Cấu hình hoá đơn điện tử và Ánh xạ mức thuế (EInvoiceProvider; module #33) ── THEO KHÁCH SẠN (H1, A-84): năm repository kế thừa HotelScopedRepository; EInvoice CHỈ ĐỌC (module hoá đơn dùng nguyên, luật B1–B2).
        // Dùng lại đăng ký sẵn: ITransactionRepository (#15, thêm hàm đếm theo mức thuế), IHotelRepository, ICommandRequestRepository (#12). Khoá nhà cung cấp mã hoá bằng cột mã hoá của lõi (IColumnEncryptor do PlatformModule trong AddCoreModules đăng ký).
        // Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG Excel / hàng loạt; KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<IEInvoiceProviderConfigRepository, EInvoiceProviderConfigRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceProviderConfigValueRepository, EInvoiceProviderConfigValueRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceSettingRepository, EInvoiceSettingRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceTaxRateMapRepository, EInvoiceTaxRateMapRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceRepository, EInvoiceRepository>(RepositoryRole.Operational);
        services.AddRoleService<IEInvoiceProviderService, EInvoiceProviderService>(RepositoryRole.Operational);
        services.AddRoleService<IEInvoiceTaxRateMapService, EInvoiceTaxRateMapService>(RepositoryRole.Operational);

        // ── MOD-14 · F-14-01 Mẫu thông báo (NotificationTemplate; module #42) ── THEO KHÁCH SẠN (H1, A-84): bảng chi-doc NotificationRule (đếm quy tắc trỏ tới mẫu — DC-12, luật B1–B2; #43 dùng lại, không đăng ký lại); NotificationLog đã đăng ký ở khối Khách hàng.
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<INotificationRuleRepository, NotificationRuleRepository>(RepositoryRole.Operational);
        // Mẫu thông báo: repository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + thao tác hàng loạt; KHÔNG Xuất / Nhập Excel (R-14-01-34). Enum ENotificationTriggerCode vào categoryData nhờ [CategoryEnum].
        services.AddRoutedRepository<INotificationTemplateRepository, NotificationTemplateRepository>(RepositoryRole.Operational);
        services.AddRoleService<INotificationTemplateService, NotificationTemplateService>(RepositoryRole.Operational);

        // ── MOD-14 · F-14-03 Tham số gửi thông báo của khách sạn (NotificationSetting; module #44) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository (MỘT hàng mỗi khách sạn) + dịch vụ (nhận ITransactionExecutor ⇒ AddRoleService).
        // Dùng lại đăng ký sẵn (luật B2): INotificationRuleRepository (#42), INotificationLogRepository (#20), IHotelRepository — CHỈ ĐỌC. Nhà cung cấp gửi tin dùng của lõi (A-101). KHÔNG Excel / hàng loạt; KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<INotificationHotelSettingRepository, NotificationHotelSettingRepository>(RepositoryRole.Operational);
        services.AddRoleService<INotificationSettingService, NotificationSettingService>(RepositoryRole.Operational);

        // ── MOD-14 · F-14-02 Quy tắc thông báo (NotificationRule; module #43, đợt 1) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): INotificationRuleRepository + INotificationTemplateRepository (#42), INotificationHotelSettingRepository (#44), IHotelRepository.
        // Dịch vụ nhận ILogService / ITransactionExecutor / IBatchActionExecutor ⇒ AddRoleService. KHÔNG Xuất / Nhập Excel (R-14-02-73); KHÔNG AddOperationalCategoryCache.
        services.AddRoleService<INotificationRuleService, NotificationRuleService>(RepositoryRole.Operational);

        return services;
    }

    /// <summary>
    /// Cửa «Tạo đối tác từ khách này»: dựng <see cref="PartnerService"/> trên CÙNG repository / giao dịch / bộ chạy lô của database Operational (đăng ký thường của đối tác giữ nguyên) nhưng bọc bộ ghi nhật ký bằng <see cref="CustomerPartnerLogService"/>:
    /// dòng nhật ký gắn đối tượng <c>Partner</c> và chỉ còn «Tên trường: đã đổi», không giá trị (R-03-03-58, dev chốt 2026-11-26).
    /// </summary>
    /// <param name="services">Bộ đăng ký DI.</param>
    private static void AddCustomerPartnerGateway(IServiceCollection services)
        => services.AddScoped<ICustomerPartnerGateway>(provider => new CustomerPartnerGateway(
            provider.GetRequiredKeyedService<ILogService>(RepositoryRole.Operational),
            log => ActivatorUtilities.CreateInstance<PartnerService>(
                provider,
                log,
                provider.GetRequiredKeyedService<ITransactionExecutor>(RepositoryRole.Operational),
                provider.GetRequiredKeyedService<IBatchActionExecutor>(RepositoryRole.Operational))));

    /// <summary>
    /// Hàm làm gì: đăng ký ĐÓNG <see cref="ICategoryCacheService{T}"/> cho một entity danh mục DÙNG CHUNG của module trên database Operational. Tham số: <paramref name="services"/> — bộ đăng ký DI.
    /// Trả về: không. Tác dụng phụ: thêm <see cref="CategoryCacheService{T}"/> vai trò Operational vào DI.
    /// <para>Từ A-97 module KHÔNG còn danh mục dùng chung nên chưa nơi nào gọi; giữ làm đường đăng ký cho danh mục dùng chung thêm sau (gate <c>CatalogMutationCacheContractTests</c>). Entity theo khách sạn KHÔNG được gọi (gate <c>HotelScopeArchitectureTests</c>).</para>
    /// </summary>
    /// <typeparam name="TEntity">Entity danh mục có <c>[CategorySql]</c>.</typeparam>
    /// <param name="services">Bộ đăng ký DI.</param>
    private static void AddOperationalCategoryCache<TEntity>(IServiceCollection services) where TEntity : class, IAggregateRoot
        => services.AddRoleService<ICategoryCacheService<TEntity>, CategoryCacheService<TEntity>>(RepositoryRole.Operational);
}
