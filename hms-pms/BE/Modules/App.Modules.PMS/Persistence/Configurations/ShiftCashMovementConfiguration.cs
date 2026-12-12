using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="ShiftCashMovement"/> — bảng <c>dbo.ShiftCashMovement</c> (DDL: <c>_architecture/sql-table/ShiftCashMovement.sql</c>); đợt 1 chỉ đọc.</summary>
public sealed class ShiftCashMovementConfiguration : IEntityTypeConfiguration<ShiftCashMovement>
{
    /// <summary>Cấu hình bảng, enum tinyint và chỉ mục.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<ShiftCashMovement> builder)
    {
        builder.ToTable("ShiftCashMovement", "dbo");

        builder.Property(x => x.Type).HasConversion<byte>();
        builder.Property(x => x.ApprovalStatus).HasConversion<byte?>();
        builder.Property(x => x.BusinessDate).HasColumnType("date");
        builder.Property(x => x.DecidedBusinessDate).HasColumnType("date");
        builder.Property(x => x.VoidedBusinessDate).HasColumnType("date");

        builder.HasIndex(x => new { x.ShiftId, x.Type }).HasDatabaseName("IX_ShiftCashMovement_ShiftId");
        builder.HasIndex(x => new { x.HotelId, x.ApprovalStatus }).HasDatabaseName("IX_ShiftCashMovement_HotelId_ApprovalStatus");
    }
}
