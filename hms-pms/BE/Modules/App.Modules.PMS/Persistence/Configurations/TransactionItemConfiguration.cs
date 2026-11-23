using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TransactionItem"/> — bảng <c>dbo.TransactionItem</c> (DDL: <c>_architecture/sql-table/TransactionItem.sql</c>), do MOD-08 sở hữu; ở module Warehouse chỉ đủ để đếm <c>WarehouseId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Độ dài / độ chính xác cột lấy từ <c>[MaxLength]</c> / <c>[Precision]</c> trên entity. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TransactionItemConfiguration : IEntityTypeConfiguration<TransactionItem>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và ba chỉ mục thường của DDL — trong đó <c>IX_TransactionItem_WarehouseId</c> phục vụ đếm tham chiếu kho (R-02-16-12/14, DC-12); hàng <c>WarehouseId</c> NULL không tính.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TransactionItem> builder)
    {
        builder.ToTable("TransactionItem", "dbo");

        builder.HasIndex(x => x.TransactionId).HasDatabaseName("IX_TransactionItem_TransactionId");
        builder.HasIndex(x => x.ProductId).HasDatabaseName("IX_TransactionItem_ProductId");
        builder.HasIndex(x => x.WarehouseId).HasDatabaseName("IX_TransactionItem_WarehouseId");   // đếm tham chiếu kho (module #14, DC-12)
    }
}
