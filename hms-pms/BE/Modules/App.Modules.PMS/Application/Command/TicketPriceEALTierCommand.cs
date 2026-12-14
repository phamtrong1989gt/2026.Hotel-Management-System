using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một mốc trong lệnh lưu cả bảng phụ phí: loại (đến sớm / về muộn), giờ + đủ bảy giá (R-04-03-14…18). Ô kiểu <c>?</c> + <c>[Required]</c> để thiếu là báo thiếu, không ghi 0.</summary>
public class TicketPriceEALTierCommand
{
    /// <summary>Id mốc đang có; trống hoặc 0 = mốc mới.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Id mốc giờ không hợp lệ")]
    public int? Id { get; set; }

    /// <summary>Loại mốc — phần «Đến sớm» hay «Về muộn»; không đổi được ở mốc đã lưu (R-04-03-14).</summary>
    [Required(ErrorMessage = "Loại mốc không được để trống")]
    [EnumDataType(typeof(ETicketPriceEALCheckInItemType), ErrorMessage = "Loại mốc không hợp lệ")]
    public ETicketPriceEALCheckInItemType? Type { get; set; }

    /// <summary>Số giờ lệch 0..24.</summary>
    [Required(ErrorMessage = "Số giờ không được để trống")]
    [Range(0, 24, ErrorMessage = "Số giờ phải là số nguyên từ 0 đến 24")]
    public int? Hour { get; set; }

    /// <summary>Giá Thứ hai.</summary>
    [Required(ErrorMessage = "Giá Thứ hai không được để trống")]
    public decimal? PriceMonday { get; set; }

    /// <summary>Giá Thứ ba.</summary>
    [Required(ErrorMessage = "Giá Thứ ba không được để trống")]
    public decimal? PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư.</summary>
    [Required(ErrorMessage = "Giá Thứ tư không được để trống")]
    public decimal? PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm.</summary>
    [Required(ErrorMessage = "Giá Thứ năm không được để trống")]
    public decimal? PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu.</summary>
    [Required(ErrorMessage = "Giá Thứ sáu không được để trống")]
    public decimal? PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy.</summary>
    [Required(ErrorMessage = "Giá Thứ bảy không được để trống")]
    public decimal? PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật.</summary>
    [Required(ErrorMessage = "Giá Chủ nhật không được để trống")]
    public decimal? PriceSunday { get; set; }
}
