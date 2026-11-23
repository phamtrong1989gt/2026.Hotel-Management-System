using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="HotelServiceBinding"/> — bảng <c>dbo.HotelServiceBinding</c> (DDL: <c>_architecture/sql-table/HotelServiceBinding.sql</c>), do module HotelServiceBinding sở hữu. Không khoá ngoại vật lý (A-60).
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class HotelServiceBindingConfiguration : IEntityTypeConfiguration<HotelServiceBinding>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính TỔ HỢP <c>(HotelId, BindingCode)</c>, độ dài <c>varchar(20)</c> của mã và chỉ mục duy nhất <c>(HotelId, ServiceId)</c> (mỗi dịch vụ gán tối đa một mã — R-02-12-3).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<HotelServiceBinding> builder)
    {
        builder.ToTable("HotelServiceBinding", "dbo");

        builder.HasKey(x => new { x.HotelId, x.BindingCode }).HasName("PK_HotelServiceBinding");
        builder.Property(x => x.BindingCode).HasMaxLength(20).IsUnicode(false);   // varchar(20)
        builder.HasIndex(x => new { x.HotelId, x.ServiceId }).IsUnique().HasDatabaseName("UX_HotelServiceBinding_HotelId_ServiceId");
    }
}
