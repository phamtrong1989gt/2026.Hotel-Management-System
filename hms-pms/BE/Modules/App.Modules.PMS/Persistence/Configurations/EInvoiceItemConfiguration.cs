using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceItem"/> — bảng <c>dbo.EInvoiceItem</c> (DDL: <c>_architecture/sql-table/EInvoiceItem.sql</c>); không khoá ngoại vật lý (A-60). Module #34 sở hữu.</summary>
public sealed class EInvoiceItemConfiguration : IEntityTypeConfiguration<EInvoiceItem>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceItem> builder)
    {
        builder.ToTable("EInvoiceItem", "dbo");

        builder.Property(x => x.LineNo).HasColumnName("LineNo");
        builder.HasIndex(x => new { x.EInvoiceId, x.LineNo }).IsUnique().HasDatabaseName("UX_EInvoiceItem_EInvoiceId_LineNo");
        builder.HasIndex(x => x.TransactionId).HasDatabaseName("IX_EInvoiceItem_TransactionId");
    }
}
