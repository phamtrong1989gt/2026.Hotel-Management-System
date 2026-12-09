using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="EInvoiceProviderConfig"/> — bảng <c>dbo.EInvoiceProviderConfig</c> (DDL: <c>_architecture/sql-table/EInvoiceProviderConfig.sql</c>). Không khoá ngoại vật lý (A-60); KHÔNG khai giá trị mặc định của cột.
/// Cột mã hoá <c>ApiSecretEnc</c>: bộ chuyển đổi + <c>varbinary(3072)</c> do <c>GlobalModelRules</c> của lõi gắn theo nhãn <c>[EncryptedColumn]</c> — KHÔNG khai ở đây. <c>HotelId</c> làm concurrency token + bộ lọc do <c>OperationalContext.ApplyHotelScope</c>.
/// </summary>
public sealed class EInvoiceProviderConfigConfiguration : IEntityTypeConfiguration<EInvoiceProviderConfig>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục theo DDL. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceProviderConfig> builder)
    {
        builder.ToTable("EInvoiceProviderConfig", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.IsActive, x.EffectiveFrom }).HasDatabaseName("IX_EInvoiceProviderConfig_HotelId_IsActive_EffectiveFrom");

        // Khoá lạc quan (A-145, khuôn CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác sửa / đóng dòng chen giữa lúc nạp và lúc lưu ⇒ chạm 0 dòng ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
