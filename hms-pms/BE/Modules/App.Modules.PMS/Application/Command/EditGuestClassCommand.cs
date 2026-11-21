using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa hạng khách (PUT Edit). Tập trường như <see cref="CreateGuestClassCommand"/> + <see cref="Id"/>; KHÔNG trường nào bị khoá sau khi tạo, kể cả Mã (R-01-02-6, BR-M01-008).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) — như lệnh thêm.</para>
/// </summary>
public class EditGuestClassCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id hạng cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id hạng khách không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã hạng — như lệnh thêm; sửa được (R-01-02-6); kiểm trùng loại trừ chính bản ghi (R-01-02-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên hạng — như lệnh thêm.</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Ghi chú — tuỳ chọn, ≤ 2000.</summary>
    [MaxLength(2000, ErrorMessage = "Ghi chú tối đa 2000 ký tự")]
    public string? Note { get; set; }

    /// <summary>Cờ nổi bật.</summary>
    public bool IsHighlighted { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng. Bước cảnh báo khi đổi true → false là của giao diện (M4); máy chủ KHÔNG đòi cờ xác nhận (decisions #6, PRD 5.5).</summary>
    public bool Status { get; set; } = true;
}
