using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Complaint"/> — bảng <c>dbo.Complaint</c> (DDL: <c>_architecture/sql-table/Complaint.sql</c>), do MOD-13 sở hữu; ở đây chỉ đủ để module ComplaintCategory đếm <c>ComplaintCategoryId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Cột <c>tinyint</c> ánh xạ enum <c>byte</c> mặc định của EF, cột <c>date</c> ánh xạ <c>DateOnly</c>; độ dài cột lấy từ <c>[MaxLength]</c> trên entity. Các ràng buộc CHECK của DDL ở CSDL, không khai ở model.
/// </summary>
public sealed class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục của DDL (duy nhất giao dịch đền bù / hoàn tiền có lọc, tìm danh sách F04 — trong đó <c>IX_Complaint_ComplaintCategoryId</c> phục vụ đếm tham chiếu loại khiếu nại, DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.ToTable("Complaint", "dbo");

        builder.HasIndex(x => x.TransactionId).IsUnique().HasFilter("[TransactionId] IS NOT NULL").HasDatabaseName("UX_Complaint_TransactionId");
        builder.HasIndex(x => x.RefundTransactionId).IsUnique().HasFilter("[RefundTransactionId] IS NOT NULL").HasDatabaseName("UX_Complaint_RefundTransactionId");
        builder.HasIndex(x => new { x.HotelId, x.Status, x.CreatedDate }).HasDatabaseName("IX_Complaint_HotelId_Status_CreatedDate");
        builder.HasIndex(x => new { x.HotelId, x.AssignedUserId }).HasDatabaseName("IX_Complaint_HotelId_AssignedUserId");
        builder.HasIndex(x => x.ReservationId).HasDatabaseName("IX_Complaint_ReservationId");
        builder.HasIndex(x => new { x.HotelId, x.RoomId }).HasDatabaseName("IX_Complaint_HotelId_RoomId");
        builder.HasIndex(x => new { x.HotelId, x.DateSystem }).HasDatabaseName("IX_Complaint_HotelId_DateSystem");
        builder.HasIndex(x => x.ComplaintCategoryId).HasDatabaseName("IX_Complaint_ComplaintCategoryId");   // đếm tham chiếu khi xoá / ngừng loại khiếu nại (MOD-01, DC-12)
        builder.HasIndex(x => x.RoomId).HasDatabaseName("IX_Complaint_RoomId");
    }
}
