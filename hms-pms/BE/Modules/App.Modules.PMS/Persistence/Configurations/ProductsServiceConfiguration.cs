using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="ProductsService"/> — bảng <c>dbo.ProductsService</c> (DDL: <c>_architecture/sql-table/ProductsService.sql</c>), do F-02-11 sở hữu; ở module Dịch vụ chỉ đủ để đếm / xoá theo <c>ServiceId</c> (luật B1–B2). Không khoá ngoại vật lý (A-60).
/// </summary>
public sealed class ProductsServiceConfiguration : IEntityTypeConfiguration<ProductsService>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính tổ hợp <c>(ProductId, ServiceId)</c> và chỉ mục <c>IX_ProductsService_ServiceId</c> (đếm / xoá theo dịch vụ — R-02-10-20/37).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ProductsService> builder)
    {
        builder.ToTable("ProductsService", "dbo");

        builder.HasKey(x => new { x.ProductId, x.ServiceId }).HasName("PK_ProductsService");
        builder.HasIndex(x => x.ServiceId).HasDatabaseName("IX_ProductsService_ServiceId");
    }
}
