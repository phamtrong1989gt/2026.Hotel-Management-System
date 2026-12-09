using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// K60 Lập phiếu kiểm kê (R-12-04-3, 5, 7, 8, 9, 37, 38). Hai Id kiểu ? KHÔNG [Required] để dịch vụ kiểm ĐÚNG thứ tự và câu; KHÔNG HotelId / Status / CountDate (máy chủ gán).
/// </summary>
public class CreateStockCountCommand
{
    /// <summary>Kho của phiếu (bắt buộc ở dịch vụ — «Vui lòng chọn kho.»).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Lý do kiểm kê 1…400 ký tự sau khi cắt (dịch vụ kiểm).</summary>
    public string? Reason { get; set; }

    /// <summary>Sản phẩm điền sẵn khi lập từ màn tồn kho #38 (R-12-04-8) — tuỳ chọn.</summary>
    public int? ProductId { get; set; }

    /// <summary>Ngày hệ thống hộp đã đọc (yyyy-MM-dd) — thiếu / sai ⇒ ERR-INPUT (R-12-04-37).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Mã ý định thao tác (DC-08), bắt buộc, ≤ 64.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
