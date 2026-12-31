namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ thêm kênh gửi kèm — CHỈ tham khảo, không ghi vào bill (R-16-07-11).</summary>
public sealed class ChannelOrderExtra
{
    public string? Name { get; set; }

    public decimal? Quantity { get; set; }

    public decimal? Amount { get; set; }
}
