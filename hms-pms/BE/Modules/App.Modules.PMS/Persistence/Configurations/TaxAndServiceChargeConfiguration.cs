using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TaxAndServiceCharge"/> — bảng <c>dbo.TaxAndServiceCharge</c> (DDL: <c>_architecture/sql-table/TaxAndServiceCharge.sql</c>), do MOD-02 F13 sở hữu; ở module Hotel chỉ đủ để K77 ghi ba mức mặc định và hai ô mức mặc định đọc.
/// Cột <c>Type</c> là <c>tinyint</c> (enum <c>byte</c> mặc định của EF); <c>Percentage</c> là <c>decimal(5,3)</c>. Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TaxAndServiceChargeConfiguration : IEntityTypeConfiguration<TaxAndServiceCharge>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, độ chính xác phần trăm và chỉ mục duy nhất <c>(HotelId, Type, Percentage)</c> (DDL <c>UX_TaxAndServiceCharge_HotelId_Type_Percentage</c>, OQ-M02-008).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TaxAndServiceCharge> builder)
    {
        builder.ToTable("TaxAndServiceCharge", "dbo");
        // Khoá lạc quan của lệnh Sửa (A-140 C2, CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();

        builder.Property(x => x.Percentage).HasPrecision(5, 3);
        builder.HasIndex(x => new { x.HotelId, x.Type, x.Percentage }).IsUnique().HasDatabaseName("UX_TaxAndServiceCharge_HotelId_Type_Percentage");
    }
}
