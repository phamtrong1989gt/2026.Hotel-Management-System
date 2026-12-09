using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="NotificationScheduleState"/> — bảng <c>dbo.NotificationScheduleState</c>, trạng thái quét (F-14-05) (DDL: <c>_architecture/sql-table/NotificationScheduleState.sql</c>; module NotificationLog #45 sở hữu).
/// Không khoá ngoại vật lý (A-60); CHECK nằm ở CSDL. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp — KHÔNG khai ở đây.
/// </summary>
public sealed class NotificationScheduleStateConfiguration : IEntityTypeConfiguration<NotificationScheduleState>
{
    /// <summary>Hàm làm gì: khai bảng + lược đồ và chỉ mục của DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationScheduleState> builder)
    {
        builder.ToTable("NotificationScheduleState", "dbo");
        builder.HasIndex(x => new { x.HotelId, x.TriggerCode }).IsUnique().HasDatabaseName("UX_NotificationScheduleState_HotelId_TriggerCode");
    }
}
