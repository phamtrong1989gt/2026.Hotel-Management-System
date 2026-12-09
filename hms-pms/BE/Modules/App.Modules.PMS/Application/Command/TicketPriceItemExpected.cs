using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Bản chụp giờ + bảy giá của MỘT mốc LÚC MỞ hộp Sửa mốc — khoá lạc quan của bảng mốc (không có cột <c>UpdatedDate</c>) cho giá theo giờ (F-04-02) và phụ phí đến sớm / về muộn (F-04-03).
/// Máy chủ so với giá trị đang lưu (<c>RatePriceRules.SameTier</c>); lệch ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03). Tám cột này cũng là concurrency token ở cấu hình EF của bảng mốc.
/// </summary>
public class TicketPriceItemExpected
{
    /// <summary>Giờ lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public int? Hour { get; set; }

    /// <summary>Giá Thứ hai lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceMonday { get; set; }

    /// <summary>Giá Thứ ba lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật lúc mở hộp.</summary>
    [Required(ErrorMessage = "Thiếu giá trị lúc mở của mốc — hãy tải lại rồi làm lại")]
    public decimal? PriceSunday { get; set; }
}
