using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm ghi chú nâng cao (POST Create). Tập trường = cột nghiệp vụ của <c>AdvancedNote</c>, bỏ khoá chính + 4 cột kiểm toán (máy chủ điền — R-01-05-15). KHÔNG Nhập Excel nên không còn đường ghi từng dòng nào khác.
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) nên mọi kiểm tra sau đó (bắt buộc, độ dài, tập ký tự, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API.
/// Miền của <see cref="Type"/> (trống / 0 / 1) do dịch vụ kiểm bằng <c>Enum.IsDefined</c> (giá trị số ngoài miền vẫn giải mã được từ JSON — R-01-05-10).</para>
/// </summary>
public class CreateAdvancedNoteCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã ghi chú nâng cao — bắt buộc, ≤ 50, chỉ chữ không dấu / chữ số / <c>_</c> / <c>-</c> (R-01-05-1, BR-M01-001/047/048); cắt khoảng trắng đầu / cuối khi gán.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên ghi chú nâng cao — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng (R-01-05-2, BR-M01-003/047).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Loại — KHÔNG bắt buộc, KHÔNG mặc định: trống = «Chưa phân loại»; chỉ nhận trống / 0 / 1, ngoài miền ⇒ "Loại không hợp lệ" (dịch vụ kiểm — R-01-05-10, BR-M01-026).</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật (R-01-05-7).</summary>
    public bool Status { get; set; } = true;
}
