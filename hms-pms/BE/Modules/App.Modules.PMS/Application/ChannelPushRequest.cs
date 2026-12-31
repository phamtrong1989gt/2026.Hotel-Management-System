namespace App.Modules.PMS.Application;

/// <summary>Một lượt đẩy: bên gọi ĐÃ giữ hạn thuê đẩy (<see cref="Lease"/>).</summary>
public sealed record ChannelPushRequest
{
    public required IReadOnlyList<ChannelPushTarget> Targets { get; init; }

    public required ChannelLinkSettings Settings { get; init; }

    public required DateTime Lease { get; init; }

    public bool Automatic { get; init; }

    /// <summary>Báo vé mới sau mỗi lần gia hạn để bên gọi nhả đúng vé kể cả khi lượt đứt giữa chừng.</summary>
    public Action<DateTime>? LeaseRenewed { get; init; }

    /// <summary>Chỉ gửi ô GIẢM số phòng (R-16-04-4).</summary>
    public bool OnlyDecrease { get; init; }

    /// <summary>Đẩy tay khi chưa nhận đủ đơn: ô tăng so với số kênh đang giữ không gửi.</summary>
    public bool NoIncrease { get; init; }

    /// <summary>Kéo lại đơn giữa lượt dài; <c>false</c> = không kéo được, các đoạn sau chỉ đẩy ô giảm.</summary>
    public Func<CancellationToken, Task<bool>>? PullAgain { get; init; }

    /// <summary>Gọi ngay TRƯỚC mỗi lần gửi cho từng ô sắp gửi (kết quả có thể không bao giờ biết).</summary>
    public Action<int, DateTime, int>? Sending { get; init; }

    /// <summary>Mốc <c>IHotelLinkClock</c> phải dừng gửi (R-16-04-8).</summary>
    public DateTime? Deadline { get; init; }
}
