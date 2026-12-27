using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="ReservationRoom"/> — bảng <c>dbo.ReservationRoom</c> (DDL: <c>_architecture/sql-table/ReservationRoom.sql</c>), do MOD-06 sở hữu; ở module Loại phòng chỉ đủ để đếm <c>RoomTypeId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>tinyint</c> ánh xạ enum <c>byte</c> mặc định của EF; <c>StdCheckInTime</c> / <c>StdCheckOutTime</c> là <c>time(0)</c>, <c>StatusDateSystem</c> / <c>PrevStatusDateSystem</c> là <c>date</c>; độ dài cột lấy từ <c>[MaxLength]</c>, độ chính xác số thập phân từ <c>[Precision]</c> trên entity.
/// KHÔNG đặt <c>HasDefaultValue</c> (mặc định do entity đặt). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class ReservationRoomConfiguration : IEntityTypeConfiguration<ReservationRoom>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, kiểu cột giờ và các chỉ mục của DDL — duy nhất LỌC <c>(RoomId)</c> khi Check-in (INV-15), cùng <c>IX_ReservationRoom_RoomTypeId</c> phục vụ đếm tham chiếu loại phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ReservationRoom> builder)
    {
        builder.ToTable("ReservationRoom", "dbo");
        builder.Property(x => x.RatePlanId);   // NULL = gói giá mặc định; chưa dùng (A-237)

        builder.Property(x => x.StdCheckInTime).HasColumnType("time(0)");
        builder.Property(x => x.StdCheckOutTime).HasColumnType("time(0)");

        // Hai chỉ mục cùng cột RoomId ⇒ khai theo TÊN (không tên thì EF gộp làm một).
        builder.HasIndex(x => x.RoomId, "UX_ReservationRoom_RoomId_Checkin").IsUnique().HasFilter("[Status] = 3 AND [RoomId] IS NOT NULL");
        builder.HasIndex(x => x.ReservationId).HasDatabaseName("IX_ReservationRoom_ReservationId");
        builder.HasIndex(x => new { x.ReservationId, x.HotelId, x.CheckInTime }).HasDatabaseName("IX_ReservationRoom_ReservationId_HotelId_CheckInTime");   // sắp danh sách đơn theo ngày đến (Min giờ nhận)
        builder.HasIndex(x => x.RoomTypeId).HasDatabaseName("IX_ReservationRoom_RoomTypeId");   // đếm tham chiếu loại phòng (module #10, DC-12)
        builder.HasIndex(x => x.RoomId, "IX_ReservationRoom_RoomId");
        builder.HasIndex(x => new { x.HotelId, x.RoomId, x.Status, x.CheckInTime, x.CheckOutTime }).HasDatabaseName("IX_ReservationRoom_HotelId_RoomId_Status_CheckInTime_CheckOutTime");
        builder.HasIndex(x => new { x.HotelId, x.Status, x.CheckOutTime }).HasDatabaseName("IX_ReservationRoom_HotelId_Status_CheckOutTime")
            .HasAnnotation("SqlServer:Include", new[] { nameof(ReservationRoom.CheckInTime), nameof(ReservationRoom.RentalType) });   // nạp phòng-đơn đang giữ chỗ khi kiểm phòng trống (VW-02, A-238)
    }
}
