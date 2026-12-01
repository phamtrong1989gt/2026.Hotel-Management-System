using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="FolioSetting"/> — bảng <c>dbo.FolioSetting</c> (DDL <c>_architecture/sql-table/FolioSetting.sql</c>); một dòng mỗi khách sạn (<c>UX_FolioSetting_HotelId</c>).</summary>
public sealed class FolioSettingConfiguration : IEntityTypeConfiguration<FolioSetting>
{
    /// <summary>Cấu hình bảng và chỉ mục duy nhất.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<FolioSetting> builder)
    {
        builder.ToTable("FolioSetting", "dbo");

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_FolioSetting_HotelId");
    }
}
