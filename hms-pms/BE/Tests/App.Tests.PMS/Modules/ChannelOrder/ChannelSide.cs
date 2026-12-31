using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Một yêu cầu (một scope DI) của đường đơn kênh: cùng DbContext với dịch vụ Đặt phòng thật.</summary>
public sealed record ChannelSide(
    ReservationRequest Reservation,
    ChannelOrderRepository Orders,
    ChannelReservationGateway Gateway,
    ChannelOrderApplier Applier,
    ChannelPullRunner Runner,
    ChannelOrderService Service,
    ChannelOrderCleaner Cleaner,
    ChannelOrderHoldView Holds,
    ChannelConnectionStateStore States);
