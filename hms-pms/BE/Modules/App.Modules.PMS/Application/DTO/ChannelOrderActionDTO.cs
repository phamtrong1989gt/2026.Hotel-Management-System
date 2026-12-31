using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Thử lại / Áp dù hết phòng: trạng thái đơn sau khi áp.</summary>
public class ChannelOrderActionDTO
{
    public EChannelOrderStatus Status { get; set; }

    public string? ReasonCode { get; set; }

    public string? ReasonMessage { get; set; }
}
