using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Service"/> — bảng <c>dbo.Service</c> (DDL: <c>_architecture/sql-table/Service.sql</c>), do MOD-02 sở hữu; ở đây chỉ đủ để module MeasureUnit đếm <c>UnitId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>tinyint</c> <c>BillType</c> ánh xạ enum <c>byte</c> mặc định của EF; cột <c>date</c> ánh xạ <c>DateOnly</c>.
/// </summary>
public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và năm chỉ mục của DDL (duy nhất Mã / Tên theo khách sạn; loại dịch vụ; đếm tham chiếu đơn vị tính DC-12; kho).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Service", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_Service_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_Service_HotelId_Name");
        builder.HasIndex(x => x.ServiceTypeId).HasDatabaseName("IX_Service_ServiceTypeId");
        builder.HasIndex(x => x.UnitId).HasDatabaseName("IX_Service_UnitId");   // đếm tham chiếu khi xoá / đổi tên đơn vị tính (MOD-01, DC-12); hàng NULL không tính
        builder.HasIndex(x => x.WarehouseId).HasDatabaseName("IX_Service_WarehouseId");

        // Khoá lạc quan của Sửa / Đổi giá dịch vụ (A-140 C2 / A-141, dev chốt theo đề xuất reviewer 2026-12-03 — A-142): người khác ghi chen giữa lúc nạp và lúc lưu ⇒ UPDATE / DELETE chạm 0 dòng ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE.
        // EF đưa token này vào WHERE của MỌI UPDATE / DELETE bảng Service — không đổi lược đồ CSDL. Hiện chỉ module Dịch vụ ghi bảng này (Sửa · Đổi giá · Xoá · 5 lô; Nhập Excel và dữ liệu mặc định khi tạo khách sạn chỉ THÊM).
        // LUẬT cho mọi nơi ghi Service về sau: nạp bản theo dõi SAU khi khoá hàng, hoặc bắt DbUpdateConcurrencyException (cùng luật Room decisions #30).
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
