using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Zone"/> — bảng <c>dbo.Zone</c> (DDL: <c>_architecture/sql-table/Zone.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity; <c>Type</c> là enum <c>byte</c> ⇒ cột <c>tinyint</c>.
/// <para>Không khoá ngoại vật lý (A-60). KHÔNG đặt <c>HasDefaultValue</c> cho <c>Status</c> / <c>Type</c>: mặc định của DDL (bit 1, tinyint 3) sẽ làm EF bỏ cột khi giá trị là mặc định CLR (<c>false</c> / <c>Hotel = 0</c>) rồi DB điền giá trị khác — mặc định do entity đặt.
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.</para>
/// </summary>
public sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục duy nhất THƯỜNG <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> (không lọc Status) — duy nhất vĩnh viễn THEO KHÁCH SẠN, tính cả bản ghi Ngừng sử dụng (DDL <c>UX_Zone_HotelId_Code</c>, <c>UX_Zone_HotelId_Name</c>; R-02-02-4/5).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.ToTable("Zone", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_Zone_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_Zone_HotelId_Name");
        // Khoá lạc quan của lệnh Sửa (A-140 C2, CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
