using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StockTransfer"/> — bảng <c>dbo.StockTransfer</c> (DDL: <c>_architecture/sql-table/StockTransfer.sql</c>), do MOD-12 sở hữu; ở module Warehouse chỉ đủ để đếm <c>FromWarehouseId</c> + <c>ToWarehouseId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục thường của DDL — trong đó <c>IX_StockTransfer_FromWarehouseId</c> / <c>IX_StockTransfer_ToWarehouseId</c> phục vụ đếm tham chiếu kho (R-02-16-12/14, DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("StockTransfer", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Date }).HasDatabaseName("IX_StockTransfer_HotelId_Date");
        builder.HasIndex(x => x.ProductId).HasDatabaseName("IX_StockTransfer_ProductId");
        builder.HasIndex(x => x.FromWarehouseId).HasDatabaseName("IX_StockTransfer_FromWarehouseId");   // đếm tham chiếu kho nguồn (module #14, DC-12)
        builder.HasIndex(x => x.ToWarehouseId).HasDatabaseName("IX_StockTransfer_ToWarehouseId");       // đếm tham chiếu kho đích (module #14, DC-12)
    }
}
