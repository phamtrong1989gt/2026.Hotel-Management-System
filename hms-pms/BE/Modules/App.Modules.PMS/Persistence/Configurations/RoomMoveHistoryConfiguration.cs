using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="RoomMoveHistory"/> — bảng <c>dbo.RoomMoveHistory</c> (DDL: <c>_architecture/sql-table/RoomMoveHistory.sql</c>), do MOD-06 sở hữu; ở module Loại phòng chỉ đủ để đếm <c>FromRoomTypeId</c> + <c>ToRoomTypeId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>MovedDateSystem</c> là <c>date</c> (<c>DateOnly</c>); độ dài cột lấy từ <c>[MaxLength]</c> trên entity. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class RoomMoveHistoryConfiguration : IEntityTypeConfiguration<RoomMoveHistory>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục thường của DDL — trong đó <c>IX_RoomMoveHistory_FromRoomTypeId</c> / <c>IX_RoomMoveHistory_ToRoomTypeId</c> phục vụ đếm tham chiếu loại phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<RoomMoveHistory> builder)
    {
        builder.ToTable("RoomMoveHistory", "dbo");

        builder.HasIndex(x => x.ReservationRoomId).HasDatabaseName("IX_RoomMoveHistory_ReservationRoomId");
        builder.HasIndex(x => x.FromRoomId).HasDatabaseName("IX_RoomMoveHistory_FromRoomId");
        builder.HasIndex(x => x.ToRoomId).HasDatabaseName("IX_RoomMoveHistory_ToRoomId");
        builder.HasIndex(x => x.FromRoomTypeId).HasDatabaseName("IX_RoomMoveHistory_FromRoomTypeId");   // đếm tham chiếu loại phòng (module #10, DC-12)
        builder.HasIndex(x => x.ToRoomTypeId).HasDatabaseName("IX_RoomMoveHistory_ToRoomTypeId");
    }
}
