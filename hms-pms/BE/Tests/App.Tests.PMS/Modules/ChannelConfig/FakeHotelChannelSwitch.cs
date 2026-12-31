using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Tests.PMS.Modules.Room;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Cổng công tắc giả: ghi thẳng cột; luật thật của cổng được test ở module Khách sạn (<c>HotelChannelSwitchTests</c>).</summary>
public sealed class FakeHotelChannelSwitch(RoomServiceRig rig) : IHotelChannelSwitch
{
    public List<(int HotelId, bool Enabled, string Reason)> Calls { get; } = [];

    public string? Refusal { get; set; }

    public Task<APIResponse<HotelDTO>> SetAsync(int hotelId, bool enabled, string reason, CancellationToken ct = default)
    {
        Calls.Add((hotelId, enabled, reason));
        if (Refusal is not null)
            return Task.FromResult(new APIResponse<HotelDTO> { Status = false, Message = Refusal });
        rig.Execute($"UPDATE \"Hotel\" SET ChannelSyncEnabled = {(enabled ? 1 : 0)} WHERE Id = {hotelId}");
        return Task.FromResult(new APIResponse<HotelDTO> { Status = true });
    }
}
