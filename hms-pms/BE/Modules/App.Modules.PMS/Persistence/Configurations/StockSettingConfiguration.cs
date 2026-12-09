using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StockSetting"/> — bảng <c>dbo.StockSetting</c> (DDL: <c>_architecture/sql-table/StockSetting.sql</c>; module #38 tạo). Không khoá ngoại vật lý (A-60).
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StockSettingConfiguration : IEntityTypeConfiguration<StockSetting>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất theo khách sạn (BR-M12-062). Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StockSetting> builder)
    {
        builder.ToTable("StockSetting", "dbo");

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_StockSetting_HotelId");
    }
}
