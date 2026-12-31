using App.Modules.PMS.Application.HotelLink;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Hotel Link giả cho đường nhận đơn — KHÔNG gọi mạng.</summary>
public sealed class FakeOrderHotelLink : IHotelLinkClient
{
    public List<HotelLinkBooking> Bookings { get; set; } = [];

    /// <summary>Mã đã báo «đã nhận», theo thứ tự gọi.</summary>
    public List<string> Acked { get; } = [];

    public int Fetches { get; private set; }

    /// <summary>Khoảng ngày và cách lọc của từng lần đọc đơn.</summary>
    public List<(DateOnly From, DateOnly To, HotelLinkDateFilter Filter)> Requests { get; } = [];

    public HotelLinkErrorKind? FetchError { get; set; }

    public HotelLinkErrorKind? AckError { get; set; }

    /// <summary>Chạy trong lúc đang chờ Hotel Link trả lời (đua hai lượt, đổi cấu hình giữa chừng).</summary>
    public Func<Task>? WhileFetching { get; set; }

    public async Task<HotelLinkResult<HotelLinkBookingList>> GetBookingsAsync(HotelLinkCredential credential, DateOnly startDate, DateOnly endDate, HotelLinkDateFilter filter, CancellationToken ct = default)
    {
        Fetches++;
        Requests.Add((startDate, endDate, filter));
        if (WhileFetching is { } hook)
        {
            WhileFetching = null;
            await hook();
        }

        return FetchError is { } error
            ? new HotelLinkResult<HotelLinkBookingList> { Error = error, Message = "lỗi giả" }
            : new HotelLinkResult<HotelLinkBookingList> { Data = new HotelLinkBookingList { Bookings = [.. Bookings] } };
    }

    public Task<HotelLinkResult<HotelLinkNothing>> ReadNotificationAsync(HotelLinkCredential credential, IReadOnlyList<string> bookingIds, CancellationToken ct = default)
    {
        if (AckError is { } failed)
            return Task.FromResult(new HotelLinkResult<HotelLinkNothing> { Error = failed, Message = "lỗi giả" });
        Acked.AddRange(bookingIds);
        return Task.FromResult(new HotelLinkResult<HotelLinkNothing> { Data = new HotelLinkNothing() });
    }

    public Task<HotelLinkResult<HotelLinkRoomList>> GetRoomTypesAsync(HotelLinkCredential credential, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<HotelLinkResult<HotelLinkInventoryList>> GetInventoryAsync(HotelLinkCredential credential, IReadOnlyList<string> roomIds, DateOnly from, DateOnly to, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<HotelLinkResult<HotelLinkNothing>> SaveInventoryAsync(HotelLinkCredential credential, IReadOnlyList<HotelLinkInventoryLine> lines, CancellationToken ct = default) => throw new NotSupportedException();
}
