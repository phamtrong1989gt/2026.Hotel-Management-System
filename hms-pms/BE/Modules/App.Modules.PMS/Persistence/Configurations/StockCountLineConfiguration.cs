using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StockCountLine"/> — bảng <c>dbo.StockCountLine</c> (DDL: <c>_architecture/sql-table/StockCountLine.sql</c>), do MOD-12 sở hữu; ở module Sản phẩm chỉ đủ để đếm <c>ProductId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Độ dài cột lấy từ <c>[MaxLength]</c> / <c>[Precision]</c> trên entity. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StockCountLineConfiguration : IEntityTypeConfiguration<StockCountLine>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, chỉ mục duy nhất (phiếu, sản phẩm), <c>IX_StockCountLine_ProductId</c> (đếm tham chiếu sản phẩm — R-02-11-19, DC-12) và <c>IX_StockCountLine_StockMovementId</c> (sổ biến động lọc dòng phiếu theo dòng kho).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StockCountLine> builder)
    {
        builder.ToTable("StockCountLine", "dbo");

        builder.HasIndex(x => new { x.StockCountId, x.ProductId }).IsUnique().HasDatabaseName("UX_StockCountLine_StockCountId_ProductId");
        builder.HasIndex(x => x.ProductId).HasDatabaseName("IX_StockCountLine_ProductId");
        builder.HasIndex(x => x.StockMovementId).HasDatabaseName("IX_StockCountLine_StockMovementId");
    }
}
