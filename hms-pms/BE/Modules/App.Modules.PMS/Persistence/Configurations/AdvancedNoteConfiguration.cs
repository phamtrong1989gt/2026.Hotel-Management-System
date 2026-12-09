using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="AdvancedNote"/> — bảng <c>dbo.AdvancedNote</c> (DDL: <c>_architecture/sql-table/AdvancedNote.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity; cột <c>Type</c> là <c>tinyint NULL</c> (enum <c>byte</c> cho phép trống).
/// <para>Không khoá ngoại vật lý (A-60). KHÔNG đặt <c>HasDefaultValue</c> cho <c>Status</c>: bit mặc định 1 sẽ làm EF bỏ cột khi giá trị là <c>false</c> (CLR default) rồi DB điền 1 — mặc định do entity đặt. Các ràng buộc CHECK của DDL (<c>CK_AdvancedNote_*</c>) ở CSDL, không khai ở model.
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.</para>
/// </summary>
public sealed class AdvancedNoteConfiguration : IEntityTypeConfiguration<AdvancedNote>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục duy nhất THƯỜNG <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> (không lọc Status) — duy nhất vĩnh viễn THEO KHÁCH SẠN, tính cả bản ghi Ngừng sử dụng (DDL <c>UX_AdvancedNote_HotelId_Code</c>, <c>UX_AdvancedNote_HotelId_Name</c>; BR-M01-002/004; A-97).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<AdvancedNote> builder)
    {
        builder.ToTable("AdvancedNote", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_AdvancedNote_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_AdvancedNote_HotelId_Name");

        // Khoá lạc quan của lệnh Sửa (A-140 C2): UPDATE / DELETE ... WHERE UpdatedDate = <mốc đã nạp> (NULL ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE (khuôn ShiftDefinitionConfiguration).
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
