using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="CustomerChannelConsent"/> — bảng <c>dbo.CustomerChannelConsent</c>, khoá chính tổ hợp (CustomerId, Channel), chỉ mục duy nhất (HotelId, CustomerId, Channel) (R-03-04-1).
/// </summary>
public sealed class CustomerChannelConsentConfiguration : IEntityTypeConfiguration<CustomerChannelConsent>
{
    /// <summary>
    /// Hàm làm gì: khai bảng, khoá, chỉ mục và bộ đổi giá trị <c>ConsentSource</c> ↔ chuỗi mã SRS <c>nvarchar(30)</c> (<see cref="ConsentSourceCodes"/>; ô trống giữ NULL). Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<CustomerChannelConsent> builder)
    {
        builder.ToTable("CustomerChannelConsent", "dbo");

        builder.HasKey(x => new { x.CustomerId, x.Channel }).HasName("PK_CustomerChannelConsent");
        builder.Property(x => x.CustomerId).ValueGeneratedNever();
        builder.Property(x => x.ConsentSource)
            .HasConversion(value => ConsentSourceCodes.ToCode(value!.Value), code => ConsentSourceCodes.FromCode(code))
            .HasMaxLength(30);
        builder.HasIndex(x => new { x.HotelId, x.CustomerId, x.Channel }).IsUnique().HasDatabaseName("UX_CustomerChannelConsent_HotelId_CustomerId_Channel");
    }
}
