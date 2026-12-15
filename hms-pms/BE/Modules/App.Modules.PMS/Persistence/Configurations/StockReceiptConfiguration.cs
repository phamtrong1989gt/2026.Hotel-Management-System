using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StockReceipt"/> — bảng <c>dbo.StockReceipt</c> (DDL: <c>_architecture/sql-table/StockReceipt.sql</c>; MOD-12 · F-12-03, A-197). Không khoá ngoại vật lý (A-60).
/// Độ dài cột lấy từ <c>[MaxLength]</c> trên entity; <c>Status</c> là <c>tinyint</c> (enum <c>byte</c>). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StockReceiptConfiguration : IEntityTypeConfiguration<StockReceipt>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục thường của DDL (<c>IX_StockReceipt_HotelId_Date</c> cho danh sách lọc theo ngày, <c>IX_StockReceipt_WarehouseId</c> cho cột tham chiếu kho — DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StockReceipt> builder)
    {
        builder.ToTable("StockReceipt", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Date }).HasDatabaseName("IX_StockReceipt_HotelId_Date");
        builder.HasIndex(x => x.WarehouseId).HasDatabaseName("IX_StockReceipt_WarehouseId");
    }
}
