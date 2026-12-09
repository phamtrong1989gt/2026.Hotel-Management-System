using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceProviderLog"/> — bảng <c>dbo.EInvoiceProviderLog</c> (DDL: <c>_architecture/sql-table/EInvoiceProviderLog.sql</c>); không khoá ngoại vật lý (A-60). Bảng dùng chung (B2), chỉ ghi thêm.</summary>
public sealed class EInvoiceProviderLogConfiguration : IEntityTypeConfiguration<EInvoiceProviderLog>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceProviderLog> builder)
    {
        builder.ToTable("EInvoiceProviderLog", "dbo");

        builder.Property(x => x.RequestPayload);    // nvarchar(max) NULL
        builder.Property(x => x.ResponsePayload);   // nvarchar(max) NULL
        builder.HasIndex(x => new { x.EInvoiceId, x.CreatedDate }).HasDatabaseName("IX_EInvoiceProviderLog_EInvoiceId_CreatedDate");
        builder.HasIndex(x => new { x.HotelId, x.CreatedDate }).HasDatabaseName("IX_EInvoiceProviderLog_HotelId_CreatedDate");
    }
}
