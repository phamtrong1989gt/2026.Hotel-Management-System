using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Room"/> — bảng <c>dbo.Room</c> (DDL: <c>_architecture/sql-table/Room.sql</c>), do MOD-02 F05 sở hữu; ở module Khu vực chỉ đủ để đếm <c>ZoneId</c> (module Loại phòng #10 dùng lại để đếm <c>RoomTypeId</c>; luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>tinyint</c> ánh xạ enum <c>byte</c> mặc định của EF; độ dài cột lấy từ <c>[MaxLength]</c> trên entity. KHÔNG đặt <c>HasDefaultValue</c> (mặc định do entity đặt).
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL — duy nhất <c>(HotelId, Code)</c>, cùng <c>IX_Room_ZoneId</c> / <c>IX_Room_FloorId</c> / <c>IX_Room_RoomTypeId</c> phục vụ đếm tham chiếu (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Room", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_Room_HotelId_Code");
        builder.HasIndex(x => x.ZoneId).HasDatabaseName("IX_Room_ZoneId");           // đếm tham chiếu khi đổi Loại / ngừng / xoá khu vực (F-02-02, DC-12)
        builder.HasIndex(x => x.FloorId).HasDatabaseName("IX_Room_FloorId");
        builder.HasIndex(x => x.RoomTypeId).HasDatabaseName("IX_Room_RoomTypeId");   // đếm tham chiếu loại phòng (module #10)
    }
}
