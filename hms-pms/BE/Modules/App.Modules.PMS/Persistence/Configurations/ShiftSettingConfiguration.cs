using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="ShiftSetting"/> — bảng <c>dbo.ShiftSetting</c> (DDL: <c>_architecture/sql-table/ShiftSetting.sql</c>); một dòng mỗi khách sạn (<c>UX_ShiftSetting_HotelId</c>).</summary>
public sealed class ShiftSettingConfiguration : IEntityTypeConfiguration<ShiftSetting>
{
    /// <summary>Cấu hình bảng và chỉ mục duy nhất.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<ShiftSetting> builder)
    {
        builder.ToTable("ShiftSetting", "dbo");

        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_ShiftSetting_HotelId");
    }
}
