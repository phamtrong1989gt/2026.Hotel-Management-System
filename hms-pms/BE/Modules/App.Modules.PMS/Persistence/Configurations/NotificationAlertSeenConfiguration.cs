using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="NotificationAlertSeen"/> — bảng <c>dbo.NotificationAlertSeen</c>, mốc đã xem cảnh báo theo người dùng (F-14-06) (DDL: <c>_architecture/sql-table/NotificationAlertSeen.sql</c>; module NotificationLog #45 sở hữu).
/// Không khoá ngoại vật lý (A-60); CHECK nằm ở CSDL. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp — KHÔNG khai ở đây.
/// </summary>
public sealed class NotificationAlertSeenConfiguration : IEntityTypeConfiguration<NotificationAlertSeen>
{
    /// <summary>Hàm làm gì: khai bảng + lược đồ và chỉ mục của DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationAlertSeen> builder)
    {
        builder.ToTable("NotificationAlertSeen", "dbo");
        builder.HasIndex(x => new { x.HotelId, x.UserId }).IsUnique().HasDatabaseName("UX_NotificationAlertSeen_HotelId_UserId");
    }
}
