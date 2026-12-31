using App.Modules.PMS.Application.HotelLink;

namespace App.Modules.PMS.Application;

/// <summary>Đọc số Hotel Link đang giữ của một đoạn ngày (tối đa <see cref="ChannelPushRules.ChunkDays"/> đêm), dùng chung cho lượt đẩy và «Đọc từ Hotel Link».</summary>
public interface IChannelInventoryReader
{
    Task<ChannelInventoryRead> ReadAsync(HotelLinkCredential credential, IReadOnlyList<string> roomCodes, DateTime from, DateTime to, CancellationToken ct = default);
}
