using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceTaxLookupSource"/> — bảng <c>dbo.EInvoiceTaxLookupSource</c> (DDL: <c>_architecture/sql-table/EInvoiceTaxLookupSource.sql</c>). Bảng dùng chung, không <c>HotelId</c>.</summary>
public sealed class EInvoiceTaxLookupSourceConfiguration : IEntityTypeConfiguration<EInvoiceTaxLookupSource>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceTaxLookupSource> builder) => builder.ToTable("EInvoiceTaxLookupSource", "dbo");
}
