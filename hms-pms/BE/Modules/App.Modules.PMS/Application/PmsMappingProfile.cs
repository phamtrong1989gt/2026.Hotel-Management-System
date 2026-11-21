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
    }
}
