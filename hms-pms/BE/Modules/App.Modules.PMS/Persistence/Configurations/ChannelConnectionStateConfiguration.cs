using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelConnectionState"/> → <c>dbo.ChannelConnectionState</c>. Hai mốc hạn thuê và mốc xin kéo là concurrency token: hai lượt cùng ghi thì một lượt phải đọc lại.</summary>
public sealed class ChannelConnectionStateConfiguration : IEntityTypeConfiguration<ChannelConnectionState>
{
    public void Configure(EntityTypeBuilder<ChannelConnectionState> builder)
    {
        builder.ToTable("ChannelConnectionState", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelConnectionState");
        builder.Property(x => x.LastPushMessage).HasMaxLength(ChannelConnectionState.MessageMaxLength);
        builder.Property(x => x.LastPullMessage).HasMaxLength(ChannelConnectionState.MessageMaxLength);
        builder.Property(x => x.PushLeaseUntil).IsConcurrencyToken();
        builder.Property(x => x.PullLeaseUntil).IsConcurrencyToken();
        builder.Property(x => x.PullRequestedAt).IsConcurrencyToken();   // webhook ghi chen giữa lúc đọc và lúc lưu kết quả kéo ⇒ đọc lại, không xoá mất yêu cầu
        builder.HasIndex(x => x.HotelId).IsUnique().HasDatabaseName("UX_ChannelConnectionState_HotelId").HasFilter(null);
    }
}
