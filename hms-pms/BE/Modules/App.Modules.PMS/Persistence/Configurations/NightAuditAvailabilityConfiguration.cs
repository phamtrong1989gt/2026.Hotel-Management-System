using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="NightAuditAvailability"/> — bảng <c>dbo.NightAuditAvailability</c> (DDL: <c>_architecture/sql-table/NightAuditAvailability.sql</c>), do MOD-11 sở hữu; ở module Loại phòng chỉ đủ để đếm <c>RoomTypeId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Bảng KHÔNG có <c>HotelId</c> nên KHÔNG có bộ lọc theo khách sạn; khoá chính là khoá TỔ HỢP, không có <c>Id</c>.
/// </summary>
public sealed class NightAuditAvailabilityConfiguration : IEntityTypeConfiguration<NightAuditAvailability>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính tổ hợp <c>(NightAuditLogId, RoomTypeId)</c> (DDL <c>PK_NightAuditAvailability</c>) và <c>IX_NightAuditAvailability_RoomTypeId</c> phục vụ đếm tham chiếu loại phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<NightAuditAvailability> builder)
    {
        builder.ToTable("NightAuditAvailability", "dbo");

        builder.HasKey(x => new { x.NightAuditLogId, x.RoomTypeId }).HasName("PK_NightAuditAvailability");
        builder.HasIndex(x => x.RoomTypeId).HasDatabaseName("IX_NightAuditAvailability_RoomTypeId");   // đếm tham chiếu loại phòng (module #10, DC-12)
    }
}
