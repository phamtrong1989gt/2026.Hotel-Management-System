using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TicketPriceEALCheckIn"/> — bảng <c>dbo.TicketPriceEALCheckIn</c> (DDL: <c>_architecture/sql-table/TicketPriceEALCheckIn.sql</c>), do MOD-04 sở hữu; ở module Loại phòng chỉ đủ để đếm <c>RoomTypeId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60); độ dài cột lấy từ <c>[MaxLength]</c> trên entity. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TicketPriceEALCheckInConfiguration : IEntityTypeConfiguration<TicketPriceEALCheckIn>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL — duy nhất <c>(HotelId, Name)</c>, duy nhất LỌC tiêu đề đang bật <c>(HotelId, RoomTypeId, PartnerGroupId)</c> khi <c>IsActive = 1</c> (BR-M04-089), cùng <c>IX_TicketPriceEALCheckIn_RoomTypeId</c> phục vụ đếm tham chiếu loại phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TicketPriceEALCheckIn> builder)
    {
        builder.ToTable("TicketPriceEALCheckIn", "dbo");
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();   // khoá lạc quan (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): UPDATE / DELETE chạm 0 dòng khi người khác vừa ghi ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE

        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_TicketPriceEALCheckIn_HotelId_Name");
        builder.HasIndex(x => new { x.HotelId, x.RoomTypeId, x.PartnerGroupId }).IsUnique().HasFilter("[IsActive] = 1").HasDatabaseName("UX_TicketPriceEALCheckIn_HotelId_RoomTypeId_PartnerGroupId_Active");
        builder.HasIndex(x => x.RoomTypeId).HasDatabaseName("IX_TicketPriceEALCheckIn_RoomTypeId");   // đếm tham chiếu loại phòng (module #10, DC-12)
        builder.HasIndex(x => x.PartnerGroupId).HasDatabaseName("IX_TicketPriceEALCheckIn_PartnerGroupId");
    }
}
