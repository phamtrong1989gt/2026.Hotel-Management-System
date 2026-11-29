using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Trường chung của lệnh thêm / sửa mốc giờ (R-04-02-14…17). <c>IsNET</c> do máy chủ đặt (R-04-02-19) nên không có ở lệnh.</summary>
public abstract class TicketPriceForHourItemCommandBase
{
    /// <summary>Tiêu đề cha (R-04-02-20).</summary>
    [Required(ErrorMessage = "Tiêu đề giá giờ không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tiêu đề giá giờ không hợp lệ")]
    public int? TicketPriceForHourId { get; set; }

    /// <summary>Số giờ 0..24 (R-04-02-14).</summary>
    [Required(ErrorMessage = "Số giờ không được để trống")]
    [Range(0, 24, ErrorMessage = "Số giờ phải là số nguyên từ 0 đến 24")]
    public int? Hour { get; set; }

    /// <summary>Giá Thứ hai (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Thứ hai không được để trống")]
    public decimal? PriceMonday { get; set; }

    /// <summary>Giá Thứ ba (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Thứ ba không được để trống")]
    public decimal? PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Thứ tư không được để trống")]
    public decimal? PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Thứ năm không được để trống")]
    public decimal? PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Thứ sáu không được để trống")]
    public decimal? PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Thứ bảy không được để trống")]
    public decimal? PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật (R-04-02-16/17).</summary>
    [Required(ErrorMessage = "Giá Chủ nhật không được để trống")]
    public decimal? PriceSunday { get; set; }
}
