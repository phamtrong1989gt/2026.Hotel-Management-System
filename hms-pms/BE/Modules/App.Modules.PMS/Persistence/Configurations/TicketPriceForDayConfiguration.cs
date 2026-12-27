using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TicketPriceForDay"/> — bảng <c>dbo.TicketPriceForDay</c> (DDL: <c>_architecture/sql-table/TicketPriceForDay.sql</c>), do MOD-04 sở hữu; ở module Loại phòng chỉ đủ để đếm <c>RoomTypeId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Độ chính xác <c>Price</c> lấy từ <c>[Precision]</c> trên entity; cột <c>Date</c> là <c>datetime2</c> (chỉ dùng phần ngày — CHECK ở CSDL). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TicketPriceForDayConfiguration : IEntityTypeConfiguration<TicketPriceForDay>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL — duy nhất <c>(HotelId, PartnerGroupId, RoomTypeId, Date)</c>, cùng <c>IX_TicketPriceForDay_RoomTypeId</c> phục vụ đếm tham chiếu loại phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TicketPriceForDay> builder)
    {
        builder.ToTable("TicketPriceForDay", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.PartnerGroupId, x.RoomTypeId, x.Date }).IsUnique().HasDatabaseName("UX_TicketPriceForDay_HotelId_PartnerGroupId_RoomTypeId_Date");
        builder.HasIndex(x => x.RoomTypeId).HasDatabaseName("IX_TicketPriceForDay_RoomTypeId");   // đếm tham chiếu loại phòng (module #10, DC-12)
        builder.HasIndex(x => x.PartnerGroupId).HasDatabaseName("IX_TicketPriceForDay_PartnerGroupId");

        // Cập nhật / xoá CÓ ĐIỀU KIỆN theo giá đã nạp (R-04-01-25, module Giá theo ngày #21): câu UPDATE / DELETE kèm WHERE Price = giá lúc nạp, chạm 0 dòng ⇒ DbUpdateConcurrencyException. Không đổi lược đồ CSDL.
        builder.Property(x => x.Price).IsConcurrencyToken();

        builder.Property(x => x.RatePlanId);   // NULL = gói giá mặc định; chưa dùng (A-237)
    }
}
