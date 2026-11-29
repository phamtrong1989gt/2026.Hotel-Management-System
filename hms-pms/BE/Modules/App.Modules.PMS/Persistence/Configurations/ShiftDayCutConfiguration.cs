using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="ShiftDayCut"/> — bảng <c>dbo.ShiftDayCut</c> (DDL: <c>_architecture/sql-table/ShiftDayCut.sql</c>); đợt 1 chỉ model.</summary>
public sealed class ShiftDayCutConfiguration : IEntityTypeConfiguration<ShiftDayCut>
{
    /// <summary>Cấu hình bảng, cột <c>date</c>, <c>varchar(64)</c> và chỉ mục.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<ShiftDayCut> builder)
    {
        builder.ToTable("ShiftDayCut", "dbo");

        builder.Property(x => x.Action).HasConversion<byte>();
        builder.Property(x => x.BusinessDate).HasColumnType("date");
        builder.Property(x => x.EventId).HasMaxLength(64).IsUnicode(false);

        builder.HasIndex(x => new { x.HotelId, x.NightAuditLogId }).IsUnique().HasDatabaseName("UX_ShiftDayCut_HotelId_NightAuditLogId");
        builder.HasIndex(x => x.EventId).IsUnique().HasDatabaseName("UX_ShiftDayCut_EventId");
        builder.HasIndex(x => new { x.HotelId, x.CutAt }).HasDatabaseName("IX_ShiftDayCut_HotelId_CutAt");
    }
}
