using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelRoomMap"/> → <c>dbo.ChannelRoomMap</c>.</summary>
public sealed class ChannelRoomMapConfiguration : IEntityTypeConfiguration<ChannelRoomMap>
{
    public void Configure(EntityTypeBuilder<ChannelRoomMap> builder)
    {
        builder.ToTable("ChannelRoomMap", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelRoomMap");
        builder.Property(x => x.ChannelRoomCode).HasMaxLength(ChannelRoomMap.CodeMaxLength);
        builder.Property(x => x.ChannelRoomName).HasMaxLength(ChannelRoomMap.NameMaxLength);
        builder.HasIndex(x => new { x.HotelId, x.RoomTypeId }).IsUnique().HasDatabaseName("UX_ChannelRoomMap_HotelId_RoomTypeId").HasFilter(null);
        builder.HasIndex(x => new { x.HotelId, x.ChannelRoomCode }).IsUnique().HasDatabaseName("UX_ChannelRoomMap_HotelId_ChannelRoomCode").HasFilter(null);
    }
}
