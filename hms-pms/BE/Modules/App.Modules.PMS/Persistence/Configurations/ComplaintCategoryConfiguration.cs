using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="ComplaintCategory"/> — bảng <c>dbo.ComplaintCategory</c> (DDL: <c>_architecture/sql-table/ComplaintCategory.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity.
/// <para>Không khoá ngoại vật lý (A-60). KHÔNG đặt <c>HasDefaultValue</c> cho <c>Status</c>: bit mặc định 1 sẽ làm EF bỏ cột khi giá trị là <c>false</c> (CLR default) rồi DB điền 1 — mặc định do entity đặt.
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.</para>
/// </summary>
public sealed class ComplaintCategoryConfiguration : IEntityTypeConfiguration<ComplaintCategory>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục duy nhất THƯỜNG <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> (không lọc Status) — duy nhất vĩnh viễn THEO KHÁCH SẠN, tính cả bản ghi Ngừng sử dụng (DDL <c>UX_ComplaintCategory_HotelId_Code</c>, <c>UX_ComplaintCategory_HotelId_Name</c>; R-01-06-3/4, A-97).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ComplaintCategory> builder)
    {
        builder.ToTable("ComplaintCategory", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_ComplaintCategory_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_ComplaintCategory_HotelId_Name");

        // Khoá lạc quan của lệnh Sửa (A-140 C2): UPDATE / DELETE ... WHERE UpdatedDate = <mốc đã nạp> (NULL ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE (khuôn ShiftDefinitionConfiguration).
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
