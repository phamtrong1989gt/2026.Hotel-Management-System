using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Reservation"/> — bảng <c>dbo.Reservation</c> (DDL: <c>_architecture/sql-table/Reservation.sql</c>), do MOD-06 sở hữu; ở đây chỉ đủ để module BookingStatus đếm <c>BookingStatusId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>tinyint</c> ánh xạ enum <c>byte</c> mặc định của EF; độ dài cột lấy từ <c>[MaxLength]</c> trên entity.
/// </summary>
public sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL (duy nhất mã đặt phòng, duy nhất mã đơn kênh theo khách sạn có lọc, tìm / đếm tham chiếu — trong đó <c>IX_Reservation_BookingStatusId</c> phục vụ đếm tham chiếu nguồn đặt phòng, DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservation", "dbo");

        builder.HasIndex(x => x.BookingReference).IsUnique().HasDatabaseName("UX_Reservation_BookingReference");
        builder.HasIndex(x => new { x.HotelId, x.OnlineCode }).IsUnique().HasFilter("[OnlineCode] IS NOT NULL").HasDatabaseName("UX_Reservation_HotelId_OnlineCode");
        builder.HasIndex(x => new { x.HotelId, x.Status }).HasDatabaseName("IX_Reservation_HotelId_Status");
        builder.HasIndex(x => new { x.HotelId, x.CreatedDate }).HasDatabaseName("IX_Reservation_HotelId_CreatedDate");
        builder.HasIndex(x => x.PartnerId).HasDatabaseName("IX_Reservation_PartnerId");
        builder.HasIndex(x => x.PartnerGroupId).HasDatabaseName("IX_Reservation_PartnerGroupId");
        builder.HasIndex(x => x.PaymentId).HasDatabaseName("IX_Reservation_PaymentId");
        builder.HasIndex(x => x.BookingStatusId).HasDatabaseName("IX_Reservation_BookingStatusId");   // đếm tham chiếu khi xoá / ngừng nguồn đặt phòng (MOD-01, DC-12)
        builder.HasIndex(x => x.OrdererCustomerId).HasDatabaseName("IX_Reservation_OrdererCustomerId");
    }
}
