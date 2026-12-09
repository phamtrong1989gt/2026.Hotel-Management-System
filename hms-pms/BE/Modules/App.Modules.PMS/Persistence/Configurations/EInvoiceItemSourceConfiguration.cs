using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceItemSource"/> — bảng <c>dbo.EInvoiceItemSource</c> (DDL: <c>_architecture/sql-table/EInvoiceItemSource.sql</c>); không khoá ngoại vật lý (A-60). Module #34 sở hữu.</summary>
public sealed class EInvoiceItemSourceConfiguration : IEntityTypeConfiguration<EInvoiceItemSource>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceItemSource> builder)
    {
        builder.ToTable("EInvoiceItemSource", "dbo");

        builder.HasIndex(x => new { x.EInvoiceItemId, x.TransactionId }).IsUnique().HasDatabaseName("UX_EInvoiceItemSource_EInvoiceItemId_TransactionId");
        builder.HasIndex(x => x.EInvoiceId).HasDatabaseName("IX_EInvoiceItemSource_EInvoiceId");
        builder.HasIndex(x => x.TransactionId).HasDatabaseName("IX_EInvoiceItemSource_TransactionId");
    }
}
