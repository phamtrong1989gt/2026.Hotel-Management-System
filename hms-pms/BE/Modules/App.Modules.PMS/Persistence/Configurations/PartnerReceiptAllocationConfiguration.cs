using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="PartnerReceiptAllocation"/> — bảng <c>dbo.PartnerReceiptAllocation</c> (DDL: <c>_architecture/sql-table/PartnerReceiptAllocation.sql</c>), do #32 sở hữu. Không khoá ngoại vật lý (A-60).
/// <c>HotelId</c> làm concurrency token + bộ lọc do <c>OperationalContext.ApplyHotelScope</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class PartnerReceiptAllocationConfiguration : IEntityTypeConfiguration<PartnerReceiptAllocation>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục của DDL (duy nhất <c>(PartnerReceiptId, TransactionId)</c>; <c>IX_PartnerReceiptAllocation_TransactionId</c>).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<PartnerReceiptAllocation> builder)
    {
        builder.ToTable("PartnerReceiptAllocation", "dbo");

        builder.HasIndex(x => new { x.PartnerReceiptId, x.TransactionId }).IsUnique().HasDatabaseName("UX_PartnerReceiptAllocation_PartnerReceiptId_TransactionId");
        builder.HasIndex(x => x.TransactionId).HasDatabaseName("IX_PartnerReceiptAllocation_TransactionId");
    }
}
