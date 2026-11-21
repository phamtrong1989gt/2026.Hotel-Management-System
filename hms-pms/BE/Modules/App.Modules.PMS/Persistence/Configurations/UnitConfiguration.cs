using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Unit"/> — bảng <c>dbo.Unit</c> (DDL: <c>_architecture/sql-table/Unit.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity.
/// <para>Không khoá ngoại vật lý (A-60). KHÔNG đặt <c>HasDefaultValue</c> cho <c>Status</c>: bit mặc định 1 sẽ làm EF bỏ cột khi giá trị là <c>false</c> (CLR default) rồi DB điền 1 — mặc định do entity đặt.</para>
/// </summary>
public sealed class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục duy nhất THƯỜNG (không lọc Status) của Mã và Tên — duy nhất vĩnh viễn, tính cả bản ghi Ngừng sử dụng (BR-M01-002/004).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ToTable("Unit", "dbo");

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_Unit_Code");
        builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UX_Unit_Name");
    }
}
