using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="NotificationBatchItem"/> — bảng <c>dbo.NotificationBatchItem</c>, vùng đệm lô (F-14-02; #45 chỉ dọn) (DDL: <c>_architecture/sql-table/NotificationBatchItem.sql</c>; module NotificationLog #45 sở hữu).
/// Không khoá ngoại vật lý (A-60); CHECK nằm ở CSDL. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp — KHÔNG khai ở đây.
/// </summary>
public sealed class NotificationBatchItemConfiguration : IEntityTypeConfiguration<NotificationBatchItem>
{
    /// <summary>Hàm làm gì: khai bảng + lược đồ và chỉ mục của DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationBatchItem> builder)
    {
        builder.ToTable("NotificationBatchItem", "dbo");
        builder.HasIndex(x => x.SourceEventId).IsUnique().HasDatabaseName("UX_NotificationBatchItem_SourceEventId");
        builder.HasIndex(x => new { x.HotelId, x.BatchId }).HasDatabaseName("IX_NotificationBatchItem_HotelId_BatchId");
        builder.HasIndex(x => new { x.HotelId, x.RequestId }).HasDatabaseName("IX_NotificationBatchItem_HotelId_RequestId");
        builder.HasIndex(x => new { x.HotelId, x.CreatedDate }).HasDatabaseName("IX_NotificationBatchItem_HotelId_CreatedDate");
        builder.HasIndex(x => x.ConsumedDate).HasDatabaseName("IX_NotificationBatchItem_ConsumedDate");
        builder.Property(x => x.RequestId).IsUnicode(false);
    }
}
