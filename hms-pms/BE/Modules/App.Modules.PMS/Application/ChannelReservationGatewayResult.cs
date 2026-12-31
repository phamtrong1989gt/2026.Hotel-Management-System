namespace App.Modules.PMS.Application;

/// <summary>Kết quả một lệnh của cổng. <see cref="Code"/> ∈ <see cref="ChannelReservationGatewayCodes"/>; <see cref="Retryable"/> = lỗi tạm, thử lại được.</summary>
public sealed record ChannelReservationGatewayResult
{
    public required string Code { get; init; }

    public string? Message { get; init; }

    public int? ReservationId { get; init; }

    public string? BookingReference { get; init; }

    public bool Retryable { get; init; }

    /// <summary>Việc phụ cần ghi vào lịch sử (vd bỏ xếp phòng vì trùng lịch).</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];

    public bool Ok => Code == ChannelReservationGatewayCodes.Ok;
}
