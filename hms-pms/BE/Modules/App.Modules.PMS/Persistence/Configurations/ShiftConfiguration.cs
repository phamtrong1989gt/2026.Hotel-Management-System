using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="Shift"/> — bảng <c>dbo.Shift</c> (DDL: <c>_architecture/sql-table/Shift.sql</c>). Chỉ mục duy nhất LỌC <c>UX_Shift_HotelId_UserId_Open</c> (Status khác 1) là chốt cuối của INV-18 (R-10-01-7).</summary>
public sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    /// <summary>Cấu hình bảng, kiểu enum tinyint và các chỉ mục.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.ToTable("Shift", "dbo");

        builder.Property(x => x.Status).HasConversion<byte>();
        builder.Property(x => x.CloseKind).HasConversion<byte?>();
        builder.Property(x => x.BusinessDate).HasColumnType("date");
        builder.Property(x => x.ClosedBusinessDate).HasColumnType("date");
        builder.Property(x => x.FirstCountedBusinessDate).HasColumnType("date");

        builder.HasIndex(x => new { x.HotelId, x.UserId }).IsUnique().HasFilter("[Status] <> 1").HasDatabaseName("UX_Shift_HotelId_UserId_Open");
        builder.HasIndex(x => new { x.HotelId, x.OpenedAt }).HasDatabaseName("IX_Shift_HotelId_OpenedAt");
        builder.HasIndex(x => new { x.HotelId, x.UserId, x.OpenedAt }).HasDatabaseName("IX_Shift_HotelId_UserId_OpenedAt");
        builder.HasIndex(x => new { x.HotelId, x.Status, x.ClosedAt }).HasDatabaseName("IX_Shift_HotelId_Status_ClosedAt");
        builder.HasIndex(x => new { x.HotelId, x.ShiftDefinitionId }).HasDatabaseName("IX_Shift_HotelId_ShiftDefinitionId");
    }
}
