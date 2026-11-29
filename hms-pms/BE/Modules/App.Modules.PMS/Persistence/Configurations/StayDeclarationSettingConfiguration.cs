using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StayDeclarationSetting"/> — bảng <c>dbo.StayDeclarationSetting</c> (DDL: <c>_architecture/sql-table/StayDeclarationSetting.sql</c>).
/// Không khoá ngoại vật lý (A-60). KHÔNG khai giá trị mặc định của cột (0 là giá trị hợp lệ). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StayDeclarationSettingConfiguration : IEntityTypeConfiguration<StayDeclarationSetting>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, kiểu hai cột giờ và chỉ mục duy nhất theo khách sạn (R-07-05-3). Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StayDeclarationSetting> builder)
    {
        builder.ToTable("StayDeclarationSetting", "dbo");

        builder.Property(x => x.DomesticCutoffTime).HasColumnType("time(0)");
        builder.Property(x => x.DomesticNextDayDeadlineTime).HasColumnType("time(0)");

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_StayDeclarationSetting_HotelId");
    }
}
