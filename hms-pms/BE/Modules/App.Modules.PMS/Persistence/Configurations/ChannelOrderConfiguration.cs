using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Ánh xạ <see cref="ChannelOrder"/> → <c>dbo.ChannelOrder</c>. <c>Status</c> và <c>UpdatedDate</c> là concurrency token: hai lượt cùng nhận một đơn thì một lượt thua.</summary>
public sealed class ChannelOrderConfiguration : IEntityTypeConfiguration<ChannelOrder>
{
    public void Configure(EntityTypeBuilder<ChannelOrder> builder)
    {
        builder.ToTable("ChannelOrder", "dbo");
        builder.HasKey(x => x.Id).HasName("PK_ChannelOrder");
        builder.Property(x => x.ChannelOrderCode).HasMaxLength(ChannelOrder.CodeMaxLength);
        builder.Property(x => x.OtaReference).HasMaxLength(ChannelOrder.CodeMaxLength);
        builder.Property(x => x.SourceName).HasMaxLength(ChannelOrder.SourceNameMaxLength);
        builder.Property(x => x.NotificationType).HasColumnType("tinyint");
        builder.Property(x => x.VersionHash).HasColumnType("char(64)");
        builder.Property(x => x.Status).HasColumnType("tinyint").IsConcurrencyToken();
        builder.Property(x => x.ReasonCode).HasMaxLength(ChannelOrder.ReasonCodeMaxLength);
        builder.Property(x => x.ReasonMessage).HasMaxLength(ChannelOrder.ReasonMessageMaxLength);
        builder.Property(x => x.GuestName).HasMaxLength(ChannelOrder.GuestNameMaxLength);
        builder.Property(x => x.ArrivalDate).HasColumnType("date");
        builder.Property(x => x.DepartureDate).HasColumnType("date");
        builder.Property(x => x.RoomsText).HasMaxLength(ChannelOrder.RoomsTextMaxLength);
        builder.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
        builder.Property(x => x.CurrencyCode).HasMaxLength(ChannelOrder.CurrencyMaxLength);
        builder.Property(x => x.ReceivedVia).HasColumnType("tinyint");
        builder.Property(x => x.AckState).HasColumnType("tinyint");
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
        builder.HasIndex(x => new { x.HotelId, x.ChannelOrderCode, x.VersionHash }).IsUnique().HasDatabaseName("UX_ChannelOrder_HotelId_Code_Version").HasFilter(null);
        builder.HasIndex(x => new { x.HotelId, x.Status, x.NextAttemptAt }).HasDatabaseName("IX_ChannelOrder_HotelId_Status_NextAttemptAt");
        builder.HasIndex(x => new { x.HotelId, x.ReceivedAt }).IsDescending(false, true).HasDatabaseName("IX_ChannelOrder_HotelId_ReceivedAt");
    }
}
