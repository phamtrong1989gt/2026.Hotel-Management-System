using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceProviderRef"/> — bảng <c>dbo.EInvoiceProviderRef</c> (DDL: <c>_architecture/sql-table/EInvoiceProviderRef.sql</c>); không khoá ngoại vật lý (A-60). Bảng dùng chung (B2), chỉ ghi thêm.</summary>
public sealed class EInvoiceProviderRefConfiguration : IEntityTypeConfiguration<EInvoiceProviderRef>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceProviderRef> builder)
    {
        builder.ToTable("EInvoiceProviderRef", "dbo");

        builder.HasIndex(x => new { x.EInvoiceId, x.RefKey }).IsUnique().HasDatabaseName("UX_EInvoiceProviderRef_EInvoiceId_RefKey");
    }
}
