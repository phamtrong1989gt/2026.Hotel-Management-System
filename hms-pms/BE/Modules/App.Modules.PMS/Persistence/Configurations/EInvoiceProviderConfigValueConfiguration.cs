using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="EInvoiceProviderConfigValue"/> — bảng <c>dbo.EInvoiceProviderConfigValue</c> (DDL: <c>_architecture/sql-table/EInvoiceProviderConfigValue.sql</c>). Không khoá ngoại vật lý (A-60).
/// Cột mã hoá <c>ValueEnc</c> do <c>GlobalModelRules</c> của lõi gắn theo nhãn <c>[EncryptedColumn]</c>.
/// </summary>
public sealed class EInvoiceProviderConfigValueConfiguration : IEntityTypeConfiguration<EInvoiceProviderConfigValue>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất theo cấu hình + tên khoá. Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceProviderConfigValue> builder)
    {
        builder.ToTable("EInvoiceProviderConfigValue", "dbo");

        builder.HasIndex(x => new { x.ProviderConfigId, x.KeyName }).IsUnique().HasDatabaseName("UX_EInvoiceProviderConfigValue_ProviderConfigId_KeyName");
    }
}
