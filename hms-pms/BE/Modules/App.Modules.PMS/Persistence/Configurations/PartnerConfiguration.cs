using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="Partner"/> (chỉ-đọc ở module #18): bảng <c>dbo.Partner</c> và các chỉ mục của DDL — kể cả <c>IX_Partner_PartnerGroupId</c> nuôi đếm tham chiếu khi xoá nhóm (R-03-01-13, DC-12).</summary>
public sealed class PartnerConfiguration : IEntityTypeConfiguration<Partner>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL. Tham số: <paramref name="builder"/> — bộ dựng EF. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="builder">Bộ dựng entity.</param>
    public void Configure(EntityTypeBuilder<Partner> builder)
    {
        builder.ToTable("Partner", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_Partner_HotelId_Code");
        builder.HasIndex(x => x.HotelId).IsUnique().HasFilter("[IsDefault] = 1").HasDatabaseName("UX_Partner_HotelId_IsDefault");   // tối đa một đối tác mặc định mỗi khách sạn (BR-M03-035)
        builder.HasIndex(x => x.PartnerGroupId).HasDatabaseName("IX_Partner_PartnerGroupId");
        builder.HasIndex(x => new { x.HotelId, x.Name }).HasDatabaseName("IX_Partner_HotelId_Name");
        builder.HasIndex(x => new { x.HotelId, x.TaxCode }).HasDatabaseName("IX_Partner_HotelId_TaxCode");
        builder.HasIndex(x => new { x.HotelId, x.Phone }).HasDatabaseName("IX_Partner_HotelId_Phone");
        // Khoá lạc quan (A-140 C2, A-141; CatalogEditStamp): UPDATE / DELETE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu (Sửa, bật / tắt hàng loạt) ⇒ 0 dòng ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
