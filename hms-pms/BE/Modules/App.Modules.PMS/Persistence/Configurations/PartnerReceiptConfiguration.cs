using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="PartnerReceipt"/> — bảng <c>dbo.PartnerReceipt</c> (DDL: <c>_architecture/sql-table/PartnerReceipt.sql</c>), do MOD-08 sở hữu; ở module Dịch vụ chỉ đủ để đếm <c>ServiceId</c> (DC-12). Không khoá ngoại vật lý (A-60).
/// <c>HotelId</c> làm concurrency token + bộ lọc do <c>OperationalContext.ApplyHotelScope</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class PartnerReceiptConfiguration : IEntityTypeConfiguration<PartnerReceipt>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL (<c>IX_PartnerReceipt_PartnerId</c>, <c>IX_PartnerReceipt_ServiceId</c> — đếm tham chiếu dịch vụ, <c>IX_PartnerReceipt_HotelId_DateSystem</c>, duy nhất có lọc <c>ReversesReceiptId</c>).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<PartnerReceipt> builder)
    {
        builder.ToTable("PartnerReceipt", "dbo");

        builder.HasIndex(x => x.ReversesReceiptId).IsUnique().HasFilter("[ReversesReceiptId] IS NOT NULL").HasDatabaseName("UX_PartnerReceipt_ReversesReceiptId");
        builder.HasIndex(x => x.PartnerId).HasDatabaseName("IX_PartnerReceipt_PartnerId");
        builder.HasIndex(x => x.ServiceId).HasDatabaseName("IX_PartnerReceipt_ServiceId");   // đếm tham chiếu khi xoá / đổi thuộc tính khoá của dịch vụ (DC-12)
        builder.HasIndex(x => new { x.HotelId, x.DateSystem }).HasDatabaseName("IX_PartnerReceipt_HotelId_DateSystem");
    }
}
