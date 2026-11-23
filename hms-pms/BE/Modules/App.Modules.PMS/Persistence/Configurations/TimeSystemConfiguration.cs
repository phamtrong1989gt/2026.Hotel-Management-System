using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TimeSystem"/> — bảng <c>dbo.TimeSystem</c> (DDL: <c>_architecture/sql-table/TimeSystem.sql</c>), do MOD-11 sở hữu; ở module Dịch vụ chỉ đọc ngày hệ thống (R-02-10-33). Không khoá ngoại vật lý (A-60).
/// <c>HotelId</c> làm concurrency token + bộ lọc do <c>OperationalContext.ApplyHotelScope</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TimeSystemConfiguration : IEntityTypeConfiguration<TimeSystem>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất <c>UX_TimeSystem_HotelId</c> (đúng một dòng mỗi khách sạn).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TimeSystem> builder)
    {
        builder.ToTable("TimeSystem", "dbo");

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_TimeSystem_HotelId");
    }
}
