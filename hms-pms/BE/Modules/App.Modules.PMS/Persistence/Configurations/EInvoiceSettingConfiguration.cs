using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="EInvoiceSetting"/> — bảng <c>dbo.EInvoiceSetting</c> (DDL: <c>_architecture/sql-table/EInvoiceSetting.sql</c>). KHÔNG khai giá trị mặc định của cột (trống là giá trị hợp lệ của <c>LateInvoiceWarnDays</c>).
/// </summary>
public sealed class EInvoiceSettingConfiguration : IEntityTypeConfiguration<EInvoiceSetting>
{
    /// <summary>Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất theo khách sạn (R-09-04-27). Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<EInvoiceSetting> builder)
    {
        builder.ToTable("EInvoiceSetting", "dbo");

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_EInvoiceSetting_HotelId");
    }
}
