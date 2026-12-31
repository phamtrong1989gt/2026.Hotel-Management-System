using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelSyncLog"/> → <c>dbo.ChannelSyncLog</c>.</summary>
public sealed class ChannelSyncLogConfiguration : IEntityTypeConfiguration<ChannelSyncLog>
{
    public void Configure(EntityTypeBuilder<ChannelSyncLog> builder)
    {
        builder.ToTable("ChannelSyncLog", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelSyncLog");
        builder.Property(x => x.Operation).HasColumnType("tinyint");
        builder.Property(x => x.Result).HasColumnType("tinyint");
        builder.Property(x => x.Scope).HasMaxLength(ChannelSyncLog.ScopeMaxLength);
        builder.Property(x => x.ErrorCode).HasMaxLength(ChannelSyncLog.ErrorCodeMaxLength);
        builder.Property(x => x.Message).HasMaxLength(ChannelSyncLog.MessageMaxLength);
        builder.HasIndex(x => new { x.HotelId, x.CreatedDate }).IsDescending(false, true).HasDatabaseName("IX_ChannelSyncLog_HotelId_CreatedDate");
        builder.HasIndex(x => x.CreatedDate).HasDatabaseName("IX_ChannelSyncLog_CreatedDate");
    }
}
