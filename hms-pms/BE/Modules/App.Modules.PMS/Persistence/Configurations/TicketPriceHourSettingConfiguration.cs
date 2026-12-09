using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TicketPriceHourSetting"/> — bảng <c>dbo.TicketPriceHourSetting</c> (DDL: <c>_architecture/sql-table/TicketPriceHourSetting.sql</c>); chủ bảng là module giá theo giờ (#22), module phụ phí chỉ đọc.
/// <c>HotelId</c> làm concurrency token + bộ lọc khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TicketPriceHourSettingConfiguration : IEntityTypeConfiguration<TicketPriceHourSetting>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất theo khách sạn (mỗi khách sạn tối đa một dòng — BR-M04-068).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TicketPriceHourSetting> builder)
    {
        builder.ToTable("TicketPriceHourSetting", "dbo");
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();   // khoá lạc quan (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): UPDATE / DELETE chạm 0 dòng khi người khác vừa ghi ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_TicketPriceHourSetting_HotelId");
    }
}
