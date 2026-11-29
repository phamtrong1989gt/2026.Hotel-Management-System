namespace App.Modules.PMS.Application.DTO;

/// <summary>Mốc giờ của giá theo giờ trả cho giao diện (R-04-02-26).</summary>
public class TicketPriceForHourItemDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Tiêu đề cha.</summary>
    public int TicketPriceForHourId { get; set; }

    /// <summary>Số giờ.</summary>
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
