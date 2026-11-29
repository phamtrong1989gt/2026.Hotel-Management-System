using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="NotificationRule"/> — bảng <c>dbo.NotificationRule</c> (MOD-14; module Mẫu thông báo chỉ đọc để đếm).</summary>
public sealed class NotificationRuleConfiguration : IEntityTypeConfiguration<NotificationRule>
{
    /// <summary>Hàm làm gì: khai bảng, kiểu cột giờ <c>time(0)</c> và hai chỉ mục của DDL. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationRule> builder)
    {
        builder.ToTable("NotificationRule", "dbo");

        builder.Property(x => x.SendAtTime).HasColumnType("time(0)");
        builder.HasIndex(x => new { x.HotelId, x.TriggerCode, x.Channel }).IsUnique().HasDatabaseName("UX_NotificationRule_HotelId_TriggerCode_Channel");
        builder.HasIndex(x => x.TemplateId).HasDatabaseName("IX_NotificationRule_TemplateId");
    }
}
