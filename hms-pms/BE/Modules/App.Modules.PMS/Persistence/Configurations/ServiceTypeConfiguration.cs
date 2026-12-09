using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="ServiceType"/> — bảng <c>dbo.ServiceType</c> (DDL: <c>_architecture/sql-table/ServiceType.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity; <c>Nature</c> / <c>PaymentKind</c> là enum <c>byte</c> nên EF ánh xạ <c>tinyint</c> mặc định
/// (<c>PaymentKind</c> kiểu <c>?</c> ⇒ cột NULL). Không khoá ngoại vật lý (A-60). KHÔNG đặt <c>HasDefaultValue</c> cho <c>Status</c>: bit mặc định 1 sẽ làm EF bỏ cột khi giá trị là <c>false</c> (CLR default) rồi DB điền 1 — mặc định do entity đặt.
/// <para><c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây (H1, A-84). CHECK <c>CK_ServiceType_*</c> của DDL là lưới an toàn cuối, mô hình EF không khai lại.</para>
/// </summary>
public sealed class ServiceTypeConfiguration : IEntityTypeConfiguration<ServiceType>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục duy nhất THƯỜNG (không lọc Status) theo CẶP — <c>(HotelId, Code)</c>, <c>(HotelId, Name)</c>: duy nhất vĩnh viễn trong khách sạn, tính cả bản ghi Ngừng sử dụng (R-02-09-4/5/6).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ServiceType> builder)
    {
        builder.ToTable("ServiceType", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_ServiceType_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_ServiceType_HotelId_Name");
        // Khoá lạc quan của lệnh Sửa (A-140 C2, CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
