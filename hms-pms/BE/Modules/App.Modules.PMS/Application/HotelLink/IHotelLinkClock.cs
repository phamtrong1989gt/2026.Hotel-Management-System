namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Đồng hồ và hàm chờ của bộ gọi Hotel Link — tách ra để test không phải đợi thật.</summary>
public interface IHotelLinkClock
{
    /// <summary>Mốc đo khoảng (UTC) — KHÔNG dùng làm ngày nghiệp vụ.</summary>
    DateTime Now { get; }

    Task DelayAsync(TimeSpan delay, CancellationToken ct);
}
