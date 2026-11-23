using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Mapster;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình ánh xạ (Mapster <see cref="IRegister"/>) của module PMS — lõi quét assembly này qua <c>AddCoreMapping(projectMappers)</c> ở <c>ModuleServiceExtensions.AddAppModules</c>; module KHÔNG tự đăng ký.
/// <para>Luật lõi: <c>RequireExplicitMapping = true</c> — cặp nào dùng ở <c>_mapper.Map</c> / <c>StatusOk</c> / <c>WithSearchPaged</c> / gói categoryData đều PHẢI khai ở đây. Mỗi module nghiệp vụ thêm MỘT khối dưới (điểm nối dùng chung).</para>
/// </summary>
public class PmsMappingProfile : IRegister
{
    /// <summary>
    /// Hàm làm gì: khai các cặp ánh xạ của module PMS. Tham số: <paramref name="config"/> — cấu hình Mapster của lõi. Trả về: không. Tác dụng phụ: thêm cặp vào <paramref name="config"/>.
    /// </summary>
    /// <param name="config">Cấu hình ánh xạ toàn cục do lõi dựng.</param>
    public void Register(TypeAdapterConfig config)
    {
        // ── GuestClass (MOD-01 · F-01-02) ──
        config.NewConfig<GuestClass, GuestClassDTO>();
        config.NewConfig<GuestClass, MinGuestClassDTO>();   // DtoTypeName của [CategorySql] — gói categoryData.GuestClasses (bắt buộc, gate CategorySqlMappingCoverage)
        // Cột kiểm toán do dịch vụ điền (R-01-02-15), lệnh không mang các trường đó nên Mapster để nguyên; Note do dịch vụ chuẩn hoá ("" → NULL) sau khi ánh xạ.
        config.NewConfig<CreateGuestClassCommand, GuestClass>();
        config.NewConfig<EditGuestClassCommand, GuestClass>();

        // ── Unit (MOD-01 · F-01-03, module MeasureUnit) ──
        config.NewConfig<Unit, UnitDTO>();
        config.NewConfig<Unit, MinUnitDTO>();   // DtoTypeName của [CategorySql] — gói categoryData.Units (bắt buộc, gate CategorySqlMappingCoverage)
        // Cột kiểm toán do dịch vụ điền (R-01-03-15), lệnh không mang các trường đó nên Mapster để nguyên. ConfirmUnitRename (chỉ ở EditUnitCommand) không có thuộc tính đích ở Unit ⇒ không được ánh xạ / lưu (R-01-03-12).
        config.NewConfig<CreateUnitCommand, Unit>();
        config.NewConfig<EditUnitCommand, Unit>();

        // ── BookingStatus (MOD-01 · F-01-04) ──
        config.NewConfig<BookingStatus, BookingStatusDTO>();
        config.NewConfig<BookingStatus, MinBookingStatusDTO>();   // DtoTypeName của [CategorySql] — gói categoryData.BookingStatuses (bắt buộc, gate CategorySqlMappingCoverage)
        // Cột kiểm toán do dịch vụ điền (R-01-04-13), lệnh không mang các trường đó nên Mapster để nguyên. KHÔNG có trường chỉ-ở-lệnh (không luật xác nhận đổi tên).
        config.NewConfig<CreateBookingStatusCommand, BookingStatus>();
        config.NewConfig<EditBookingStatusCommand, BookingStatus>();

        // ── ComplaintCategory (MOD-01 · F-01-06) ──
        config.NewConfig<ComplaintCategory, ComplaintCategoryDTO>();
        config.NewConfig<ComplaintCategory, MinComplaintCategoryDTO>();   // DtoTypeName của [CategorySql] — gói categoryData.ComplaintCategories (bắt buộc, gate CategorySqlMappingCoverage)
        // Cột kiểm toán do dịch vụ điền (R-01-06-12), lệnh không mang các trường đó nên Mapster để nguyên. KHÔNG có trường chỉ-ở-lệnh (không luật xác nhận đổi tên).
        config.NewConfig<CreateComplaintCategoryCommand, ComplaintCategory>();
        config.NewConfig<EditComplaintCategoryCommand, ComplaintCategory>();

        // ── Payment (MOD-01 · F-01-07, module PaymentMethod) ──
        config.NewConfig<Payment, PaymentDTO>();
        config.NewConfig<Payment, MinPaymentDTO>();   // DtoTypeName của [CategorySql] — gói categoryData.Payments (bắt buộc, gate CategorySqlMappingCoverage)
        // Cột kiểm toán do dịch vụ điền (R-01-07-14), lệnh không mang các trường đó nên Mapster để nguyên. KHÔNG có trường chỉ-ở-lệnh (không luật xác nhận đổi tên).
        config.NewConfig<CreatePaymentCommand, Payment>();
        config.NewConfig<EditPaymentCommand, Payment>();

        // ── Hotel (MOD-02 · F-02-01, module Hotel) ──
        // CHỈ chiều đọc Hotel → HotelDTO (SearchPaged / GetById / Export / K77). Lệnh Thêm / Sửa KHÔNG ánh xạ bằng Mapster mà ghi bằng HotelFieldMapper (viết tay): ô trống của sáu cột NOT NULL có DEFAULT phải lưu MẶC ĐỊNH (R-02-01-13) —
        // Mapster sẽ lặng lẽ gán 0 khi nguồn int? là null — và ChannelSyncEnabled / ChannelSyncChangedAt / DepartmentMappingId / Status / hai mức mặc định KHÔNG bao giờ được gắn từ lệnh Thêm (R-02-01-40). ConfirmWarnings / ConfirmDeactivate / InitialBusinessDate /
        // ChannelSyncReason chỉ ở lệnh, không có thuộc tính đích ở Hotel nên không lưu. TaxAndServiceCharge: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp (Warehouse có DTO từ module #14 — xem khối «Warehouse» cuối tệp).
        config.NewConfig<Hotel, HotelDTO>();

        // ── ServiceType (MOD-02 · F-02-09, module ServiceType #13; THEO KHÁCH SẠN) ──
        config.NewConfig<ServiceType, ServiceTypeDTO>();
        config.NewConfig<ServiceType, MinServiceTypeDTO>();   // KHÔNG dùng cho categoryData (entity theo khách sạn — A-84 mục 3); dành cho API có phạm vi của module Dịch vụ (#15)
        // Cột kiểm toán do dịch vụ điền (R-02-09-20) và HotelId do repository có phạm vi đặt (A-83) — lệnh không mang các trường đó nên Mapster để nguyên. Ba trường Nature / RequireRoom / Status của lệnh là kiểu «chưa chọn» (`?` + [Required]) nên gán TƯỜNG MINH .Value
        // (dịch vụ đã kiểm có giá trị trước khi ánh xạ) — không để Mapster tự đổi kiểu rỗng sang giá trị mặc định lặng lẽ; PaymentKind cùng kiểu `?` ở hai phía nên null ghi đè đúng (đổi Thanh toán → Doanh thu xoá Loại thanh toán).
        config.NewConfig<CreateServiceTypeCommand, ServiceType>()
            .Map(dest => dest.Nature, src => src.Nature!.Value)
            .Map(dest => dest.RequireRoom, src => src.RequireRoom!.Value);
        config.NewConfig<EditServiceTypeCommand, ServiceType>()
            .Map(dest => dest.Nature, src => src.Nature!.Value)
            .Map(dest => dest.RequireRoom, src => src.RequireRoom!.Value)
            .Map(dest => dest.Status, src => src.Status!.Value);

        // ── Zone (MOD-02 · F-02-02, module Zone #8; THEO KHÁCH SẠN) ──
        // KHÔNG MinZoneDTO / categoryData (entity theo khách sạn — A-84 mục 3). Cột kiểm toán do dịch vụ điền (R-02-02-16) và HotelId do repository có phạm vi đặt (A-83) — lệnh không mang các trường đó nên Mapster để nguyên.
        // Type / Status của lệnh SỬA là kiểu «chưa chọn» (`?` + [Required]) nên gán TƯỜNG MINH .Value (dịch vụ đã kiểm có giá trị trước khi ánh xạ) — không để Mapster tự đổi kiểu rỗng sang giá trị mặc định lặng lẽ. Floor / Room: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp.
        config.NewConfig<Zone, ZoneDTO>();
        config.NewConfig<CreateZoneCommand, Zone>();
        config.NewConfig<EditZoneCommand, Zone>()
            .Map(dest => dest.Type, src => src.Type!.Value)
            .Map(dest => dest.Status, src => src.Status!.Value);

        // ── RoomType (MOD-02 · F-02-04, module RoomType #10; THEO KHÁCH SẠN) ──
        config.NewConfig<RoomType, RoomTypeDTO>();
        config.NewConfig<RoomType, MinRoomTypeDTO>();   // KHÔNG dùng cho categoryData (entity theo khách sạn — A-84 mục 3); dành cho API có phạm vi của module Phòng / Đặt phòng / Bảng giá
        // Cột kiểm toán do dịch vụ điền (R-02-04-15) và HotelId do repository có phạm vi đặt (A-83) — lệnh không mang các trường đó nên Mapster để nguyên. GuestNumber / Order của lệnh là `int?` (+ [Required] + [Range]) và Status của lệnh SỬA là `bool?`
        // nên gán TƯỜNG MINH .Value (dịch vụ đã kiểm có giá trị trước khi ánh xạ) — không để Mapster tự đổi kiểu rỗng sang 0 / mặc định lặng lẽ. Room · ReservationRoom · RoomMoveHistory · TicketPrice* · NightAuditAvailability: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp.
        config.NewConfig<CreateRoomTypeCommand, RoomType>()
            .Map(dest => dest.GuestNumber, src => src.GuestNumber!.Value)
            .Map(dest => dest.Order, src => src.Order!.Value);
        config.NewConfig<EditRoomTypeCommand, RoomType>()
            .Map(dest => dest.GuestNumber, src => src.GuestNumber!.Value)
            .Map(dest => dest.Order, src => src.Order!.Value)
            .Map(dest => dest.Status, src => src.Status!.Value);

        // ── AdvancedNote (MOD-01 · F-01-05, module AdvancedNote #4; DÙNG CHUNG, KHÔNG HotelId) ──
        config.NewConfig<AdvancedNote, AdvancedNoteDTO>();
        config.NewConfig<AdvancedNote, MinAdvancedNoteDTO>();   // DtoTypeName của [CategorySql] — gói categoryData.AdvancedNotes (bắt buộc, gate CategorySqlMappingCoverage)
        // Cột kiểm toán do dịch vụ điền (R-01-05-15), lệnh không mang các trường đó nên Mapster để nguyên. Type của lệnh là `EAdvancedNoteType?` ở cả hai phía (trống ghi đè NULL đúng — «Chưa phân loại»); Status của lệnh SỬA là `bool?` (+ [Required])
        // nên gán TƯỜNG MINH .Value (dịch vụ đã kiểm có giá trị trước khi ánh xạ) — không để Mapster tự đổi kiểu rỗng sang mặc định lặng lẽ. KHÔNG có trường chỉ-ở-lệnh. RoomAdvancedNote: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp.
        config.NewConfig<CreateAdvancedNoteCommand, AdvancedNote>();
        config.NewConfig<EditAdvancedNoteCommand, AdvancedNote>()
            .Map(dest => dest.Status, src => src.Status!.Value);

        // ── Floor (MOD-02 · F-02-03, module Floor #9; THEO KHÁCH SẠN) ──
        // KHÔNG MinFloorDTO / categoryData (entity theo khách sạn — A-84 mục 3); ô chọn tầng của module Phòng là việc của module đó. Cột kiểm toán do dịch vụ điền (R-02-03-16) và HotelId do repository có phạm vi đặt (A-83) — lệnh không mang các trường đó nên Mapster để nguyên.
        // ZoneName của FloorDTO không có nguồn ở entity — do dịch vụ gắn theo lô (decisions #13). ZoneId / Order của lệnh THÊM là `int?` (+ [Required]) và Order / Status của lệnh SỬA là `int?` / `bool?` nên gán TƯỜNG MINH .Value (dịch vụ đã kiểm có giá trị trước khi ánh xạ)
        // — không để Mapster tự đổi kiểu rỗng sang 0 / mặc định lặng lẽ. Lệnh SỬA KHÔNG có ZoneId (bất biến — R-02-03-2) nên ánh xạ không thể đổi Floor.ZoneId. Room: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp.
        config.NewConfig<Floor, FloorDTO>();
        config.NewConfig<CreateFloorCommand, Floor>()
            .Map(dest => dest.ZoneId, src => src.ZoneId!.Value)
            .Map(dest => dest.Order, src => src.Order!.Value);
        config.NewConfig<EditFloorCommand, Floor>()
            .Map(dest => dest.Order, src => src.Order!.Value)
            .Map(dest => dest.Status, src => src.Status!.Value);

        // ── Room (MOD-02 · F-02-05, module Room #11; THEO KHÁCH SẠN) ──
        // Chỉ chiều thực thể → DTO (dịch vụ gán tên khu vực / tầng / loại phòng theo lô, số tham chiếu và người tạo / sửa). Lệnh Thêm / Sửa KHÔNG ánh xạ bằng Mapster: dịch vụ gán TƯỜNG MINH từng trường (kiểu «chưa chọn» int? / bool? ⇒ không để Mapster đổi kiểu rỗng sang 0 / mặc định lặng lẽ),
        // HousekeepingStatus / HousekeepingNote / HousekeepingUpdatedAt KHÔNG bao giờ được ghi từ MOD-02 sau khi tạo (R-02-05-7).
        config.NewConfig<Room, RoomDTO>();

        // ── RoomBlock (MOD-02 · F-02-06, module RoomBlock #12; THEO KHÁCH SẠN) ──
        // Chỉ chiều thực thể → DTO (State / EffectiveFrom / EffectiveTo / IsOverdue là cột TÍNH RA do dịch vụ gán bằng RoomBlockRules — R-02-06-22 / 23; người tạo / sửa gắn bằng IUserMappingService). Lệnh khoá / gia hạn / đóng KHÔNG ánh xạ bằng Mapster:
        // dịch vụ gán TƯỜNG MINH từng trường (kiểu «chưa chọn» `?` ⇒ không để Mapster đổi kiểu rỗng sang 0 / OutOfOrder lặng lẽ — lessons #13); HotelId do repository có phạm vi đóng dấu (A-83). CommandRequest: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp.
        config.NewConfig<RoomBlock, RoomBlockDTO>();

        // ── Warehouse (MOD-02 · F-02-16, module Warehouse #14; THEO KHÁCH SẠN) ──
        // KHÔNG MinWarehouseDTO / categoryData (entity theo khách sạn — A-84 mục 3); ô chọn kho của Dịch vụ / MOD-08 / MOD-12 là việc của module dùng. Cột kiểm toán do dịch vụ điền (R-02-16-17) và HotelId do repository có phạm vi đặt (A-83) — lệnh không mang các trường đó nên Mapster để nguyên.
        // Cột trạng thái tên IsActive (KHÔNG Status — R-02-16-10): IsActive của lệnh SỬA là `bool?` (+ [Required]) nên gán TƯỜNG MINH .Value (dịch vụ đã kiểm có giá trị trước khi ánh xạ) — không để Mapster tự đổi kiểu rỗng sang mặc định lặng lẽ.
        // StockCount / StockMovement / StockTransfer / TransactionItem: chỉ model + repository để đếm, KHÔNG DTO ⇒ không khai cặp.
        config.NewConfig<Warehouse, WarehouseDTO>();
        config.NewConfig<CreateWarehouseCommand, Warehouse>();
        config.NewConfig<EditWarehouseCommand, Warehouse>()
            .Map(dest => dest.IsActive, src => src.IsActive!.Value);

        // ── Service (MOD-02 · F-02-10, module Service #15; THEO KHÁCH SẠN) ──
        // KHÔNG MinServiceDTO / categoryData (entity theo khách sạn — A-84 mục 3). Chiều đọc Service → ServiceDTO: các thuộc tính phẳng ServiceTypeName / UnitName / WarehouseName / Nature / PaymentKind / RequireRoom và ba nhãn
        // (IsNotYetValid / IsExpired / NoProduct) KHÔNG có nguồn ở entity — do dịch vụ gắn theo lô (không N+1). Lệnh Thêm / Sửa KHÔNG ánh xạ bằng Mapster mà dịch vụ dựng entity TƯỜNG MINH sau khi chuẩn hoá theo Nature của loại cha
        // (R-02-10-7: Payment ép Price / TaxRate / ServiceCharge / IsNET / BillType… bất kể giá trị gửi lên) — không để Mapster tự đổi kiểu rỗng sang 0 / mặc định lặng lẽ.
        config.NewConfig<Service, ServiceDTO>();

        // ── TaxAndServiceCharge (MOD-02 · F-02-13, module TaxAndServiceCharge #17; THEO KHÁCH SẠN) ──
        // CHỈ chiều đọc TaxAndServiceCharge → TaxAndServiceChargeDTO (IsHotelDefault KHÔNG có nguồn ở entity — dịch vụ tính từ Hotel.DefaultTaxRate / DefaultServiceCharge, R-02-13-10). KHÔNG MinDTO / categoryData (entity theo khách sạn — A-84 mục 3).
        // Lệnh Thêm / Sửa KHÔNG ánh xạ bằng Mapster: Type / Percentage (cả hai lệnh) và Status (lệnh Sửa) là kiểu «chưa chọn» (`?` + [Required]) nên dịch vụ gán TƯỜNG MINH sau khi kiểm miền — không để Mapster tự đổi kiểu rỗng sang 0 / Thuế / mặc định lặng lẽ (lessons #13). HotelId do repository có phạm vi đặt (A-83).
        config.NewConfig<TaxAndServiceCharge, TaxAndServiceChargeDTO>();

        // ── HotelServiceBinding (MOD-02 · F-02-12, module HotelServiceBinding; THEO KHÁCH SẠN, khoá tổ hợp) ──
        // DTO của bảng sáu dòng do dịch vụ dựng tay (ghép dịch vụ đã gán); ProductsService / TimeSystem / Transaction / PartnerReceipt: chỉ model + repository, KHÔNG DTO ⇒ không khai cặp.
        // ── PartnerGroup (MOD-03 · F-03-01, module PartnerGroup #18; THEO KHÁCH SẠN) ──
        // KHÔNG MinPartnerGroupDTO / categoryData (entity theo khách sạn — A-84 mục 3). HotelName của PartnerGroupDTO KHÔNG có nguồn ở entity — dịch vụ gắn theo lô. Cột kiểm toán do dịch vụ điền (R-03-01-18) và HotelId do repository có phạm vi đặt (A-83):
        // lệnh Thêm / Sửa mang HotelId chỉ để ĐỐI CHIẾU (A-88) nên Ignore — KHÔNG BAO GIỜ ghi vào entity. IsOta / Status của lệnh SỬA là `bool?` + [Required] nên gán TƯỜNG MINH .Value (dịch vụ đã kiểm có giá trị) — không để Mapster tự đổi kiểu rỗng sang mặc định lặng lẽ (lessons #13).
        // Partner: chỉ model + repository (chi-doc để đếm PartnerGroupId), KHÔNG DTO ⇒ không ánh xạ.
        config.NewConfig<PartnerGroup, PartnerGroupDTO>();
        config.NewConfig<CreatePartnerGroupCommand, PartnerGroup>()
            .Ignore(dest => dest.HotelId);
        config.NewConfig<EditPartnerGroupCommand, PartnerGroup>()
            .Ignore(dest => dest.HotelId)
            .Map(dest => dest.IsOta, src => src.IsOta!.Value)
            .Map(dest => dest.Status, src => src.Status!.Value);

        // ── ShiftDefinition (MOD-10 · F-10-09, module ShiftDefinition #25; THEO KHÁCH SẠN) ──
        // CHỈ chiều đọc ShiftDefinition → ShiftDefinitionDTO: giờ đổi sang chuỗi «HH:mm» (văn hoá bất biến — KHÔNG để Mapster đổi TimeOnly → chuỗi theo văn hoá máy chủ) và IsOvernight (TÍNH RA, R-10-09-7); UsedCount KHÔNG có nguồn ở entity — dịch vụ gắn theo lô (R-10-09-12); người tạo / sửa gắn bằng IUserMappingService.
        // Lệnh Thêm / Sửa KHÔNG ánh xạ bằng Mapster: dịch vụ gán TƯỜNG MINH từng trường (Order / ExpectedUpdatedDate là kiểu «chưa chọn»  ⇒ không để Mapster đổi kiểu rỗng sang 0 lặng lẽ — lessons #13); HotelId do repository có phạm vi đặt (A-83). Shift: chỉ model + repository (chi-doc đếm ShiftDefinitionId), KHÔNG DTO ⇒ không ánh xạ.
        config.NewConfig<ShiftDefinition, ShiftDefinitionDTO>()
            .Map(dest => dest.StartTime, src => src.StartTime.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture))
            .Map(dest => dest.EndTime, src => src.EndTime.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture))
            .Map(dest => dest.IsOvernight, src => src.EndTime < src.StartTime);

    }
}
