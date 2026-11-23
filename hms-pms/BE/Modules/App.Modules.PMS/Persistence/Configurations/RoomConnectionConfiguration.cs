using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="RoomConnection"/> — bảng <c>dbo.RoomConnection</c> (DDL: <c>_architecture/sql-table/RoomConnection.sql</c>), do module Phòng thông nhau (#11) sở hữu.
/// Không khoá ngoại vật lý (A-60). Bảng KHÔNG có <c>HotelId</c> nên KHÔNG có bộ lọc theo khách sạn; khoá chính là khoá GHÉP, không có <c>Id</c>.
/// </summary>
public sealed class RoomConnectionConfiguration : IEntityTypeConfiguration<RoomConnection>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính ghép <c>(RoomId, ConnectedRoomId)</c> (DDL <c>PK_RoomConnection</c>) và <c>IX_RoomConnection_ConnectedRoomId</c> phục vụ đọc chiều ngược (R-02-07-9).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<RoomConnection> builder)
    {
        builder.ToTable("RoomConnection", "dbo");

        builder.HasKey(x => new { x.RoomId, x.ConnectedRoomId }).HasName("PK_RoomConnection");
        builder.HasIndex(x => x.ConnectedRoomId).HasDatabaseName("IX_RoomConnection_ConnectedRoomId");
    }
}
