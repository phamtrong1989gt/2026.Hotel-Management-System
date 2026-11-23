using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="RoomAdvancedNote"/> — bảng <c>dbo.RoomAdvancedNote</c> (DDL: <c>_architecture/sql-table/RoomAdvancedNote.sql</c>), do MOD-02 sở hữu; ở module AdvancedNote chỉ đủ để đếm <c>AdvancedNoteId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Bảng KHÔNG có <c>HotelId</c> nên KHÔNG có bộ lọc theo khách sạn; khoá chính là khoá GHÉP, không có <c>Id</c>.
/// </summary>
public sealed class RoomAdvancedNoteConfiguration : IEntityTypeConfiguration<RoomAdvancedNote>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính ghép <c>(RoomId, AdvancedNoteId)</c> (DDL <c>PK_RoomAdvancedNote</c>) và <c>IX_RoomAdvancedNote_AdvancedNoteId</c> phục vụ đếm tham chiếu ghi chú nâng cao (DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<RoomAdvancedNote> builder)
    {
        builder.ToTable("RoomAdvancedNote", "dbo");

        builder.HasKey(x => new { x.RoomId, x.AdvancedNoteId }).HasName("PK_RoomAdvancedNote");
        builder.HasIndex(x => x.AdvancedNoteId).HasDatabaseName("IX_RoomAdvancedNote_AdvancedNoteId");   // đếm tham chiếu ghi chú nâng cao (module #4, DC-12)
    }
}
