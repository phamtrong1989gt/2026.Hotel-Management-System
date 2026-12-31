using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelLink;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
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
/// + MOD-11 · F-11-01 Ngày hệ thống (<c>NightAudit</c>, module #24 đợt 1: bên nhận EV-18 tạo <c>TimeSystem</c>, VW-01 <c>ITimeSystemView</c>, một endpoint đọc; đợt 2 A-114: F-11-02 Đóng ngày · F-11-03 Mở lại ngày · F-11-04 Nhật ký — GATE-05 / GATE-06 bằng INightAuditCheck; F-11-05 / 06 HOÃN).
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
        services.AddScoped<PTCore.Application.IWorkItemProvider, PmsWorkItemProvider>();   // A-237 · K4-2: dải «Việc cần làm» ở trang đầu
        services.AddHostedService<SchemaScriptStartupCheck>();   // A-237 · K5-5: CSDL thiếu script ⇒ Production không khởi động. Đăng ký ĐẦU để chạy trước các việc nền khác.
        services.AddScoped<IDepartmentUsageChecker, PmsDepartmentUsage>();
        services.AddScoped<IPmsReportPrinter, PmsReportPrinter>();   // in PDF qua Report Service; bộ gọi đăng ký ở host (AddReportingModule)
        services.AddScoped<IPmsReportLogo, PmsReportLogo>();   // logo khách sạn đang chọn (Hotel.LogoImage) cho đầu trang báo cáo in — chỉ PmsReportHeaderProvider gọi (F-02-01 R-02-01-9, A-226)
        services.AddScoped<IPmsReportHeader, PmsReportHeaderProvider>();   // MỘT cửa đầu trang in (tên · địa chỉ · MST · điện thoại · email · tên công ty · logo của khách sạn đang chọn, A-226): PmsReportPrinter và PmsReportSource thay đầu trang chứng từ qua đây; host đăng ký cùng lớp cho IReportHeaderProvider (báo cáo tự tạo)
        services.AddPmsReportSources();   // báo cáo có sẵn hiện ở module «Báo cáo» (host bật bằng AddReportCenterModule)
        services.AddPmsReportPrintSlots();   // mẫu in + vị trí in cho màn «Thiết kế mẫu» (host bật bằng AddReportCenterModule); nút in chưa khai vẫn in mẫu gốc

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
        // ── MOD-13 · F-13-01…04 Khiếu nại và đền bù (Complaint; module #41, A-116) ── THEO KHÁCH SẠN (H1, A-84): repository trên nay có phạm vi; khoá hàng = CÙNG thể hiện ComplaintRepository (một DbContext / giao dịch);
        // dịch vụ ghi đền bù QUA IFolioCompensationPoster, đọc giao dịch QUA IFolioTransactionView (đăng ký ở khối Folio) — KHÔNG đọc / ghi thẳng Transaction.
        services.AddScoped<IComplaintRowLock>(sp => (IComplaintRowLock)sp.GetRequiredService<IComplaintRepository>());
        services.AddRoleService<IComplaintService, ComplaintService>(RepositoryRole.Operational);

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
        // GATE-08 = IRoomChangeGate (A-90 mục 4): từ 2026-12-09 đăng ký bản THẬT ReservationRoomChangeGate (đọc phòng-đơn, R-06-03-18); bản «cho qua» AllowAllRoomChangeGate giữ lại cho test. EV-31 phát qua IEventPublisher (H3; hiện ghi log, outbox chờ A-55).
        services.AddRoutedRepository<IRoomConnectionRepository, RoomConnectionRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IReservationRoomPriceRepository, ReservationRoomPriceRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IRoomBlockRepository, RoomBlockRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IStayDeclarationRepository, StayDeclarationRepository>(RepositoryRole.Operational);
        services.AddScoped<IRoomReferenceCounter, RoomReferenceCounter>();
        services.AddScoped<IRoomChangeGate, ReservationRoomChangeGate>();   // bản THẬT của MOD-06 (R-06-03-18, dev 2026-12-09 «toàn vẹn danh mục»); AllowAllRoomChangeGate chỉ còn dùng trong test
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
        // GATE-08 (IRoomChangeGate.CheckBlockAsync) dùng bản THẬT ReservationRoomChangeGate ĐÃ đăng ký ở khối Room; EV-21 qua IEventPublisher (TryAdd ở cuối). KHÔNG Nhập Excel nên KHÔNG IImportService keyed.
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
        services.AddHostedService<NightAuditClockZoneCheck>();   // R-11-01-14 (A-233): múi giờ máy khác UTC+7 ⇒ cảnh báo cấu hình lúc khởi động
        // ── MOD-11 đợt 2 (A-114) · F-11-02 Đóng ngày · F-11-03 Mở lại ngày · F-11-04 Nhật ký ── dịch vụ nay GHI (ILogService / ITransactionExecutor ⇒ AddRoleService); NightAuditLog THEO KHÁCH SẠN (HotelScopedRepository);
        // khoá TX-08 = CÙNG thể hiện TimeSystemRepository (một DbContext / giao dịch, mẫu IShiftRowLock); chủ cổng GATE-05 / GATE-06 + bản lưu tạm (IDistributedCache của lõi, 60 phút trượt).
        // Kiểm do module CHỦ dữ liệu cài (tệp mới trong module đó) và đăng ký INightAuditCheck: MOD-06 NA-02 / 03 / 04 + GATE-06, MOD-08 NA-06 / 07 / 34 + GATE-06, MOD-10 NA-08. Kiểm của module chưa sinh: CHƯA đăng ký ⇒ NA-32 chặn (A-114 mục 2).
        services.AddRoutedRepository<INightAuditLogRepository, NightAuditLogRepository>(RepositoryRole.Operational);
        services.AddScoped<ITimeSystemRowLock>(sp => (ITimeSystemRowLock)sp.GetRequiredService<ITimeSystemRepository>());
        services.AddScoped<INightAuditGateRunner, NightAuditGateRunner>();
        services.AddScoped<NightAuditPreviewStore>();
        services.AddScoped<INightAuditCheck, ReservationDueCheckoutNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ReservationNotArrivedNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ReservationHoldExpiredNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ReservationNewDayReopenCheck>();
        services.AddScoped<INightAuditCheck, FolioRoomChargeNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioClosedOrderBalanceNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioSealNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioNewDayReopenCheck>();
        // 12 kiểm Đóng ngày bắt buộc còn thiếu (R-08-09-44, R-06-07-41 / 44): MOD-08 NA-15 .. NA-24 (NA-21 cặp sổ cái; cặp kho là của MOD-12), MOD-06 NA-25 / NA-26.
        services.AddScoped<INightAuditCheck, FolioDuplicateRoomChargeNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioWrongAmountNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioCancelPairNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioCrossReferenceNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioFinalRoomNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioClosedOrderTransactionNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioWrongDateNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioRoomPriceMismatchNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioPartnerDebtMismatchNightAuditCheck>();
        services.AddScoped<INightAuditCheck, FolioRoomDayBindingNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ReservationRoomConflictNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ReservationStatusMismatchNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ShiftOpenNightAuditCheck>();
        services.AddRoleService<INightAuditService, NightAuditService>(RepositoryRole.Operational);
        // ── MOD-11 đợt 3 (A-135) · F-11-05 Sửa ngày hệ thống (trong INightAuditService) · F-11-06 Rà soát dữ liệu: bản tạm (IDistributedCache của lõi) + dịch vụ ghi nhật ký lõi ⇒ AddRoleService.
        services.AddScoped<NightAuditScanStore>();
        services.AddRoleService<INightAuditScanService, NightAuditScanService>(RepositoryRole.Operational);

        // ── MOD-03 · F-03-01 Nhóm đối tác (PartnerGroup; module #18) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository + dịch vụ (nhận IBatchActionExecutor / ITransactionExecutor ⇒ AddRoleService) + Xuất / Nhập Excel + thao tác hàng loạt;
        // ô lọc Khách sạn ĐỌC CHÉO CHỈ-ĐỌC qua ICrossHotelReadRepository<PartnerGroup> (đường tường minh của H1 — KHÔNG nới repository mặc định).
        // KHÔNG AddOperationalCategoryCache / [CategorySql] (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — gate HotelScopeArchitectureTests). Đếm tham chiếu dùng lại IReservationRepository / ITicketPrice*Repository / IHotelRepository đã đăng ký ở các khối phía trên (luật B2 — không đăng ký lại).
        services.AddRoutedRepository<IPartnerGroupRepository, PartnerGroupRepository>(RepositoryRole.Operational);
        services.AddRoleService<IPartnerGroupService, PartnerGroupService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, PartnerGroupImportService>("PartnerGroup");   // Nhập Excel (PRD §5.15): khoá = tên controller, controller nhận bằng [FromKeyedServices("PartnerGroup")]

        // ── MOD-03 Partner — repository của bảng đối tác (module #19 Partner sở hữu, dịch vụ ở khối ngay dưới); PartnerGroup (#18) dùng lại để đếm Partner.PartnerGroupId (DC-12) ──
        // Entity THEO KHÁCH SẠN ⇒ repository kế thừa HotelScopedRepository (mặc định đóng ghi hẹp khách sạn mới); KHÔNG AddOperationalCategoryCache (README H1; gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IPartnerRepository, PartnerRepository>(RepositoryRole.Operational);

        services.AddScoped<ICrossHotelAccess, CrossHotelAccess>();   // A-243: khách sạn khác được xem = nơi người dùng có vai trò (Đối tác, Nhóm đối tác, Khách hàng, Sao chép khách)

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
        services.AddScoped<ICustomerCardAccess, CustomerCardAccess>();                                   // A-237: tìm theo một phần số giấy tờ đòi Customer/Detail
        AddCustomerPartnerGateway(services);
        services.AddRoleService<ICustomerService, CustomerService>(RepositoryRole.Operational);
        services.AddKeyedScoped<IImportService, CustomerImportService>("Customer");   // Nhập Excel (R-03-03-63): khoá = tên controller
        // ── ĐỢT 2 (A-121): F-03-05 ẩn danh hoá (từng khách + lô) · F-03-07 gộp · F-03-08 sao chép + GATE-11 (MOD-03 làm chủ; bên đăng ký ICustomerGateCheck do module chủ dữ liệu tự thêm — EP-12) ──
        services.AddScoped<ICustomerGate, CustomerGate>();
        services.AddRoleService<ICustomerErasureService, CustomerErasureService>(RepositoryRole.Operational);
        services.AddRoleService<ICustomerCopyService, CustomerCopyService>(RepositoryRole.Operational);
        // MOD-13 (A-121 mục 2 — tệp MỚI phía Complaint, không sửa luồng #41): kiểm GATE-11 «khiếu nại chưa đóng» (chỉ cảnh báo) + bên nhận EV-24 K56 (che mô tả khiếu nại — OQ-M13-009)
        services.AddScoped<ICustomerGateCheck, ComplaintCustomerGateCheck>();
        services.AddRoleService<IEventHandler<CustomerAnonymizedEvent>, ComplaintCustomerAnonymizedHandler>(RepositoryRole.Operational);
        // A-129 (vòng sửa #20 đợt 2): khoá hàng khách = CÙNG thể hiện repository; GATE-11 bên đăng ký TỐI THIỂU MOD-06 / MOD-07 + bên nhận EV-24 / EV-30 phía Reservation / StayDeclaration (tệp MỚI — không sửa tệp #28 / #37; cài chỗ cắm F-07-06)
        services.AddScoped<ICustomerRowLock>(sp => (ICustomerRowLock)sp.GetRequiredService<ICustomerRepository>());
        services.AddScoped<ICustomerGateCheck, ReservationCustomerGateCheck>();
        services.AddScoped<ICustomerGateCheck, DeclarationCustomerGateCheck>();
        services.AddRoleService<IEventHandler<CustomerAnonymizedEvent>, ReservationCustomerErasureHandler>(RepositoryRole.Operational);
        services.AddRoleService<IEventHandler<CustomerMergedEvent>, ReservationCustomerErasureHandler>(RepositoryRole.Operational);
        services.AddScoped<IStayDeclarationPersonalDataHandler, StayDeclarationPersonalDataHandler>();
        services.AddScoped<IEventHandler<CustomerAnonymizedEvent>>(sp => (StayDeclarationPersonalDataHandler)sp.GetRequiredService<IStayDeclarationPersonalDataHandler>());
        services.AddScoped<IEventHandler<CustomerMergedEvent>>(sp => (StayDeclarationPersonalDataHandler)sp.GetRequiredService<IStayDeclarationPersonalDataHandler>());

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
        services.AddRoleService<IEarlyLatePriceLookup, EarlyLatePriceLookup>(RepositoryRole.Operational);
        services.TryAddScoped<ITicketPriceEALReferenceCounter, NoTicketPriceEALReferenceCounter>();

        // ── MOD-04 · F-04-02 Giá theo giờ (TicketPriceForHour; module #22) ── THEO KHÁCH SẠN (H1, A-84): repository ITicketPriceForHourRepository ĐÃ đăng ký ở khối «chỉ model + repository» và ITicketPriceHourSettingRepository ĐÃ đăng ký ở khối #23 (luật B2 — không đăng ký lại).
        // THÊM: repository mốc TicketPriceForHourItem (không HotelId ⇒ repository thường). IHourPriceLookup = phần giá giờ của VW-08 (dịch vụ NỘI BỘ, không controller, CHỈ ĐỌC — A-98; đọc giá ngày qua repository của #21, không phụ thuộc dịch vụ của #21);
        // bộ đếm tham chiếu DC-12 mặc định trả rỗng, TryAdd để module giữ khoá ngoại về sau đè. KHÔNG Xuất / Nhập Excel; KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<ITicketPriceForHourItemRepository, TicketPriceForHourItemRepository>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceForHourService, TicketPriceForHourService>(RepositoryRole.Operational);
        services.AddRoleService<ITicketPriceHourSettingService, TicketPriceHourSettingService>(RepositoryRole.Operational);
        services.AddRoleService<IHourPriceLookup, HourPriceLookup>(RepositoryRole.Operational);
        services.TryAddScoped<ITicketPriceForHourReferenceCounter, NoTicketPriceForHourReferenceCounter>();

        // ── MOD-07 · F-07-05 Hạn khai báo và thời hạn lưu (DeclarationSetting; module #36) ── THEO KHÁCH SẠN (H1, A-84): repository kế thừa HotelScopedRepository (MỘT hàng mỗi khách sạn) + dịch vụ (nhận ITransactionExecutor ⇒ AddRoleService).
        // Dùng lại đăng ký sẵn (luật B2): IStayDeclarationRepository (#11, thêm hàm đếm khách), IHotelRepository, ICommandRequestRepository (#12), INationalityRepository của lõi (chỉ đọc). KHÔNG Nhập / Xuất Excel; KHÔNG AddOperationalCategoryCache (cache lõi theo TÊN KIỂU — gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IStayDeclarationSettingRepository, StayDeclarationSettingRepository>(RepositoryRole.Operational);
        services.AddRoleService<IDeclarationSettingService, DeclarationSettingService>(RepositoryRole.Operational);

        // ── MOD-07 · F-07-01, 02, 03, 04, 06, 07 Khai báo lưu trú (Declaration; module #37, A-120) ── THEO KHÁCH SẠN (H1, A-84): hai repository MỚI (lịch sử, lô xuất) + dịch vụ (nhận ILogService / ITransactionExecutor ⇒ AddRoleService).
        // Dùng lại đăng ký sẵn (luật B2): IStayDeclarationRepository (#11, #37 sở hữu thêm truy vấn), IStayDeclarationSettingRepository (#36), IReservationRoomRepository / IReservationRoomCustomerRepository / IReservationRepository (#28, chỉ đọc),
        // ICustomerRepository (#20, chỉ đọc), IRoomRepository, IHotelRepository, ICommandRequestRepository, ITimeSystemView (VW-01), INationalityRepository + IExportService của lõi. Kho tệp tạm: một thể hiện (thư mục tạm của máy chủ — decisions #11).
        // NA-05 / NA-31 đăng ký vào GATE-05 (Close). KHÔNG nối bên nhận EV-* (decisions #9); F-07-06 chỉ có interface IStayDeclarationPersonalDataHandler (chưa đăng ký — DEV CHỐT 3).
        services.AddRoutedRepository<IStayDeclarationHistoryRepository, StayDeclarationHistoryRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IStayDeclarationExportRepository, StayDeclarationExportRepository>(RepositoryRole.Operational);
        services.AddOptions<DeclarationFileStoreOptions>().BindConfiguration(DeclarationFileStoreOptions.Section);   // A-130 mục 2: thư mục cấu hình được (mặc định ngoài /tmp)
        services.TryAddSingleton<IDeclarationFileStore, DeclarationTempFileStore>();
        services.AddHostedService<DeclarationFileSweeper>();   // dọn file hết hạn khi khởi động + mỗi SweepMinutes (R-07-02-16)
        services.AddScoped<IDeclarationRowLock>(sp => (IDeclarationRowLock)sp.GetRequiredService<IStayDeclarationRepository>());   // khoá hàng = CÙNG thể hiện repository (một DbContext / giao dịch)
        services.AddRoleService<IDeclarationService, DeclarationService>(RepositoryRole.Operational);
        services.AddScoped<INightAuditCheck, DeclarationOverdueNightAuditCheck>();
        services.AddScoped<INightAuditCheck, DeclarationMissingRecordNightAuditCheck>();
        services.AddScoped<IStayDeclarationDueView, StayDeclarationDueView>();   // công bố cho «Việc hôm nay» của đơn (MOD-06, R-06-01-30) — chỉ đọc
        services.AddScoped<INightAuditCheck, DeclarationSetDateCheck>();   // GATE-06 CHỈ cho Sửa ngày hệ thống (R-07-01-47, A-138 (1)) — tệp MỚI phía Declaration

        // ── MOD-12 · F-12-07 Chuyển kho (StockTransfer; module #40) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IStockTransferRepository / IStockMovementRepository (#14), IProductRepository, IWarehouseRepository,
        // IUnitRepository, IHotelRepository, ICommandRequestRepository (#12), IEventPublisher (H3), ITimeSystemView (VW-01). THÊM: khoá hàng TX-28 = CÙNG thể hiện StockTransferRepository (một DbContext / giao dịch của dịch vụ).
        // Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG Excel / hàng loạt nên KHÔNG IImportService; KHÔNG AddOperationalCategoryCache (gate HotelScopeArchitectureTests).
        services.AddScoped<IStockTransferRowLock>(sp => (IStockTransferRowLock)sp.GetRequiredService<IStockTransferRepository>());
        services.AddRoleService<IStockTransferService, StockTransferService>(RepositoryRole.Operational);

        // ── MOD-12 · F-12-03 Phiếu nhập kho (StockReceipt; A-197) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IStockMovementRepository, IStockTransferRowLock (một chỗ SQL khoá TX-13), IProductRepository, IWarehouseRepository,
        // IUnitRepository, IHotelRepository, ICommandRequestRepository, IEventPublisher, ITimeSystemView. THÊM: repository phiếu + dịch vụ (ILogService / ITransactionExecutor ⇒ AddRoleService). Thay API Stock/Receive một sản phẩm.
        services.AddRoutedRepository<IStockReceiptRepository, StockReceiptRepository>(RepositoryRole.Operational);
        services.AddRoleService<IStockReceiptService, StockReceiptService>(RepositoryRole.Operational);

        // ── MOD-12 · F-12-01 / 02 / 03 / 05 Kho (Stock; module #38, A-118) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IStockMovementRepository, IStockTransferRowLock (#40 — một chỗ SQL khoá TX-13),
        // IProductRepository, IWarehouseRepository, IUnitRepository, IHotelRepository, ITransaction(Item)Repository, IServiceRepository, IStockCountRepository, INightAuditLogRepository, ICommandRequestRepository, IEventPublisher, ITimeSystemView.
        // THÊM: StockSetting (model + repository, F-12-06 #39 dùng) · bộ thu vướng + 4 kiểm GATE-05 (NA-21 / 27 / 28 / 29 của MOD-12) + 1 kiểm GATE-06 · bên nhận K59 IFolioStockSink (FolioService nhận qua tham số tuỳ chọn) · dịch vụ (ILogService / ITransactionExecutor ⇒ AddRoleService).
        services.AddRoutedRepository<IStockSettingRepository, StockSettingRepository>(RepositoryRole.Operational);
        services.AddScoped<StockIntegrityCollector>();
        services.AddScoped<INightAuditCheck, StockWrongDateNightAuditCheck>();
        services.AddScoped<INightAuditCheck, StockPendingCountNightAuditCheck>();
        services.AddScoped<INightAuditCheck, StockNegativeNightAuditCheck>();
        services.AddScoped<INightAuditCheck, StockTransactionMismatchNightAuditCheck>();
        services.AddScoped<INightAuditCheck, StockNewDayReopenCheck>();
        services.AddScoped<IFolioStockSink, StockFolioSink>();
        services.AddRoleService<IStockService, StockService>(RepositoryRole.Operational);

        // ── MOD-12 · F-12-04 / 06 Kiểm kê (StockCount; module #39, A-132) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IStockCountRepository / IStockCountLineRepository (#14 / #16), IStockMovementRepository,
        // IStockTransferRowLock (#40 — khoá S TimeSystem / X Product), IStockSettingRepository (#38), IProductRepository, IWarehouseRepository, IUnitRepository, IHotelRepository, ICommandRequestRepository, ITimeSystemView.
        // THÊM: khoá X hàng phiếu = CÙNG thể hiện StockCountRepository (một DbContext / giao dịch) · dịch vụ (ILogService / ITransactionExecutor ⇒ AddRoleService). NA-27 đã có ở khối #38 (StockPendingCountNightAuditCheck) — KHÔNG đăng ký lần hai.
        services.AddScoped<IStockCountRowLock>(sp => (IStockCountRowLock)sp.GetRequiredService<IStockCountRepository>());
        services.AddRoleService<IStockCountService, StockCountService>(RepositoryRole.Operational);

        // ── MOD-10 · F-10-01…06 Ca làm việc (Shift; module #26 ĐỢT 1; ĐỢT 2 F-10-07 — A-126, khối ngay dưới) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IShiftRepository (#25, thêm khoá hàng TX-14), ITransactionRepository, IShiftDefinitionRepository, IHotelRepository, ICommandRequestRepository, IEventPublisher.
        // THÊM: 5 repository (ShiftOpeningEdit / ShiftCloseRequest / ShiftSetting / ShiftDayCut — ghi bởi bên nhận EV-10 / EV-11 của F-10-07 / ShiftCashMovement — #27 sở hữu), khoá hàng TX-14 = CÙNG thể hiện ShiftRepository, cổng đọc tiền mặt ITransactionCashReader (#31 sẽ thay) và dịch vụ (nhận ILogService / ITransactionExecutor ⇒ AddRoleService).
        // KHÔNG Excel / hàng loạt nên KHÔNG IImportService; KHÔNG AddOperationalCategoryCache (gate HotelScopeArchitectureTests).
        services.AddRoutedRepository<IShiftOpeningEditRepository, ShiftOpeningEditRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftCloseRequestRepository, ShiftCloseRequestRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftSettingRepository, ShiftSettingRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftDayCutRepository, ShiftDayCutRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IShiftCashMovementRepository, ShiftCashMovementRepository>(RepositoryRole.Operational);
        services.AddScoped<IShiftRowLock>(sp => (IShiftRowLock)sp.GetRequiredService<IShiftRepository>());
        services.AddScoped<ITransactionCashReader, TransactionCashReader>();
        services.AddRoleService<IShiftService, ShiftService>(RepositoryRole.Operational);
        // ── MOD-10 · F-10-07 (Shift; module #26 ĐỢT 2, A-126) ── bên NHẬN EV-10 / EV-11 (MOD-11 phát SAU commit — A-123): bộ ghi mốc tự mở giao dịch RIÊNG (ITransactionExecutor ⇒ AddRoleService), lỗi chỉ log, KHÔNG ném;
        // bên nhận đăng ký TRƯỚC HousekeepingDayClosedHandler (thứ tự gọi = thứ tự đăng ký). Kiểm cổng MOD-10 CHỈ ĐỌC: NA-11 / 12 / 13 / 14 (GATE-05; NA-08 của #24 ở khối MOD-11) + GATE-06.
        services.AddRoleService<ShiftDayCutRecorder, ShiftDayCutRecorder>(RepositoryRole.Operational);
        services.AddScoped<IShiftAuditQueries>(sp => (IShiftAuditQueries)sp.GetRequiredService<IShiftRepository>());   // truy vấn gom NA-12 / NA-13 (A-123(3)) = CÙNG thể hiện ShiftRepository (mẫu IShiftRowLock)
        services.AddScoped<IEventHandler<NightAuditClosedEvent>, ShiftDayClosedHandler>();
        services.AddScoped<IEventHandler<NightAuditReopenedEvent>, ShiftDayReopenedHandler>();
        services.AddScoped<INightAuditCheck, ShiftCashNoShiftNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ShiftTransactionLinkNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ShiftClosedAuditNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ShiftOwnOpenNightAuditCheck>();
        services.AddScoped<INightAuditCheck, ShiftDayCutReopenCheck>();

        // ── MOD-10 · F-10-08 Nộp két và chi tiền mặt trong ca (ShiftCashMovement; module #27, A-112) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IShiftCashMovementRepository / IShiftSettingRepository / IShiftRowLock (#26),
        // IShiftRepository, IHotelRepository, ICommandRequestRepository. THÊM: dịch vụ (nhận ILogService / ITransactionExecutor ⇒ AddRoleService). KHÔNG Excel / hàng loạt; KHÔNG AddOperationalCategoryCache.
        services.AddRoleService<IShiftCashMovementService, ShiftCashMovementService>(RepositoryRole.Operational);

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
        // #35 (A-147, DEV CHỐT 2a): GATE-07 / GATE-09 PHẦN HOÁ ĐƠN — bản mặc định «không vướng» (TryAdd); MOD-09 đăng ký bản thật ở khối EInvoiceLog bên dưới (đăng ký sau cùng thắng).
        services.TryAddScoped<IFolioInvoiceLockGate, NoFolioInvoiceLockGate>();

        // ── MOD-08 · F-08-11 Thu công nợ đối tác (PartnerReceipt; module #32, A-115) ── THEO KHÁCH SẠN (H1, A-84). Dùng lại đăng ký sẵn (luật B2): IPartnerReceiptRepository (#15), IPartner* / IService* / IHotel / ICommandRequest, ITimeSystemView (VW-01).
        // THÊM: repository PartnerReceiptAllocation; khoá TX-19 (TimeSystem chia sẻ + Partner độc quyền) = CÙNG thể hiện PartnerReceiptRepository; điểm nối HẸP của Folio IFolioReceivableView (đọc Receivable + khoá qua IFolioRowLock — DEV CHỐT 4);
        // VW-20 IPartnerDebtView + kiểm R-08-11-39 IPartnerReceiptAllocationCheck (CHỈ ĐỌC ⇒ AddScoped). Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG Excel, KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<IPartnerReceiptAllocationRepository, PartnerReceiptAllocationRepository>(RepositoryRole.Operational);
        services.AddScoped<IPartnerReceiptRowLock>(sp => (IPartnerReceiptRowLock)sp.GetRequiredService<IPartnerReceiptRepository>());
        services.AddScoped<IFolioReceivableView, FolioReceivableView>();
        services.AddScoped<IPartnerDebtView, PartnerDebtView>();
        services.AddScoped<IPartnerReceiptAllocationCheck, PartnerReceiptAllocationCheck>();
        services.AddScoped<IPartnerDebtCancelCheck, PartnerDebtCancelCheck>();   // R-08-11-54 / R-08-04-46: huỷ Receivable không làm công nợ đối tác âm (Folio #86)
        services.AddRoleService<IPartnerReceiptService, PartnerReceiptService>(RepositoryRole.Operational);

        // ── MOD-06 Đặt phòng (Reservation; module #28, ĐỢT 1: F-06-01, 02, 03, 05, 09) ── THEO KHÁCH SẠN (H1, A-84). Reservation CHUYỂN sang IHotelScoped (repository HotelScopedRepository, đã đăng ký ở khối MOD-06 phía trên).
        // Dùng lại đăng ký sẵn (luật B2): IReservation* / IPartner* / IRoom* / IZone / IFloor / IRoomConnection / IPayment / IBookingStatus / IGuestClass / IHotel / IHotelServiceBinding / ICommandRequest / IRoomBlock, ITimeSystemView (VW-01),
        // IDayPriceLookup / IHourPriceLookup (VW-08), ICustomerDirectory / ICustomerCommands (VW-09, CMD-04, CMD-09), IEventPublisher (H3). THÊM: khoá hàng TX-01/02/03/10 và bộ cấp BookingReference = CÙNG thể hiện ReservationRepository
        // (một DbContext / giao dịch của dịch vụ); IReservationAvailability (VW-02). Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG AddOperationalCategoryCache.
        services.AddScoped<IReservationRowLock>(sp => (IReservationRowLock)sp.GetRequiredService<IReservationRepository>());
        services.AddScoped<IBookingReferenceSequence>(sp => (IBookingReferenceSequence)sp.GetRequiredService<IReservationRepository>());
        services.AddScoped<IReservationAvailability, ReservationAvailability>();
        services.AddScoped<IRoomStockLock, RoomStockLock>();   // khoá chung của lệnh làm GIẢM phòng bán (Room / RoomType / RoomBlock) — cùng thứ tự khoá với Đặt phòng (đề bài «tồn phòng» 2026-12-26)
        // ĐỢT 2 (A-113 mục 4): điểm nối HẸP của Folio cho phí huỷ (TX-05 của Folio) — Reservation KHÔNG ghi Transaction; FolioService nhận ILogService / ITransactionExecutor ⇒ AddRoleService.
        services.AddRoleService<IFolioCancelFeePoster, FolioService>(RepositoryRole.Operational);
        // #41 Khiếu nại (A-116 DEV CHỐT 2 / 3): điểm nối HẸP của Folio — CMD-02 đền bù từ khiếu nại chạy TRONG giao dịch của người gọi (không CommandRequest riêng, không CF-29) + VW-05 chỉ đọc.
        services.AddRoleService<IFolioCompensationPoster, FolioService>(RepositoryRole.Operational);
        // Đặt cọc lúc tạo đơn (F-06-02 R-06-02-36…39, dev chốt 2026-12-03): điểm nối HẸP của Folio — luật K15 dùng chung, chạy TRONG TX-01 của ReservationService (tham số TUỲ CHỌN của hàm dựng, ActivatorUtilities tự nhận).
        services.AddRoleService<IFolioDepositPoster, FolioService>(RepositoryRole.Operational);
        services.AddScoped<IFolioTransactionView, FolioTransactionView>();
        services.AddRoleService<IReservationService, ReservationService>(RepositoryRole.Operational);
        // ĐỢT 4 (A-137): khung lô F-06-11 / 12 / 13 — dùng lại IBatchOperation* (#30), IReservationService (mỗi dòng gọi lệnh đơn lẻ), ICustomerCommands (CMD-04), INationalityRepository (lõi), IExcelImportService (lõi).
        // THÊM: «nhận» lô = CÙNG thể hiện ReservationRepository (một DbContext / giao dịch); kho tệp tạm nhập khách + tác vụ dọn (khuôn #37, A-130 mục 2).
        services.AddScoped<IReservationBatchClaim>(sp => (IReservationBatchClaim)sp.GetRequiredService<IReservationRepository>());
        services.AddScoped<IReservationBatchItemCounts>(sp => (IReservationBatchItemCounts)sp.GetRequiredService<IReservationRepository>());   // đếm dòng theo lô bằng GroupBy ở SQL (tab nhật ký lô)
        services.AddOptions<ReservationGuestImportFileOptions>().BindConfiguration(ReservationGuestImportFileOptions.Section);
        services.TryAddSingleton<IReservationGuestImportFileStore, ReservationGuestImportFileStore>();
        services.AddHostedService<ReservationGuestImportFileSweeper>();
        services.AddRoleService<IReservationBatchService, ReservationBatchService>(RepositoryRole.Operational);
        // Hộp chi tiết đơn thiết kế lại 2026-12-03 (dev chốt UI-06-01-10…15): đọc tiền / thanh toán / lịch sử gộp — CHỈ ĐỌC (VW-06 / VW-05 của Folio + adm.Log của đơn trên CSDL Operational).
        services.AddRoutedRepository<IReservationLogRepository, ReservationLogRepository>(RepositoryRole.Operational);
        services.AddRoleService<IReservationDetailService, ReservationDetailService>(RepositoryRole.Operational);

        // ── MOD-05 · F-05-01 / 02 / 04 Sơ đồ phòng (RoomPlan; module #29, A-119) ── KHÔNG sở hữu bảng: dùng lại đăng ký sẵn (luật B2) IRoom* / IZone / IFloor / IRoomType / IRoomBlock / IReservation* / IPartner* /
        // IRoomAdvancedNote / IAdvancedNote / IHotel, ITimeSystemView (VW-01), IReservationAvailability (VW-02), IReservationService (đọc). THÊM: điểm nối HẸP CMD-01 theo phòng = CHÍNH thể hiện IReservationService
        // (cùng DbContext / giao dịch / RequestId — decisions #3 của RoomPlan) · kiểm NA-35 (GATE-05) · dịch vụ chỉ đọc + chuyển lệnh (AddRoleService). KHÔNG Excel; KHÔNG AddOperationalCategoryCache.
        services.AddScoped<IReservationByRoomCreator>(sp => (IReservationByRoomCreator)sp.GetRequiredService<IReservationService>());
        services.AddScoped<INightAuditCheck, RoomPlanBlockOverdueNightAuditCheck>();
        services.AddRoleService<IRoomPlanService, RoomPlanService>(RepositoryRole.Operational);

        // ── MOD-15 · F-15-01 / 02 / 03 / 04 / 08 / 13 Báo cáo doanh thu (RevenueReport; module #46, A-124) ── KHÔNG sở hữu bảng, CHỈ ĐỌC: dùng lại đăng ký sẵn (luật B2) ITransaction / IReservation* / INightAudit* /
        // IRoomType / IRoom / IService* / IHotelServiceBinding / IPartner* / IPartnerReceipt / IHotel, ITimeSystemView (VW-01), IReservationAvailability (VW-02), IFolioBalanceView (VW-22). Dịch vụ nhận ILogService
        // (một dòng adm.Log khi Xuất / In) + IExportService ⇒ AddRoleService. KHÔNG AddOperationalCategoryCache.
        services.AddRoleService<IRevenueReportService, RevenueReportService>(RepositoryRole.Operational);

        // ── MOD-15 · F-15-05 / 06 / 07 / 09 / 10 / 12 Báo cáo vận hành (OperationsReport; module #47, A-128) ── KHÔNG sở hữu bảng, CHỈ ĐỌC: dùng lại đăng ký sẵn (luật B2) IReservation* / ITransaction* /
        // INightAudit* / IRoom* / IService / IHotelServiceBinding / IPartner* / IProduct / IUnit / IWarehouse / IStock* / IHotel, ITimeSystemView (VW-01), IReservationAvailability (VW-02), IFolioBalanceView (VW-06 / 22),
        // IFolioReceivableView (VW-20), ICustomerDirectory (VW-09), IDeclarationService (VW-15). Dịch vụ nhận ILogService (một dòng adm.Log khi Xuất / In) + IExportService ⇒ AddRoleService. KHÔNG AddOperationalCategoryCache.
        services.AddRoleService<IOperationsReportService, OperationsReportService>(RepositoryRole.Operational);
        services.AddRoleService<IOperationsReportOverviewService, OperationsReportOverviewService>(RepositoryRole.Operational);

        // ── MOD-15 · F-15-14 / 15 / 16 / 17 / 18 / 19 Báo cáo khách (GuestReport; module #48, A-133) ── KHÔNG sở hữu bảng, CHỈ ĐỌC: dùng lại đăng ký sẵn (luật B2) IReservation* / IReservationRoomCustomer /
        // ITransaction* / IGuestClass / IRoomType / IRoom / IService* / IHotelServiceBinding / IPartner* / IPartnerReceipt* / IHotel, INationalityRepository của lõi, ITimeSystemView (VW-01), ICustomerDirectory (VW-09),
        // IFolioBalanceView (VW-22), IFolioReceivableView (VW-20). Dịch vụ nhận ILogService (một dòng adm.Log khi Xuất / In) + IExportService ⇒ AddRoleService. KHÔNG AddOperationalCategoryCache.
        services.AddRoleService<IGuestReportService, GuestReportService>(RepositoryRole.Operational);

        // ── MOD-09 · F-09-04 / F-09-05 Cấu hình hoá đơn điện tử và Ánh xạ mức thuế (EInvoiceProvider; module #33) ── THEO KHÁCH SẠN (H1, A-84): năm repository kế thừa HotelScopedRepository; EInvoice CHỈ ĐỌC (module hoá đơn dùng nguyên, luật B1–B2).
        // Dùng lại đăng ký sẵn: ITransactionRepository (#15, thêm hàm đếm theo mức thuế), IHotelRepository, ICommandRequestRepository (#12). Khoá nhà cung cấp mã hoá bằng cột mã hoá của lõi (IColumnEncryptor do PlatformModule trong AddCoreModules đăng ký).
        // Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService. KHÔNG Excel / hàng loạt; KHÔNG AddOperationalCategoryCache.
        services.AddRoutedRepository<IEInvoiceProviderConfigRepository, EInvoiceProviderConfigRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceProviderConfigValueRepository, EInvoiceProviderConfigValueRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceSettingRepository, EInvoiceSettingRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceTaxLookupSourceRepository, EInvoiceTaxLookupSourceRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceTaxRateMapRepository, EInvoiceTaxRateMapRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceRepository, EInvoiceRepository>(RepositoryRole.Operational);
        services.AddRoleService<IEInvoiceProviderService, EInvoiceProviderService>(RepositoryRole.Operational);
        services.AddRoleService<IEInvoiceTaxRateMapService, EInvoiceTaxRateMapService>(RepositoryRole.Operational);
        // #41 — tra cứu mã số thuế: nguồn dùng chung mọi khách sạn; bộ gọi HTTP chắn SSRF dùng chung một HttpClient.
        services.AddSingleton<IEInvoiceTaxLookupHttp>(_ => new EInvoiceTaxLookupHttp());
        services.AddRoleService<IEInvoiceTaxLookupService, EInvoiceTaxLookupService>(RepositoryRole.Operational);

        // ── MOD-09 · F-09-01 / 02 / 03 Hoá đơn điện tử (EInvoice; module #34, A-144) ── THEO KHÁCH SẠN (H1, A-84): bốn bảng con + hai bảng dùng chung (EInvoiceProviderLog / Ref — B2, chỉ model + EF + repository).
        // Dùng lại đăng ký sẵn (B2): IEInvoiceRepository (#33, thêm đếm theo trạng thái + khoá TX-15), IEInvoiceSetting / ProviderConfig / ConfigValue / TaxRateMap (#33), ITransaction(Item), IFolioPageInfo, IReservation(Room / RoomCustomer),
        // IRoom, IService, IUnit, ICustomer, IPartner(Group), IHotel, ICommandRequest, ITimeSystemView (VW-01), IFolioBalanceView (VW-22 / DC-16). Dịch vụ nhận ILogService / ITransactionExecutor ⇒ AddRoleService.
        // Khoá hàng TX-15 = CÙNG thể hiện EInvoiceRepository (một DbContext / giao dịch). Bộ chuyển đổi: CHỈ bộ GIẢ LẬP (DEV CHỐT 2); EV-12 = điểm móc no-op (A-55, DEV CHỐT 3); GATE-11 = EInvoiceCustomerGateCheck.
        services.AddRoutedRepository<IEInvoiceItemRepository, EInvoiceItemRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceItemSourceRepository, EInvoiceItemSourceRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceReservationRepository, EInvoiceReservationRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceTaxSummaryRepository, EInvoiceTaxSummaryRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceProviderLogRepository, EInvoiceProviderLogRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IEInvoiceProviderRefRepository, EInvoiceProviderRefRepository>(RepositoryRole.Operational);
        services.AddScoped<IEInvoiceRowLock>(sp => (IEInvoiceRowLock)sp.GetRequiredService<IEInvoiceRepository>());
        services.AddScoped<EInvoiceBillReader>();
        services.AddSingleton<IEInvoiceAdapter, EInvoiceSimulatorAdapter>();
        services.AddSingleton<IEInvoiceAdapterRegistry, EInvoiceAdapterRegistry>();
        services.AddScoped<IEInvoiceIssuedPublisher, NoOpEInvoiceIssuedPublisher>();
        services.AddScoped<ICustomerGateCheck, EInvoiceCustomerGateCheck>();
        // GATE-12 (4) (A-146, R-09-06-46): MOD-09 đăng ký kiểm «đơn còn bill trong hoá đơn hiệu lực» cho hoàn tác Check-out / Huỷ - NoShow của MOD-06 — CHỈ ĐỌC, repository có phạm vi (cùng DbContext / giao dịch của ReservationService).
        services.AddScoped<IReservationInvoiceGate, EInvoiceReservationUndoGateCheck>();
        services.AddRoleService<IEInvoiceService, EInvoiceService>(RepositoryRole.Operational);

        // ── MOD-09 · F-09-06 Tra cứu hoá đơn và nhật ký nhà cung cấp (EInvoiceLog; module #35, A-147) ── CHỈ ĐỌC, THEO KHÁCH SẠN (H1): dùng lại mọi repository của #33 / #34 (B2), chỉ THÊM hàm đọc.
        // Phần hệ thống (DEV CHỐT 2): GATE-07 / GATE-09 phía hoá đơn (đè bản mặc định của Folio) · VW-12 (MOD-15 chưa nối). GATE-12 đã có ở khối #34.
        services.AddScoped<IFolioInvoiceLockGate, EInvoiceFolioLockGateCheck>();
        services.AddScoped<EInvoiceNightCheckQuery>();
        services.AddScoped<IEInvoiceReportView, EInvoiceReportView>();
        services.AddRoleService<IEInvoiceLogService, EInvoiceLogService>(RepositoryRole.Operational);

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

        // ── MOD-14 · F-14-04 / 05 / 06 Gửi thông báo, nhật ký gửi, tác vụ theo lịch, cảnh báo vận hành (NotificationLog; module #45, A-147) ── THEO KHÁCH SẠN (H1, A-84): ba repository MỚI (vùng đệm lô, trạng thái quét, mốc đã xem).
        // Dùng lại đăng ký sẵn (luật B2): INotificationLogRepository (#20, #45 THÊM hàm), INotificationRuleRepository · INotificationTemplateRepository · INotificationHotelSettingRepository (#42–#44), ICustomerRepository · ICustomerChannelConsentRepository (#20),
        // IReservationRepository · IReservationRoomRepository · IReservationRoomCustomerRepository (#28), IRoomRepository · IRoomTypeRepository · IProductRepository · IWarehouseRepository · IHotelRepository · ICommandRequestRepository · ITimeSystemView · IEventPublisher (CHỈ ĐỌC / phát).
        // Gửi tin qua IMessageDispatcher của LÕI (module Notification của PTCore.Host — DEV CHỐT 2); bên nhận EV-* ghi ở scope riêng, không ném ra nơi phát (DEV CHỐT 1); job quét lịch trong API (DEV CHỐT 5). KHÔNG Excel / hàng loạt.
        services.AddRoutedRepository<INotificationBatchItemRepository, NotificationBatchItemRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<INotificationScheduleStateRepository, NotificationScheduleStateRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<INotificationAlertSeenRepository, NotificationAlertSeenRepository>(RepositoryRole.Operational);
        services.AddOptions<NotificationDispatchOptions>().BindConfiguration(NotificationDispatchOptions.Section);
        services.AddOptions<NotificationSchedulerOptions>().BindConfiguration(NotificationSchedulerOptions.Section);
        services.AddScoped<INotificationComposer, NotificationComposer>();
        services.AddScoped<INotificationDispatchGateway, NotificationDispatchGateway>();
        services.AddScoped<INotificationTargetReader, NotificationTargetReader>();
        services.AddScoped<INotificationSender, NotificationSender>();
        services.AddScoped<INotificationAlertWriter, NotificationAlertWriter>();
        services.AddRoleService<INotificationAddressMasker, NotificationAddressMasker>(RepositoryRole.Operational);
        services.AddScoped<INotificationScheduleRunner, NotificationScheduleRunner>();
        services.AddRoleService<INotificationLogService, NotificationLogService>(RepositoryRole.Operational);
        services.TryAddSingleton<NotificationEventScope>();
        services.AddScoped<IEventHandler<NotificationMilestoneEvent>, NotificationMilestoneHandler>();       // EV-17 (F-14-05)
        services.AddScoped<IEventHandler<NightAuditClosedEvent>, NotificationNightAuditClosedHandler>();     // EV-10 (F-14-06)
        services.AddScoped<IEventHandler<StockNegativeEvent>, NotificationStockNegativeHandler>();           // EV-13
        services.AddScoped<IEventHandler<ShiftClosedEvent>, NotificationShiftClosedHandler>();               // EV-14
        services.AddScoped<IEventHandler<NightAuditCloseFailedEvent>, NotificationNightAuditCloseFailedHandler>();   // EV-23 (phát sau rollback ⇒ scope riêng)
        services.AddScoped<IEventHandler<CustomerAnonymizedEvent>, NotificationCustomerAnonymizedHandler>(); // EV-24 — K76
        services.AddScoped<IEventHandler<CustomerMergedEvent>, NotificationCustomerMergedHandler>();         // EV-30
        services.AddHostedService<NotificationScheduler>();   // Pms:NotificationScheduler:Enabled (mặc định bật)

        // ── MOD-05 · F-05-03 Cập nhật trạng thái buồng phòng (Housekeeping; module #30, A-117) ── KHÔNG sở hữu bảng: ghi ba cột buồng phòng của Room qua IRoomRepository (đăng ký sẵn ở khối Floor · Room — luật B2).
        // Dùng lại đăng ký sẵn: IRoomRepository · IZoneRepository · IFloorRepository · IRoomTypeRepository · IRoomAdvancedNoteRepository · IAdvancedNoteRepository · IReservationRoomRepository · IHotelRepository · ICommandRequestRepository · ITimeSystemView · IEventPublisher.
        // THÊM: bảng NỀN TẢNG dùng chung BatchOperation / BatchOperationItem (repository có phạm vi / thường) + khoá hàng TX-12 = CÙNG thể hiện BatchOperationRepository (một DbContext / giao dịch; mẫu IStockTransferRowLock)
        // + dịch vụ (ILogService / ITransactionExecutor ⇒ AddRoleService) + ba bên NHẬN K66 (EV-08 Check-out · EV-04 Đổi phòng · EV-10 đóng ngày — ĐỒNG BỘ, cùng giao dịch của bên phát; nhật ký cùng database ⇒ AddRoleService).
        // K67 (EV-27) đăng ký ở cuối khối (A-146). KHÔNG Excel / AddOperationalCategoryCache.
        services.AddRoutedRepository<IBatchOperationRepository, BatchOperationRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IBatchOperationItemRepository, BatchOperationItemRepository>(RepositoryRole.Operational);
        services.AddScoped<IHousekeepingRowLock>(sp => (IHousekeepingRowLock)sp.GetRequiredService<IBatchOperationRepository>());
        services.AddRoleService<IHousekeepingService, HousekeepingService>(RepositoryRole.Operational);
        services.AddRoleService<IEventHandler<ReservationRoomCheckedOutEvent>, HousekeepingCheckedOutHandler>(RepositoryRole.Operational);
        services.AddRoleService<IEventHandler<ReservationRoomMovedEvent>, HousekeepingRoomMovedHandler>(RepositoryRole.Operational);
        services.AddRoleService<IEventHandler<NightAuditClosedEvent>, HousekeepingDayClosedHandler>(RepositoryRole.Operational);
        // K67 (A-146): bên NHẬN EV-27 hoàn tác Check-out — ĐỒNG BỘ trong TX-04 biến thể hoàn tác của MOD-06 (trả PrevHousekeepingStatus, HousekeepingAutoRules.ShouldRestoreOnUndoCheckout).
        services.AddRoleService<IEventHandler<ReservationRoomCheckOutUndoneEvent>, HousekeepingCheckOutUndoneHandler>(RepositoryRole.Operational);

        // ── MOD-16 · M16-F04 Hàng đợi đẩy kênh bán (Hotel Link; A-211) ── sở hữu dbo.ChannelChange. Bên NHẬN ĐỒNG BỘ, cùng giao dịch của lệnh phát; tự bỏ qua khi khách sạn tắt «Kết nối kênh bán».
        // Dùng lại đăng ký sẵn (luật B2): IHotelRepository · IReservationRoomRepository · IReservationRoomPriceRepository · IRoomRepository · IRoomTypeRepository · ITimeSystemView.
        services.AddRoutedRepository<IChannelChangeRepository, ChannelChangeRepository>(RepositoryRole.Operational);
        services.AddRoleService<IEventHandler<ReservationCreatedEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);            // EV-01
        services.AddRoleService<IEventHandler<ReservationRoomMovedEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);          // EV-04
        services.AddRoleService<IEventHandler<ReservationRoomCheckedOutEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);     // EV-08
        services.AddRoleService<IEventHandler<ReservationRoomCancelledEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);      // EV-09
        services.AddRoleService<IEventHandler<ReservationChangedEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);            // EV-20
        services.AddRoleService<IEventHandler<RoomBlockChangedEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);              // EV-21
        services.AddRoleService<IEventHandler<ReservationRoomCheckOutUndoneEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational); // EV-27
        services.AddRoleService<IEventHandler<ReservationRoomCancelUndoneEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);   // EV-28
        services.AddRoleService<IEventHandler<RoomChangedEvent>, ChannelChangeEventHandler>(RepositoryRole.Operational);                   // EV-31
        // Đối soát 3 mức (A-212): job trong API chỉ XẾP hàng đợi cho khách sạn đang bật kênh bán; tài khoản chạy job dùng chung Pms:NotificationScheduler.
        // ── MOD-16 · F-16-01 / F-16-02 Cấu hình Hotel Link (module ChannelConfig #49) ── sở hữu ChannelConnection · ChannelConnectionState · ChannelRoomMap · ChannelSyncLog.
        // Dùng lại đăng ký sẵn (luật B2): IChannelChangeRepository · IRoomType / IRoom / IZone · IBookingStatus / IPartner / IPayment · IHotelRepository · ITimeSystemView.
        services.AddOptions<HotelLinkOptions>().BindConfiguration(HotelLinkOptions.Section);
        // «Đã nối được với kênh» = máy chủ đủ tài khoản Hotel Link (R-16-01-3).
        services.AddOptions<ChannelConnectionOptions>().Configure<IOptions<HotelLinkOptions>>((channel, link) => channel.Available = link.Value.IsComplete);
        services.AddHttpClient(HotelLinkClient.HttpClientName, client => client.Timeout = HotelLinkClient.Timeout)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();   // địa chỉ và tiêu đề Authorization không vào log của HttpClient
        services.TryAddSingleton<IHotelLinkClock, HotelLinkClock>();
        services.TryAddSingleton<HotelLinkTokenCache>();
        services.TryAddSingleton<HotelLinkPacer>();
        services.TryAddSingleton<ChannelActionThrottle>();
        services.AddScoped<IHotelLinkClient, HotelLinkClient>();
        services.AddRoutedRepository<IChannelConnectionRepository, ChannelConnectionRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IChannelConnectionStateRepository, ChannelConnectionStateRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IChannelRoomMapRepository, ChannelRoomMapRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IChannelSyncLogRepository, ChannelSyncLogRepository>(RepositoryRole.Operational);
        services.AddScoped<IChannelConnectionStateStore, ChannelConnectionStateStore>();
        services.AddScoped<IChannelSyncLogWriter, ChannelSyncLogWriter>();
        services.AddScoped<IChannelOrderRequeue, ChannelOrderRequeue>();
        services.AddRoleService<IHotelChannelSwitch, HotelService>(RepositoryRole.Operational);
        services.AddRoleService<IChannelConfigService, ChannelConfigService>(RepositoryRole.Operational);

        services.AddOptions<ChannelReconcileOptions>().BindConfiguration(ChannelReconcileOptions.Section);
        services.AddScoped<IChannelReconcileRunner, ChannelReconcileRunner>();
        services.AddHostedService<ChannelReconcileScheduler>();   // Pms:ChannelReconcile:Enabled (mặc định bật)

        // ── MOD-16 · F-16-06 / F-16-07 Đơn từ kênh (module ChannelOrder #50) ── sở hữu ChannelOrder · ChannelOrderEvent; ghi đặt phòng CHỈ qua IChannelReservationGateway.
        services.AddRoutedRepository<IChannelOrderRepository, ChannelOrderRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IChannelOrderEventRepository, ChannelOrderEventRepository>(RepositoryRole.Operational);
        services.AddScoped<IChannelReservationGateway, ChannelReservationGateway>();
        services.AddScoped<IChannelOrderApplier, ChannelOrderApplier>();
        services.AddRoleService<IChannelPullRunner, ChannelPullRunner>(RepositoryRole.Operational);   // nhận ITransactionExecutor của Operational
        services.AddScoped<IChannelOrderCleaner, ChannelOrderCleaner>();
        services.AddScoped<IChannelOrderHoldView, ChannelOrderHoldView>();   // phòng đơn chưa vào đặt phòng vẫn giữ chỗ (R-16-07-19) — đẩy tồn (#51) đọc
        services.AddRoleService<IChannelOrderService, ChannelOrderService>(RepositoryRole.Operational);
        services.TryAddSingleton<ChannelHotelScope>();
        services.AddScoped<IChannelWebhookLookup, ChannelWebhookLookup>();
        services.AddScoped<IChannelWebhookService, ChannelWebhookService>();
        services.AddOptions<ChannelPullOptions>().BindConfiguration(ChannelPullOptions.Section);
        services.AddSingleton<IStartupFilter, ChannelWebhookPathStartupFilter>();   // cất mã webhook khỏi đường dẫn TRƯỚC mọi middleware (R-16-06-3)
        services.AddHostedService<ChannelPullScheduler>();   // Pms:ChannelPull:Enabled (mặc định bật)

        // ── MOD-16 · F-16-04 / F-16-05 / F-16-08 Đồng bộ phòng trống + Nhật ký Hotel Link (module ChannelSync #51) ── không sở hữu bảng mới.
        // Dùng lại: repository kênh bán, IHotelLinkClient, IChannelConnectionStateStore, IChannelSyncLogWriter, IChannelPullRunner, IChannelOrderHoldView, IReservationAvailability, ChannelHotelScope.
        services.AddScoped<IChannelRoomNumbers, ChannelRoomNumbers>();   // MỘT hàm tính số đẩy cho job, màn và đẩy tay
        services.AddScoped<IChannelLinkSettingsReader, ChannelLinkSettingsReader>();
        services.AddScoped<IChannelInventoryReader, ChannelInventoryReader>();
        services.AddScoped<IChannelPushRunner, ChannelPushRunner>();
        services.AddScoped<IChannelAutoPush, ChannelAutoPush>();
        services.AddScoped<IChannelSyncCleaner, ChannelSyncCleaner>();
        services.AddScoped<IChannelStockQueue, ChannelStockQueue>();
        services.AddRoleService<IChannelSyncService, ChannelSyncService>(RepositoryRole.Operational);
        services.AddOptions<ChannelPushOptions>().BindConfiguration(ChannelPushOptions.Section);
        services.AddHostedService<ChannelPushScheduler>();   // Pms:ChannelPush:Enabled (mặc định bật)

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
