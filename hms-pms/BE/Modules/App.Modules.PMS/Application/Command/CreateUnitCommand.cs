using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm đơn vị tính (POST Create). Tập trường = cột nghiệp vụ của <c>Unit</c>, bỏ khoá chính + 4 cột kiểm toán (máy chủ điền — R-01-03-15). KHÔNG có cờ xác nhận đổi tên (đã bỏ 2026-12-09; R-01-03-12) —
/// thêm mới chưa có bản ghi nào tham chiếu (api.yaml <c>commands.CreateUnitCommand</c>).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) nên mọi kiểm tra sau đó (bắt buộc, độ dài, tập ký tự, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API.</para>
/// </summary>
public class CreateUnitCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã đơn vị tính — bắt buộc, ≤ 50, chỉ chữ không dấu / chữ số / <c>_</c> / <c>-</c> (R-01-03-1, BR-M01-001/047/048); cắt khoảng trắng đầu / cuối khi gán.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên đơn vị tính — bắt buộc, ≤ 100 tính SAU khi cắt khoảng trắng (R-01-03-2, BR-M01-003/047).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(100, ErrorMessage = "Tên tối đa 100 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật (R-01-03-7).</summary>
    public bool Status { get; set; } = true;
}
