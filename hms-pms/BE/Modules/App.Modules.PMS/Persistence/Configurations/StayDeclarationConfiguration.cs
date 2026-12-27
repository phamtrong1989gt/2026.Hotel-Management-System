using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StayDeclaration"/> — bảng <c>dbo.StayDeclaration</c> (DDL: <c>_architecture/sql-table/StayDeclaration.sql</c>), do MOD-07 sở hữu; ở module Phòng (#11) chỉ đủ để đếm <c>RoomId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class StayDeclarationConfiguration : IEntityTypeConfiguration<StayDeclaration>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL — trong đó <c>IX_StayDeclaration_RoomId</c> phục vụ đếm tham chiếu phòng (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StayDeclaration> builder)
    {
        builder.ToTable("StayDeclaration", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.ReservationRoomId, x.CustomerId }).IsUnique().HasDatabaseName("UX_StayDeclaration_HotelId_ReservationRoomId_CustomerId").HasFilter(null);
        builder.HasIndex(x => x.RoomId).HasDatabaseName("IX_StayDeclaration_RoomId");   // đếm tham chiếu phòng (module #11, DC-12)
        builder.HasIndex(x => x.ReservationId).HasDatabaseName("IX_StayDeclaration_ReservationId");
        // Module sở hữu #37 (Declaration): đủ chỉ mục của DDL — lọc khoảng ngày đến / trạng thái (F01, F03, F04), tìm theo khách / quốc tịch / lô.
        builder.HasIndex(x => new { x.HotelId, x.ArrivedAt }).HasDatabaseName("IX_StayDeclaration_HotelId_ArrivedAt");
        builder.HasIndex(x => new { x.HotelId, x.Status }).HasDatabaseName("IX_StayDeclaration_HotelId_Status");
        builder.HasIndex(x => x.CustomerId).HasDatabaseName("IX_StayDeclaration_CustomerId");
        builder.HasIndex(x => x.NationalityId).HasDatabaseName("IX_StayDeclaration_NationalityId");
        builder.HasIndex(x => x.LastExportId).HasDatabaseName("IX_StayDeclaration_LastExportId");
    }
}
