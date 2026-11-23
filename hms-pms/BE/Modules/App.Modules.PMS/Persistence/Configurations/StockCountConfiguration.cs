using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StockCount"/> — bảng <c>dbo.StockCount</c> (DDL: <c>_architecture/sql-table/StockCount.sql</c>), do MOD-12 sở hữu; ở module Warehouse chỉ đủ để đếm <c>WarehouseId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Độ dài cột lấy từ <c>[MaxLength]</c> / <c>[Precision]</c> trên entity. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StockCountConfiguration : IEntityTypeConfiguration<StockCount>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục thường của DDL — trong đó <c>IX_StockCount_WarehouseId</c> phục vụ đếm tham chiếu kho (R-02-16-12/14, DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StockCount> builder)
    {
        builder.ToTable("StockCount", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Status, x.CountDate }).HasDatabaseName("IX_StockCount_HotelId_Status_CountDate");
        builder.HasIndex(x => x.WarehouseId).HasDatabaseName("IX_StockCount_WarehouseId");   // đếm tham chiếu kho (module #14, DC-12)
    }
}
