using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelConnection"/> → <c>dbo.ChannelConnection</c>. Cột mã hoá <c>AuthKeyEnc</c> do lõi gắn theo nhãn <c>[EncryptedColumn]</c>.</summary>
public sealed class ChannelConnectionConfiguration : IEntityTypeConfiguration<ChannelConnection>
{
    public void Configure(EntityTypeBuilder<ChannelConnection> builder)
    {
        builder.ToTable("ChannelConnection", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelConnection");
        builder.Property(x => x.ProviderCode).HasMaxLength(30);
        builder.Property(x => x.PropertyCode).HasMaxLength(ChannelConnection.PropertyCodeMaxLength);
        builder.Property(x => x.Mode).HasColumnType("tinyint");
        builder.Property(x => x.WebhookKey).HasMaxLength(ChannelConnection.WebhookKeyMaxLength);
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_ChannelConnection_HotelId").HasFilter(null);
        builder.HasIndex(x => x.WebhookKey).IsUnique().HasDatabaseName("UX_ChannelConnection_WebhookKey").HasFilter(null);
    }
}
