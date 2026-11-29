using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Một ô được đánh dấu đổi của lệnh Áp dụng (R-04-01-24/25): ô (loại phòng, ngày), giá LÚC TÌM KIẾM và giá mới. Miền giá (nguyên đồng 0..9999999999999 — R-04-01-8) kiểm ở dịch vụ.
/// </summary>
public class DayPriceCellCommand
{
    /// <summary>Loại phòng của ô (phải thuộc ngữ cảnh — R-04-01-19).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Ngày của ô (phải thuộc khoảng ngày của ngữ cảnh).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn khoảng ngày")]
    public DateTime? Date { get; set; }

    /// <summary>Giá lúc Tìm kiếm; trống = lúc đó ô CHƯA có bản ghi.</summary>
    public decimal? OldPrice { get; set; }

    /// <summary>Giá mới.</summary>
    [Required(ErrorMessage = "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999")]
    public decimal? NewPrice { get; set; }
}
