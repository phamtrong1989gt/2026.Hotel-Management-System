using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="NightAuditLog"/> theo <c>sql-table/NightAuditLog.sql</c> (MOD-11 · F-11-02 / 03 / 04): schema tường minh (R76), hai chỉ mục thường, độ chính xác tiền 15,2.</summary>
public sealed class NightAuditLogConfiguration : IEntityTypeConfiguration<NightAuditLog>
{
    /// <summary>Hàm làm gì: khai bảng, kiểu cột và chỉ mục. Tham số: <paramref name="builder"/> — bộ dựng entity. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="builder">Bộ dựng entity.</param>
    public void Configure(EntityTypeBuilder<NightAuditLog> builder)
    {
        builder.ToTable("NightAuditLog", "dbo");

        builder.Property(x => x.Action).HasConversion<byte>();
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.Property(x => x.PreviousDate).HasColumnType("date");
        builder.Property(x => x.SealRevenue).HasPrecision(15, 2);
        builder.Property(x => x.SealPayment).HasPrecision(15, 2);
        builder.Property(x => x.SealCash).HasPrecision(15, 2);

        builder.HasIndex(x => new { x.HotelId, x.Id }).HasDatabaseName("IX_NightAuditLog_HotelId_Id");
        builder.HasIndex(x => new { x.HotelId, x.Date }).HasDatabaseName("IX_NightAuditLog_HotelId_Date");
    }
}
