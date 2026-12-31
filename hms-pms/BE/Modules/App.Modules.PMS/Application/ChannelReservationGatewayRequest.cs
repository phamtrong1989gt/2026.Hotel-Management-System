namespace App.Modules.PMS.Application;

/// <summary>Nội dung đơn đã đổi sang ngôn ngữ của Đặt phòng. <see cref="Version"/> = phiên bản đơn kênh (sinh <c>RequestId</c>).</summary>
public sealed record ChannelReservationGatewayRequest
{
    public required string OnlineCode { get; init; }

    public required string Version { get; init; }

    public int PartnerId { get; init; }

    public int PaymentId { get; init; }

    public int BookingStatusId { get; init; }

    public string? GuestName { get; init; }

    public string? Phone { get; init; }

    public string? Email { get; init; }

    /// <summary>Ghi chú đặt phòng — chỉ dùng khi TẠO (R-16-07-11).</summary>
    public string? Note { get; init; }

    public DateTime Arrival { get; init; }

    public DateTime Departure { get; init; }

    public IReadOnlyList<ChannelReservationGatewayRoom> Rooms { get; init; } = [];

    /// <summary>«Áp dù hết phòng» (R-16-07-15): chỉ có tác dụng khi TẠO; có giá trị = lý do người bấm.</summary>
    public string? OverbookReason { get; init; }
}
