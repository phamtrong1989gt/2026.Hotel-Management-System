using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="NotificationLog"/> — bảng <c>dbo.NotificationLog</c> (MOD-14 sở hữu; ở module Customer chỉ để đếm).</summary>
public sealed class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
{
    /// <summary>Hàm làm gì: khai bảng và chỉ mục của DDL. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationLog> builder)
    {
        builder.ToTable("NotificationLog", "dbo");

        builder.HasIndex(x => x.DedupKey).IsUnique().HasDatabaseName("UX_NotificationLog_DedupKey");
        builder.HasIndex(x => new { x.HotelId, x.CreatedDate }).HasDatabaseName("IX_NotificationLog_HotelId_CreatedDate");
        builder.HasIndex(x => new { x.HotelId, x.Status, x.CreatedDate }).HasDatabaseName("IX_NotificationLog_HotelId_Status_CreatedDate");
        builder.HasIndex(x => new { x.HotelId, x.CustomerId }).HasDatabaseName("IX_NotificationLog_HotelId_CustomerId");
        builder.HasIndex(x => new { x.HotelId, x.ReservationId }).HasDatabaseName("IX_NotificationLog_HotelId_ReservationId");
        builder.HasIndex(x => x.TemplateId).HasDatabaseName("IX_NotificationLog_TemplateId");
        builder.HasIndex(x => x.PreviousLogId).HasDatabaseName("IX_NotificationLog_PreviousLogId");
    }
}
