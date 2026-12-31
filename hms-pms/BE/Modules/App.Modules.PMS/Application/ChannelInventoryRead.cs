using App.Modules.PMS.Application.HotelLink;

namespace App.Modules.PMS.Application;

/// <summary>Số Hotel Link đang giữ của một đoạn ngày. Ô không có trong <see cref="Values"/> = CHƯA BIẾT, khác với 0 (R-16-04-5).</summary>
public sealed class ChannelInventoryRead
{
    public Dictionary<(string RoomCode, DateTime Night), int> Values { get; } = [];

    /// <summary>Loại phòng bị Hotel Link từ chối (R-16-04-6) và câu của họ.</summary>
    public Dictionary<string, string> Rejected { get; } = new(StringComparer.Ordinal);

    /// <summary>Lỗi làm hỏng cả đoạn (mạng, xác thực, trả lời không đọc được).</summary>
    public HotelLinkResult<HotelLinkInventoryList>? Failure { get; set; }

    public List<string> Requests { get; } = [];

    public List<string> Responses { get; } = [];
}
