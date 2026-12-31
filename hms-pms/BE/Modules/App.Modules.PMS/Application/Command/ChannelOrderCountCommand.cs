using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Điều kiện lọc của danh sách Đơn kênh, dùng chung cho chip đếm (không lọc theo trạng thái).</summary>
public class ChannelOrderCountCommand
{
    public string? Code { get; set; }

    public string? GuestName { get; set; }

    public string? Source { get; set; }

    public string? ReservationCode { get; set; }

    public DateTime? ArrivalFrom { get; set; }

    public DateTime? ArrivalTo { get; set; }

    public EChannelNotificationType? Type { get; set; }
}
