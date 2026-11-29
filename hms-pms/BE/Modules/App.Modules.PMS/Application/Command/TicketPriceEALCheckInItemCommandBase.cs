using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Phần chung của lệnh thêm / sửa MỐC giờ lệch (F-04-03): tiêu đề cha, loại mốc, giờ lệch và đủ bảy giá theo thứ (R-04-03-14/15/17/18). Mọi trường là kiểu «chưa chọn» + <c>[Required]</c> — thiếu thì báo thiếu dưới đúng ô, KHÔNG ghi 0 lặng lẽ.
/// Miền giá (nguyên đồng 0…9,999,999,999,999) kiểm ở dịch vụ để báo đúng câu dưới đúng ô. <c>IsNET</c> KHÔNG có ở lệnh: máy chủ đặt (R-04-03-20).
/// </summary>
public abstract class TicketPriceEALCheckInItemCommandBase
{
    /// <summary>Tiêu đề cha — phải thuộc khách sạn đang mở (R-04-03-21).</summary>
    [Required(ErrorMessage = "Tiêu đề phụ phí không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tiêu đề phụ phí không hợp lệ")]
    public int? TicketPriceEALCheckInId { get; set; }

    /// <summary>Loại mốc do màn gán theo bảng đang thao tác; chỉ 0 hoặc 1 (R-04-03-14).</summary>
    [Required(ErrorMessage = "Loại mốc không được để trống")]
    [EnumDataType(typeof(ETicketPriceEALCheckInItemType), ErrorMessage = "Loại mốc không hợp lệ")]
    public ETicketPriceEALCheckInItemType? Type { get; set; }

    /// <summary>Số giờ lệch so với giờ chuẩn, số nguyên 0..24 (R-04-03-15).</summary>
    [Required(ErrorMessage = "Số giờ không được để trống")]
    [Range(0, 24, ErrorMessage = "Số giờ phải là số nguyên từ 0 đến 24")]
    public int? Hour { get; set; }

    /// <summary>Giá Thứ hai (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Thứ hai không được để trống")]
    public decimal? PriceMonday { get; set; }

    /// <summary>Giá Thứ ba (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Thứ ba không được để trống")]
    public decimal? PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Thứ tư không được để trống")]
    public decimal? PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Thứ năm không được để trống")]
    public decimal? PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Thứ sáu không được để trống")]
    public decimal? PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Thứ bảy không được để trống")]
    public decimal? PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật (R-04-03-17/18).</summary>
    [Required(ErrorMessage = "Giá Chủ nhật không được để trống")]
    public decimal? PriceSunday { get; set; }
}
