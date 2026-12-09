using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceTaxSummary"/> — bảng <c>dbo.EInvoiceTaxSummary</c> (DDL: <c>_architecture/sql-table/EInvoiceTaxSummary.sql</c>); không khoá ngoại vật lý (A-60). Module #34 sở hữu.</summary>
public sealed class EInvoiceTaxSummaryConfiguration : IEntityTypeConfiguration<EInvoiceTaxSummary>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceTaxSummary> builder)
    {
        builder.ToTable("EInvoiceTaxSummary", "dbo");

        builder.HasIndex(x => new { x.EInvoiceId, x.TaxRateType }).IsUnique().HasDatabaseName("UX_EInvoiceTaxSummary_EInvoiceId_TaxRateType");
    }
}
