using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="EInvoice"/> — bảng <c>dbo.EInvoice</c> (DDL: <c>_architecture/sql-table/EInvoice.sql</c>), do chức năng hoá đơn sở hữu; ở module cấu hình CHỈ ĐỌC. Không khoá ngoại vật lý (A-60).
/// Chỉ khai chỉ mục phục vụ đọc của module này; chỉ mục duy nhất lọc và chỉ mục còn lại do module chủ bổ sung khi sinh.
/// </summary>
public sealed class EInvoiceConfiguration : IEntityTypeConfiguration<EInvoice>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ, kiểu cột <c>date</c> và hai chỉ mục đọc. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoice> builder)
    {
        builder.ToTable("EInvoice", "dbo");

        builder.Property(x => x.LegalInvoiceDate).HasColumnType("date");
        builder.Property(x => x.RelationAgreementDate).HasColumnType("date");
        builder.HasIndex(x => new { x.HotelId, x.TemplateNo, x.SeriesSymbol, x.InvoiceNumber }).IsUnique().HasFilter("[InvoiceNumber] IS NOT NULL").HasDatabaseName("UX_EInvoice_HotelId_TemplateNo_SeriesSymbol_InvoiceNumber");
        builder.HasIndex(x => new { x.HotelId, x.IssueRequestId }).IsUnique().HasFilter("[IssueRequestId] IS NOT NULL").HasDatabaseName("UX_EInvoice_HotelId_IssueRequestId");
        builder.HasIndex(x => x.RelatedInvoiceId).IsUnique().HasFilter("[RelatedInvoiceId] IS NOT NULL AND [Status] <= 1").HasDatabaseName("UX_EInvoice_RelatedInvoiceId_Open");
        builder.HasIndex(x => x.ProviderConfigId).HasDatabaseName("IX_EInvoice_ProviderConfigId");   // đếm hoá đơn dùng cấu hình (R-09-04-39)
        builder.HasIndex(x => new { x.HotelId, x.Status, x.SignedAt }).HasDatabaseName("IX_EInvoice_HotelId_Status_SignedAt");   // hoá đơn Signed chưa phát hành (R-09-04-14)
    }
}
