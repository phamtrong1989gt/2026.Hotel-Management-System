using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.ChannelOrder;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Một yêu cầu của module đồng bộ phòng: cùng DbContext với đường đơn kênh và đặt phòng thật.</summary>
public sealed record SyncSide(
    ChannelSide Orders,
    OperationalContext Db,
    ChannelRoomNumbers Numbers,
    ChannelPushRunner Push,
    ChannelAutoPush Auto,
    ChannelSyncService Service,
    ChannelSyncCleaner Cleaner,
    ChannelChangeRepository Changes,
    ChannelLinkSettingsReader Settings,
    ChannelConnectionStateStore States,
    ReservationAvailability Availability,
    Func<IChannelOrderHoldView, IReservationAvailability, ChannelRoomNumbers> NumbersWith);
