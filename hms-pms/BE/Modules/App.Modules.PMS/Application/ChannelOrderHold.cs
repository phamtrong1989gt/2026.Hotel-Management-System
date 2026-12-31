using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

public sealed record ChannelOrderHold(int ChannelOrderId, string ChannelOrderCode, string? SourceName, EChannelOrderStatus Status, int RoomTypeId, DateTime Night, int Rooms);
