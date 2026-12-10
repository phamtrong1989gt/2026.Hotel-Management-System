using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="BatchOperationItem"/> — bảng NỀN TẢNG dùng chung <c>dbo.BatchOperationItem</c> (DDL: <c>_architecture/sql-table/BatchOperationItem.sql</c>; tạo ở module #30 Housekeeping).
/// Khoá chính TỔ HỢP (<c>BatchId</c>, <c>ItemNo</c>); KHÔNG <c>HotelId</c> (phạm vi thừa hưởng từ lô); không khoá ngoại vật lý (A-60).
/// </summary>
public sealed class BatchOperationItemConfiguration : IEntityTypeConfiguration<BatchOperationItem>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính tổ hợp và kiểu cột theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<BatchOperationItem> builder)
    {
        builder.ToTable("BatchOperationItem", "dbo");   // CK_BatchOperationItem_Result (0..3) ở DDL

        builder.HasKey(x => new { x.BatchId, x.ItemNo }).HasName("PK_BatchOperationItem");
        builder.Property(x => x.BatchId).ValueGeneratedNever();
        builder.Property(x => x.ItemNo).ValueGeneratedNever();
        builder.Property(x => x.Result).HasConversion<byte>();                     // tinyint — EBatchItemResult
        builder.Property(x => x.ResultCode).HasMaxLength(50).IsUnicode(false);    // varchar(50) NULL
        builder.Property(x => x.FeeAmount).HasColumnType("decimal(15,2)");        // decimal(15,2) NULL — migration 2026-12-01 (A-137, phí huỷ đã ghi)
        builder.Property(x => x.CustomerId);                                      // int NULL — migration 2026-12-01 (A-137, khách đã gán ở lô nhập)
        builder.HasIndex(x => x.TargetId).HasDatabaseName("IX_BatchOperationItem_TargetId");   // đếm tham chiếu phòng (MOD-02, DC-12, R-02-05-14) — migration 2026-12-09_batch-operation-item-chi-muc-target-id.sql; KHÔNG INCLUDE: khoá chính (BatchId, ItemNo) đã là con trỏ dòng của mọi chỉ mục không cụm
    }
}
