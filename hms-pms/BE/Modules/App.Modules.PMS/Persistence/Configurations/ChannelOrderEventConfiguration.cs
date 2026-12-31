using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelOrderEvent"/> → <c>dbo.ChannelOrderEvent</c>.</summary>
public sealed class ChannelOrderEventConfiguration : IEntityTypeConfiguration<ChannelOrderEvent>
{
    public void Configure(EntityTypeBuilder<ChannelOrderEvent> builder)
    {
        builder.ToTable("ChannelOrderEvent", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelOrderEvent");
        builder.Property(x => x.Action).HasMaxLength(ChannelOrderEvent.ActionMaxLength);
        builder.Property(x => x.Note).HasMaxLength(ChannelOrderEvent.NoteMaxLength);
        builder.HasIndex(x => new { x.ChannelOrderId, x.CreatedDate }).HasDatabaseName("IX_ChannelOrderEvent_ChannelOrderId");
    }
}
