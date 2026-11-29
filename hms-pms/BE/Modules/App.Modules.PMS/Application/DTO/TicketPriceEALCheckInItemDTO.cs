using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mốc giờ lệch kèm bảy giá theo thứ (F-04-03; R-04-03-14…20, 27).</summary>
public class TicketPriceEALCheckInItemDTO
{
    /// <summary>Id mốc.</summary>
    public int Id { get; set; }

    /// <summary>Tiêu đề cha.</summary>
    public int TicketPriceEALCheckInId { get; set; }

    /// <summary>Loại mốc.</summary>
    public ETicketPriceEALCheckInItemType Type { get; set; }

    /// <summary>Số giờ lệch.</summary>
    public int Hour { get; set; }

    /// <summary>Giá Thứ hai.</summary>
    public decimal PriceMonday { get; set; }

    /// <summary>Giá Thứ ba.</summary>
    public decimal PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư.</summary>
    public decimal PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm.</summary>
    public decimal PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu.</summary>
    public decimal PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy.</summary>
    public decimal PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật.</summary>
    public decimal PriceSunday { get; set; }

    /// <summary>Giá đã gồm thuế phí.</summary>
    public bool? IsNET { get; set; }
}
