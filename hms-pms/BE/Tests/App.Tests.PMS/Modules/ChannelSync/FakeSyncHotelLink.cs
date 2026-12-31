using App.Modules.PMS.Application.HotelLink;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Hotel Link giả giữ số phòng theo (mã loại, đêm) — KHÔNG gọi mạng.</summary>
public sealed class FakeSyncHotelLink : IHotelLinkClient
{
    public Dictionary<(string Room, DateOnly Night), int> Inventory { get; } = [];

    public List<(IReadOnlyList<string> Rooms, DateOnly From, DateOnly To)> Gets { get; } = [];

    public List<List<HotelLinkInventoryLine>> Saves { get; } = [];

    /// <summary>Loại bị trả <c>result = false</c> khi lưu / khi đọc.</summary>
    public HashSet<string> RefusedOnSave { get; } = [];

    public HashSet<string> RefusedOnGet { get; } = [];

    public HotelLinkErrorKind? GetError { get; set; }

    public HotelLinkErrorKind? SaveError { get; set; }

    /// <summary>Từ lần đọc thứ mấy thì lỗi (1 = lần đầu).</summary>
    public int GetErrorFrom { get; set; } = 1;

    public string? RefusalMessage { get; set; }

    public Func<Task>? OnGet { get; set; }

    public Func<Task>? OnSave { get; set; }

    public async Task<HotelLinkResult<HotelLinkInventoryList>> GetInventoryAsync(HotelLinkCredential credential, IReadOnlyList<string> roomIds, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        Gets.Add((roomIds.ToList(), from, to));
        if (OnGet is { } hook)
            await hook();
        if (GetError is { } error && Gets.Count >= GetErrorFrom)
            return new HotelLinkResult<HotelLinkInventoryList> { Error = error, Message = "lỗi giả" };
        if (roomIds.Any(RefusedOnGet.Contains))
            return new HotelLinkResult<HotelLinkInventoryList> { Error = HotelLinkErrorKind.VinhVien, Refused = true, Message = "Room not found" };
        var list = new HotelLinkInventoryList
        {
            Inventories = roomIds.Select(room => new HotelLinkInventory
            {
                RoomId = room,
                Availabilities = Inventory.Where(x => x.Key.Room == room && x.Key.Night >= from && x.Key.Night <= to)
                    .Select(x => new HotelLinkAvailability { DateRange = new HotelLinkDateRange { From = x.Key.Night, To = x.Key.Night }, Quantity = x.Value }).ToList(),
            }).ToList(),
        };
        return new HotelLinkResult<HotelLinkInventoryList> { Data = list, RequestPayload = "{\"get\":1}", ResponsePayload = "{\"result\":true}" };
    }

    public async Task<HotelLinkResult<HotelLinkNothing>> SaveInventoryAsync(HotelLinkCredential credential, IReadOnlyList<HotelLinkInventoryLine> lines, CancellationToken ct = default)
    {
        Saves.Add(lines.ToList());
        if (OnSave is { } hook)
            await hook();
        const string request = "{\"save\":1}";
        if (SaveError is { } error)
            return new HotelLinkResult<HotelLinkNothing> { Error = error, Message = "lỗi giả", RequestPayload = request };
        if (lines.Any(x => RefusedOnSave.Contains(x.RoomId)))
            return new HotelLinkResult<HotelLinkNothing> { Error = HotelLinkErrorKind.VinhVien, Refused = true, Message = RefusalMessage ?? "Invalid room " + lines[0].RoomId, RequestPayload = request };
        foreach (var line in lines)
            for (var night = line.From; night <= line.To; night = night.AddDays(1))
                Inventory[(line.RoomId, night)] = line.Quantity;
        return new HotelLinkResult<HotelLinkNothing> { Data = new HotelLinkNothing(), RequestPayload = request, ResponsePayload = "{\"result\":true}" };
    }

    public Task<HotelLinkResult<HotelLinkRoomList>> GetRoomTypesAsync(HotelLinkCredential credential, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<HotelLinkResult<HotelLinkBookingList>> GetBookingsAsync(HotelLinkCredential credential, DateOnly startDate, DateOnly endDate, HotelLinkDateFilter filter, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<HotelLinkResult<HotelLinkNothing>> ReadNotificationAsync(HotelLinkCredential credential, IReadOnlyList<string> bookingIds, CancellationToken ct = default)
        => throw new NotSupportedException();
}
