using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>Đọc cấu hình Hotel Link của khách sạn đang mở (công tắc khách sạn + hàng kết nối, kèm khoá đã giải mã) — không giữ bản nhớ.</summary>
public sealed class ChannelLinkSettingsReader : IChannelLinkSettingsReader
{
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly IChannelConnectionRepository _connections;
    private readonly ILogger<ChannelLinkSettingsReader> _logger;

    public ChannelLinkSettingsReader(IHotelRepository hotels, IHotelContext hotelContext, IChannelConnectionRepository connections, ILogger<ChannelLinkSettingsReader> logger)
    {
        _hotels = hotels;
        _hotelContext = hotelContext;
        _connections = connections;
        _logger = logger;
    }

    public async Task<ChannelLinkSettings?> ReadAsync(CancellationToken ct = default)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        if (hotel is null)
            return null;
        var row = await _connections.GetRowAsync(ct);
        string? key = null;
        if (row is { HasAuthKey: true })
        {
            try
            {
                key = await _connections.ReadAuthKeyAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError("Đồng bộ phòng: không đọc được khoá đã lưu của khách sạn #{HotelId} ({Error})", hotelId, ex.GetType().Name);
            }
        }

        return new ChannelLinkSettings(hotelId, hotel.Status && hotel.ChannelSyncEnabled == true, row?.PropertyCode, key, row?.Mode ?? EChannelMode.Test,
            row?.PushEnabled ?? false, row?.PullEnabled ?? false, row?.PushIntervalMinutes ?? 5, row?.PushDays ?? 365, hotel.ChannelSyncChangedAt);
    }
}
