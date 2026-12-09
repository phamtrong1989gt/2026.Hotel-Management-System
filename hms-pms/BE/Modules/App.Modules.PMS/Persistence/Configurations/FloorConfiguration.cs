using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Floor"/> — bảng <c>dbo.Floor</c> (DDL: <c>_architecture/sql-table/Floor.sql</c>), do MOD-02 F03 sở hữu; ở module Khu vực chỉ đủ để đếm <c>ZoneId</c> (luật B1–B2). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity.
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class FloorConfiguration : IEntityTypeConfiguration<Floor>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL — duy nhất <c>(HotelId, Code)</c> và <c>(HotelId, ZoneId, Name)</c>, cùng <c>IX_Floor_ZoneId</c> phục vụ đếm tham chiếu khu vực (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Floor> builder)
    {
        builder.ToTable("Floor", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_Floor_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.ZoneId, x.Name }).IsUnique().HasDatabaseName("UX_Floor_HotelId_ZoneId_Name");
        builder.HasIndex(x => x.ZoneId).HasDatabaseName("IX_Floor_ZoneId");   // đếm tham chiếu khi xoá / ngừng khu vực (F-02-02, DC-12)
        // Khoá lạc quan của lệnh Sửa (A-140 C2, CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
