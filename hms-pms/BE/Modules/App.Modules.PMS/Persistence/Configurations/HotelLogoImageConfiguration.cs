using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="HotelLogoImage"/> — CÙNG bảng <c>dbo.Hotel</c> với <see cref="Hotel"/> (table splitting, quan hệ 1-1 khai ở <see cref="HotelConfiguration"/>; KHÔNG khoá ngoại vật lý — cùng một dòng). Cột <c>LogoImage</c> nvarchar(max) NULL
/// (DDL: <c>_architecture/sql-table/Hotel.sql</c>, script <c>2026-12-21_hotel-logo-image.sql</c>).
/// </summary>
public sealed class HotelLogoImageConfiguration : IEntityTypeConfiguration<HotelLogoImage>
{
    /// <summary>
    /// Hàm làm gì: khai bảng dùng chung, khoá <c>Id</c> (không tự sinh — là <c>Hotel.Id</c>) và cột ảnh. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<HotelLogoImage> builder)
    {
        builder.ToTable("Hotel", "dbo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Image).HasColumnName("LogoImage");   // chuỗi không giới hạn = nvarchar(max) (không đặt HasColumnType: SQLite của bộ test không hiểu «max»)
    }
}
