using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm nguồn đặt phòng (POST Create) — cũng là lệnh ghi MỖI DÒNG của Nhập Excel (<c>BookingStatusImportService</c>, R-01-04-19). Tập trường = cột nghiệp vụ của <c>BookingStatus</c>, bỏ khoá chính + 4 cột kiểm toán (máy chủ điền — R-01-04-13).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) nên mọi kiểm tra sau đó (bắt buộc, độ dài, tập ký tự, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API.</para>
/// </summary>
public class CreateBookingStatusCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã nguồn đặt phòng — bắt buộc, ≤ 50, chỉ chữ không dấu / chữ số / <c>_</c> / <c>-</c> (R-01-04-1, BR-M01-001/047/048); cắt khoảng trắng đầu / cuối khi gán.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên nguồn đặt phòng — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng (R-01-04-2, BR-M01-003/047).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật (R-01-04-7).</summary>
    public bool Status { get; set; } = true;
}
