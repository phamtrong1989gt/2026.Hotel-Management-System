using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm hạng khách (POST Create). Tập trường = cột nghiệp vụ của <c>GuestClass</c>, bỏ khoá chính + 4 cột kiểm toán (máy chủ điền — R-01-02-15).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) nên mọi kiểm tra sau đó (bắt buộc, độ dài, tập ký tự, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API.</para>
/// </summary>
public class CreateGuestClassCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã hạng — bắt buộc, ≤ 50, chỉ chữ không dấu / chữ số / <c>_</c> / <c>-</c> (R-01-02-1, BR-M01-001/047/048); cắt khoảng trắng đầu / cuối khi gán.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên hạng — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng (R-01-02-2, BR-M01-003/047).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Ghi chú — tuỳ chọn, ≤ 2000 (R-01-02-10, BR-M01-019).</summary>
    [MaxLength(2000, ErrorMessage = "Ghi chú tối đa 2000 ký tự")]
    public string? Note { get; set; }

    /// <summary>Cờ nổi bật — mặc định tắt (R-01-02-12).</summary>
    public bool IsHighlighted { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật (R-01-02-7).</summary>
    public bool Status { get; set; } = true;
}
