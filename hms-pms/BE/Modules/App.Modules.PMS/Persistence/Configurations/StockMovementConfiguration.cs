using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StockMovement"/> — bảng <c>dbo.StockMovement</c> (DDL: <c>_architecture/sql-table/StockMovement.sql</c>), do MOD-12 sở hữu; ở module Warehouse chỉ đủ để đếm <c>WarehouseId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>Date</c> là ngày thuần nhưng DDL dùng <c>datetime2</c> nên giữ <c>DateTime</c>. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL (một chỉ mục duy nhất LỌC theo SRS BR-M12-010 + các chỉ mục thường) — trong đó <c>IX_StockMovement_WarehouseId</c> phục vụ đếm tham chiếu kho (R-02-16-12/14, DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovement", "dbo");

        builder.HasIndex(x => new { x.Type, x.ReferenceTransactionItemId }).IsUnique().HasFilter("[ReferenceTransactionItemId] IS NOT NULL").HasDatabaseName("UX_StockMovement_Type_ReferenceTransactionItemId");
        builder.HasIndex(x => new { x.StockReceiptId, x.ProductId, x.Type }).IsUnique().HasFilter("[StockReceiptId] IS NOT NULL").HasDatabaseName("UX_StockMovement_StockReceiptId_ProductId_Type");   // F-12-03 R-12-03-27: mỗi (phiếu, sản phẩm) tối đa một Import và một Export
        builder.HasIndex(x => new { x.HotelId, x.WarehouseId, x.ProductId, x.Date }).HasDatabaseName("IX_StockMovement_HotelId_WarehouseId_ProductId_Date");
        builder.HasIndex(x => new { x.HotelId, x.ProductId, x.Date }).HasDatabaseName("IX_StockMovement_HotelId_ProductId_Date");
        builder.HasIndex(x => new { x.HotelId, x.Date }).HasDatabaseName("IX_StockMovement_HotelId_Date");
        builder.HasIndex(x => x.ProductId).HasDatabaseName("IX_StockMovement_ProductId");
        builder.HasIndex(x => x.WarehouseId).HasDatabaseName("IX_StockMovement_WarehouseId");   // đếm tham chiếu kho (module #14, DC-12)
        builder.HasIndex(x => x.TransferId).HasDatabaseName("IX_StockMovement_TransferId");
    }
}
