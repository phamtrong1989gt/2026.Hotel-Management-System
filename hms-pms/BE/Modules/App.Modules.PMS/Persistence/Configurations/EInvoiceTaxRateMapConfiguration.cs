using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="EInvoiceTaxRateMap"/> — bảng <c>dbo.EInvoiceTaxRateMap</c> (DDL: <c>_architecture/sql-table/EInvoiceTaxRateMap.sql</c>). Không khoá ngoại vật lý (A-60).
/// </summary>
public sealed class EInvoiceTaxRateMapConfiguration : IEntityTypeConfiguration<EInvoiceTaxRateMap>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất (khách sạn, mức thuế) (R-09-05-4). Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceTaxRateMap> builder)
    {
        builder.ToTable("EInvoiceTaxRateMap", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.TaxRate }).IsUnique().HasDatabaseName("UX_EInvoiceTaxRateMap_HotelId_TaxRate");

        // Khoá lạc quan của lệnh Sửa (A-145 — dev chốt, CatalogEditStamp): UPDATE / DELETE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — ghi chen ⇒ DbUpdateConcurrencyException ⇒ đọc lại: còn ⇒ ERR-STATE, mất ⇒ NOT_FOUND.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
