using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="RoomBlock"/> — bảng <c>dbo.RoomBlock</c> (DDL: <c>_architecture/sql-table/RoomBlock.sql</c>), do MOD-02 F06 sở hữu (module #12); ở module Phòng (#11) chỉ đủ để đếm <c>RoomId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class RoomBlockConfiguration : IEntityTypeConfiguration<RoomBlock>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục thường của DDL — trong đó <c>IX_RoomBlock_RoomId</c> phục vụ đếm tham chiếu phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<RoomBlock> builder)
    {
        builder.ToTable("RoomBlock", "dbo");

        // Chốt cuối «MỘT phòng KHÔNG có hai khoá cùng loại đang hiệu lực» (R-02-06-9; module #12): duy nhất (RoomId, Type) LỌC theo ActualEndDate trống — vỡ ⇒ ERR-STATE (IsUniqueViolation).
        builder.HasIndex(x => new { x.RoomId, x.Type }).IsUnique().HasFilter("[ActualEndDate] IS NULL").HasDatabaseName("UX_RoomBlock_RoomId_Type_Open");
        builder.HasIndex(x => x.RoomId).HasDatabaseName("IX_RoomBlock_RoomId");   // đếm tham chiếu phòng (module #11, DC-12)
        builder.HasIndex(x => new { x.HotelId, x.StartDate }).HasDatabaseName("IX_RoomBlock_HotelId_StartDate");
    }
}
