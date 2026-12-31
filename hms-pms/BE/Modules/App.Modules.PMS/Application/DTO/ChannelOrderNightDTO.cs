namespace App.Modules.PMS.Application.DTO;

/// <summary>Giá một đêm kênh gửi (một phòng, tiền của kênh).</summary>
public class ChannelOrderNightDTO
{
    public DateOnly Date { get; set; }

    public string ChannelRoom { get; set; } = string.Empty;

    public decimal? Price { get; set; }
}
