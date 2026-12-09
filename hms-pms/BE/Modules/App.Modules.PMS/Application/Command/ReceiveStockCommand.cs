using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh K57 <c>ReceiveStock</c> (F-12-03). Hai Id và <c>Quantity</c> là kiểu <c>?</c> KHÔNG <c>[Required]</c> để dịch vụ kiểm ĐÚNG thứ tự và câu của R-12-03-3…5; <c>Date</c> (tuỳ chọn) chỉ để từ chối ghi lùi / tương lai khi gọi thẳng (R-12-03-7);
/// <c>ExpectedDate</c> là ngày hệ thống hộp đã đọc (thiếu / sai ⇒ ERR-INPUT — R-12-03-12); <c>RequestId</c> chống gửi trùng (R-12-03-15). KHÔNG <c>HotelId</c>, KHÔNG <c>Type</c> (luôn Import — R-12-05-20).
/// </summary>
public class ReceiveStockCommand
{
    private string? _note;

    /// <summary>Sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Kho nhập.</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Số lượng nhập.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Ngày ghi (yyyy-MM-dd, tuỳ chọn) — nếu gửi phải bằng ngày hệ thống.</summary>
    public string? Date { get; set; }

    /// <summary>Ghi chú (cắt khoảng trắng hai đầu khi gán).</summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note
    {
        get => _note;
        set => _note = value?.Trim();
    }

    /// <summary>Ngày hệ thống hộp đã đọc lúc mở (yyyy-MM-dd).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Mã yêu cầu (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
