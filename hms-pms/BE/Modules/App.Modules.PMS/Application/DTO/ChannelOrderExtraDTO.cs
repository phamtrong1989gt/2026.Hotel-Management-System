namespace App.Modules.PMS.Application.DTO;

/// <summary>Dịch vụ kèm theo kênh gửi (chỉ để xem).</summary>
public class ChannelOrderExtraDTO
{
    public string? Name { get; set; }

    public decimal? Quantity { get; set; }

    public decimal? Amount { get; set; }
}
