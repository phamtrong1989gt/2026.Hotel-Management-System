using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="BatchOperation"/> — bảng NỀN TẢNG dùng chung <c>dbo.BatchOperation</c> (DDL: <c>_architecture/sql-table/BatchOperation.sql</c>; tạo ở module #30 Housekeeping).
/// Khoá chính cột <c>BatchId</c> ánh xạ vào <see cref="BatchOperation.Id"/>. Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI — KHÔNG khai ở đây.
/// </summary>
public sealed class BatchOperationConfiguration : IEntityTypeConfiguration<BatchOperation>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính (cột <c>BatchId</c>), kiểu cột theo DDL (<c>varchar</c> / <c>date</c> / <c>tinyint</c>) và hai chỉ mục.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<BatchOperation> builder)
    {
        builder.ToTable("BatchOperation", "dbo");   // CK_BatchOperation_Status (0..4) ở DDL

        builder.HasKey(x => x.Id).HasName("PK_BatchOperation");
        builder.Property(x => x.Id).HasColumnName("BatchId").ValueGeneratedOnAdd();
        builder.Property(x => x.OperationType).HasMaxLength(50).IsUnicode(false).IsRequired();   // varchar(50)
        builder.Property(x => x.Status).HasConversion<byte>();                                     // tinyint — EBatchStatus
        builder.Property(x => x.RequestId).HasMaxLength(64).IsUnicode(false);                     // varchar(64) NULL
        builder.Property(x => x.ExpectedDate).HasColumnType("date");                              // date NULL
        builder.Property(x => x.AcknowledgedWarnings);                                             // nvarchar(max) NULL
        builder.Property(x => x.ReservationId);                                                    // int NULL — migration 2026-12-01 (A-137, lô của đơn MOD-06)
        builder.Property(x => x.ParamsJson);                                                       // nvarchar(max) NULL — migration 2026-12-01 (A-137)

        builder.HasIndex(x => new { x.HotelId, x.RequestId }).IsUnique().HasFilter("[RequestId] IS NOT NULL").HasDatabaseName("UX_BatchOperation_HotelId_RequestId");
        builder.HasIndex(x => new { x.HotelId, x.Status }).HasDatabaseName("IX_BatchOperation_HotelId_Status");
        builder.HasIndex(x => new { x.HotelId, x.ReservationId }).HasDatabaseName("IX_BatchOperation_HotelId_ReservationId");   // migration 2026-12-01 — tab nhật ký lô của đơn (R-06-11-39)
    }
}
