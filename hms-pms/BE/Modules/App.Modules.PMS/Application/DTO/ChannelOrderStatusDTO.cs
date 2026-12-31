using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tình trạng nhận đơn ở đầu danh sách: lần kéo gần nhất và các nguồn đã từng gửi đơn (cho ô lọc).</summary>
public class ChannelOrderStatusDTO
{
    public bool Enabled { get; set; }

    public bool Configured { get; set; }

    public EChannelMode Mode { get; set; }

    /// <summary>Giờ của lượt kéo đơn ĐẠT gần nhất (lượt hỏng không đè).</summary>
    public DateTime? LastPullAt { get; set; }

    public bool? LastPullOk { get; set; }

    public string? LastPullMessage { get; set; }

    public bool Pulling { get; set; }

    public List<string> Sources { get; set; } = [];
}
