using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="ShiftOpeningEdit"/> — bảng <c>dbo.ShiftOpeningEdit</c> (DDL: <c>_architecture/sql-table/ShiftOpeningEdit.sql</c>); chỉ ghi thêm.</summary>
public sealed class ShiftOpeningEditConfiguration : IEntityTypeConfiguration<ShiftOpeningEdit>
{
    /// <summary>Cấu hình bảng và chỉ mục.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<ShiftOpeningEdit> builder)
    {
        builder.ToTable("ShiftOpeningEdit", "dbo");

        builder.Property(x => x.BusinessDate).HasColumnType("date");

        builder.HasIndex(x => new { x.ShiftId, x.CreatedDate }).HasDatabaseName("IX_ShiftOpeningEdit_ShiftId");
    }
}
