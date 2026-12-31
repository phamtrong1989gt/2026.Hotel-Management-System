namespace App.Modules.PMS.Application.Command;

/// <summary>Việc bắt buộc lý do trên một đơn kênh: Bỏ qua (R-16-07-17), Áp dù hết phòng (R-16-07-15).</summary>
public class ChannelOrderReasonCommand
{
    public int Id { get; set; }

    public string? Reason { get; set; }
}
