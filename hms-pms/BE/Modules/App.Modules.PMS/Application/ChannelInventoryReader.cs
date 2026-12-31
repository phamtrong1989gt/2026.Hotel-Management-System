using App.Modules.PMS.Application.HotelLink;

namespace App.Modules.PMS.Application;

/// <summary>Một lần gọi cho mọi loại; Hotel Link nói <c>result = false</c> thì hỏi lại TỪNG loại để một mã sai không chặn loại khác (R-16-04-6).</summary>
public sealed class ChannelInventoryReader : IChannelInventoryReader
{
    private readonly IHotelLinkClient _link;

    public ChannelInventoryReader(IHotelLinkClient link)
    {
        _link = link;
    }

    public async Task<ChannelInventoryRead> ReadAsync(HotelLinkCredential credential, IReadOnlyList<string> roomCodes, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var read = new ChannelInventoryRead();
        var all = await CallAsync(read, credential, roomCodes, from, to, ct);
        if (all.Ok)
            return read;
        if (!all.Refused || roomCodes.Count < 2)
        {
            if (all.Refused)
                read.Rejected[roomCodes[0]] = all.Message ?? ChannelPushRules.MsgRejected;
            else
                read.Failure = all;
            return read;
        }

        foreach (var code in roomCodes)
        {
            var one = await CallAsync(read, credential, [code], from, to, ct);
            if (one.Ok)
                continue;
            if (!one.Refused)
            {
                read.Failure = one;
                return read;
            }

            read.Rejected[code] = one.Message ?? ChannelPushRules.MsgRejected;
        }

        return read;
    }

    private async Task<HotelLinkResult<HotelLinkInventoryList>> CallAsync(ChannelInventoryRead read, HotelLinkCredential credential, IReadOnlyList<string> roomCodes, DateTime from, DateTime to,
        CancellationToken ct)
    {
        var result = await _link.GetInventoryAsync(credential, roomCodes, DateOnly.FromDateTime(from), DateOnly.FromDateTime(to), ct);
        if (result.RequestPayload is { } request)
            read.Requests.Add(request);
        if (result.ResponsePayload is { } response)
            read.Responses.Add(response);
        if (result.Ok && result.Data is { } data)
            ChannelPushRules.Collect(data, from, to, read.Values);
        return result;
    }
}
