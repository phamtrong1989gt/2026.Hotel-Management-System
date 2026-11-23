using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Shift"/> — bảng <c>dbo.Shift</c> (DDL: <c>_architecture/sql-table/Shift.sql</c>), do MOD-10 (module #26) sở hữu; ở module Danh mục ca (#25) chỉ đủ để ĐẾM <c>ShiftDefinitionId</c> (R-10-09-12 / 13; luật B1–B2) — module #25 KHÔNG ghi bảng này.
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và chỉ mục <c>IX_Shift_HotelId_ShiftDefinitionId</c> phục vụ đếm tham chiếu ca định nghĩa (DC-12). Các chỉ mục khác của DDL do module #26 khai khi bổ sung đủ cột.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.ToTable("Shift", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.ShiftDefinitionId }).HasDatabaseName("IX_Shift_HotelId_ShiftDefinitionId");
    }
}
