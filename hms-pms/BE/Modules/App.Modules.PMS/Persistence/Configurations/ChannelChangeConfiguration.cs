using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelChange"/> → <c>dbo.ChannelChange</c>.</summary>
public sealed class ChannelChangeConfiguration : IEntityTypeConfiguration<ChannelChange>
{
    public void Configure(EntityTypeBuilder<ChannelChange> builder)
    {
        builder.ToTable("ChannelChange", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelChange");
        builder.Property(x => x.SourceEventCode).HasMaxLength(10);
        builder.Property(x => x.SourceEventId).HasMaxLength(50);
        builder.Property(x => x.LastErrorCode).HasMaxLength(40);
        builder.Property(x => x.LastErrorMessage).HasMaxLength(200);
        builder.HasIndex(x => new { x.HotelId, x.Status, x.NextAttemptAt }).HasDatabaseName("IX_ChannelChange_HotelId_Status_NextAttemptAt");
    }
}
