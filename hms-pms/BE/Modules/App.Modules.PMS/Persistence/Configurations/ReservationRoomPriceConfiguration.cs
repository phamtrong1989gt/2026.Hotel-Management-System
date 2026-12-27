using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="ReservationRoomPrice"/> — bảng <c>dbo.ReservationRoomPrice</c> (DDL: <c>_architecture/sql-table/ReservationRoomPrice.sql</c>), do MOD-06 sở hữu; ở module Phòng (#11) chỉ đủ để đếm <c>RoomId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class ReservationRoomPriceConfiguration : IEntityTypeConfiguration<ReservationRoomPrice>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, độ chính xác cột giá và các chỉ mục thường của DDL — trong đó <c>IX_ReservationRoomPrice_RoomId</c> phục vụ đếm tham chiếu phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ReservationRoomPrice> builder)
    {
        builder.ToTable("ReservationRoomPrice", "dbo");
        builder.Property(x => x.RatePlanId);   // NULL = gói giá mặc định; chưa dùng (A-237)

        builder.Property(x => x.Price).HasPrecision(15, 2);
        // DF_ReservationRoomPrice_IsManual DEFAULT (0) của DDL: mặc định BẰNG CLR default false nên EF bỏ cột khi false vẫn ra 0 (khác cột bit DEFAULT 1 — xem HotelConfiguration).
        builder.Property(x => x.IsManual).HasDefaultValue(false);
        builder.HasIndex(x => new { x.ReservationRoomId, x.Date }).IsUnique().HasFilter("[IsEffective] = 1").HasDatabaseName("UX_ReservationRoomPrice_ReservationRoomId_Date_Effective");
        builder.HasIndex(x => x.ReservationRoomId).HasDatabaseName("IX_ReservationRoomPrice_ReservationRoomId");
        builder.HasIndex(x => x.RoomId).HasDatabaseName("IX_ReservationRoomPrice_RoomId");   // đếm tham chiếu phòng (module #11, DC-12)
    }
}
