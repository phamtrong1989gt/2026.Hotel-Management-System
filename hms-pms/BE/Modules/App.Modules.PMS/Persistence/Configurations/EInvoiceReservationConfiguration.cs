using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="EInvoiceReservation"/> — bảng <c>dbo.EInvoiceReservation</c> (DDL: <c>_architecture/sql-table/EInvoiceReservation.sql</c>); không khoá ngoại vật lý (A-60). Module #34 sở hữu; chỉ mục lọc IsLocked = 1 là chốt cuối INV-13.</summary>
public sealed class EInvoiceReservationConfiguration : IEntityTypeConfiguration<EInvoiceReservation>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceReservation> builder)
    {
        builder.ToTable("EInvoiceReservation", "dbo");

        builder.HasIndex(x => new { x.EInvoiceId, x.ReservationId, x.FolioReservationRoomId, x.Page }).IsUnique()
            .HasDatabaseName("UX_EInvoiceReservation_EInvoiceId_ReservationId_FolioReservationRoomId_Page").HasFilter(null);
        // Hai chỉ mục CÙNG bộ cột ⇒ khai theo TÊN: gọi HasIndex không tên hai lần là EF gộp làm một (mất một chỉ mục, chỉ mục còn lại đổi tên).
        builder.HasIndex(x => new { x.ReservationId, x.FolioReservationRoomId, x.Page }, "UX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page_Locked").IsUnique().HasFilter("[IsLocked] = 1");   // INV-13: chốt cuối khoá bill (R-09-02-40)
        builder.HasIndex(x => new { x.ReservationId, x.FolioReservationRoomId, x.Page }, "IX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page");
    }
}
