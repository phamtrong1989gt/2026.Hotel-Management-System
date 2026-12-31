namespace App.Modules.PMS.Application.Command;

/// <summary>Đã xử lý tay (R-16-07-16): lý do, và mã đặt phòng tương ứng với đơn mới / sửa.</summary>
public class ChannelOrderHandleCommand
{
    public int Id { get; set; }

    public string? Reason { get; set; }

    public string? BookingCode { get; set; }
}
