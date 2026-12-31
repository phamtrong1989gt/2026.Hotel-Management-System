namespace App.Modules.PMS.Application;

/// <summary>Giá MỘT phòng của một đêm, theo tiền tệ của kênh, đã gồm thuế phí.</summary>
public sealed class ChannelOrderNight
{
    public DateOnly Date { get; set; }

    public decimal? Price { get; set; }
}
