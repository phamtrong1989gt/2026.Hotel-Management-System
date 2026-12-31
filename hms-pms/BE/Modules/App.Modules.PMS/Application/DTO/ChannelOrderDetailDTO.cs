using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Chi tiết một đơn kênh: nội dung kênh gửi, giá theo đêm và nhật ký xử lý.</summary>
public class ChannelOrderDetailDTO : ChannelOrderDTO
{
    public EChannelReceivedVia ReceivedVia { get; set; }

    public EChannelAckState AckState { get; set; }

    public DateTime? AckedAt { get; set; }

    public DateTime? AppliedAt { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Country { get; set; }

    public string? Note { get; set; }

    /// <summary>Dữ liệu khách đã xoá sau 30 ngày (R-16-06-14).</summary>
    public bool PersonalDataCleared { get; set; }

    public decimal? Deposit { get; set; }

    public decimal? TaxFee { get; set; }

    public decimal? TaxFeeOnArrival { get; set; }

    public string? Discount { get; set; }

    public string? PayAtHotel { get; set; }

    public decimal? PaymentFee { get; set; }

    public List<ChannelOrderExtraDTO> Extras { get; set; } = [];

    public List<ChannelOrderRoomDTO> Rooms { get; set; } = [];

    public List<ChannelOrderNightDTO> Nights { get; set; } = [];

    public List<ChannelOrderEventDTO> Events { get; set; } = [];
}
