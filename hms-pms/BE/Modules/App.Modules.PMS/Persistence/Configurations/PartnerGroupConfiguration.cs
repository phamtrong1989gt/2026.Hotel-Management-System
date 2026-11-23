using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="PartnerGroup"/>: bảng <c>dbo.PartnerGroup</c> và hai chỉ mục duy nhất THEO KHÁCH SẠN (thường, không lọc <c>Status</c> — R-03-01-5/6, A-60).</summary>
public sealed class PartnerGroupConfiguration : IEntityTypeConfiguration<PartnerGroup>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL — duy nhất <c>(HotelId, Code)</c>, duy nhất <c>(HotelId, Name)</c>. Tham số: <paramref name="builder"/> — bộ dựng EF. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="builder">Bộ dựng entity.</param>
    public void Configure(EntityTypeBuilder<PartnerGroup> builder)
    {
        builder.ToTable("PartnerGroup", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_PartnerGroup_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_PartnerGroup_HotelId_Name");
    }
}
