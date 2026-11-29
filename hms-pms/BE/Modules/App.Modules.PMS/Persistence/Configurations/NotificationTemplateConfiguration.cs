using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="NotificationTemplate"/> — bảng <c>dbo.NotificationTemplate</c> (MOD-14 · F-14-01). Các <c>CK_NotificationTemplate_*</c> nằm ở CSDL (lưới an toàn), KHÔNG khai ở EF.</summary>
public sealed class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    /// <summary>
    /// Hàm làm gì: khai bảng, bộ đổi <c>TriggerCode</c> ↔ chuỗi mã <c>nvarchar(50)</c> (<see cref="NotificationTriggerCodes"/> — R-14-01-5), và hai chỉ mục của DDL: duy nhất (HotelId, Code) và (HotelId, TriggerCode, Channel). Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationTemplate> builder)
    {
        builder.ToTable("NotificationTemplate", "dbo");

        builder.Property(x => x.TriggerCode)
            .HasConversion(value => NotificationTriggerCodes.ToCode(value), code => NotificationTriggerCodes.FromCode(code))
            .HasMaxLength(50);

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_NotificationTemplate_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.TriggerCode, x.Channel }).HasDatabaseName("IX_NotificationTemplate_HotelId_TriggerCode_Channel");
    }
}
