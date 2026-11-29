using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="NotificationHotelSetting"/> — bảng <c>dbo.NotificationHotelSetting</c> (DDL: <c>_architecture/sql-table/NotificationHotelSetting.sql</c>).
/// Không khoá ngoại vật lý (A-60). KHÔNG khai giá trị mặc định cho chín tham số (0 là giá trị hợp lệ của số lần thử lại, <c>false</c> của công tắc). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class NotificationHotelSettingConfiguration : IEntityTypeConfiguration<NotificationHotelSetting>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, cột không dùng <c>ProviderTimeoutSeconds</c> (CSDL điền mặc định khi tạo, KHÔNG BAO GIỜ nằm trong lệnh UPDATE — R-14-03-35) và chỉ mục duy nhất theo khách sạn (R-14-03-21).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NotificationHotelSetting> builder)
    {
        builder.ToTable("NotificationHotelSetting", "dbo");

        builder.Property(x => x.ProviderTimeoutSeconds).HasDefaultValue(30);
        builder.Property(x => x.ProviderTimeoutSeconds).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_NotificationHotelSetting_HotelId");
    }
}
