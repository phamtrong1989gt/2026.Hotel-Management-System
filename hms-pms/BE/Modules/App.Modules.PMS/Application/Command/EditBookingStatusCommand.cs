using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa nguồn đặt phòng (PUT Edit). Tập trường như <see cref="CreateBookingStatusCommand"/> + <see cref="Id"/>; KHÔNG trường nào bị khoá sau khi tạo, kể cả Mã (R-01-04-6, BR-M01-008). KHÔNG có cờ xác nhận đổi tên (khác MeasureUnit).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) — như lệnh thêm.</para>
/// </summary>
public class EditBookingStatusCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id nguồn đặt phòng cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id nguồn đặt phòng không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã nguồn đặt phòng — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-01-04-6); kiểm trùng loại trừ chính bản ghi (R-01-04-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên nguồn đặt phòng — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-01-04-5).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sử dụng / Ngừng sử dụng. Bước cảnh báo khi đổi true → false là của giao diện (M4); máy chủ KHÔNG đòi cờ xác nhận (decisions #7).</summary>
    public bool Status { get; set; } = true;
}
