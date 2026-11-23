using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// MỘT dòng của tệp Nhập Excel ca (bốn cột Tên · Giờ bắt đầu · Giờ kết thúc · Thứ tự). Lõi nhập kiểm DataAnnotations của kiểu này TRƯỚC khi ghi; <c>RequestId</c> KHÔNG có ở đây (tệp không mang) — <see cref="ShiftDefinitionImportService"/> sinh mã MỚI mỗi dòng khi gọi <c>CreateShiftDefinition</c>
/// nên MỌI luật của lệnh Thêm (R-10-09-4…9) đi qua đúng một đường. Câu báo lỗi giống lệnh Thêm.
/// </summary>
public class ShiftDefinitionImportRow
{
    private string _name = string.Empty;

    /// <summary>Tên ca (bỏ khoảng trắng đầu / cuối ngay khi gán) — R-10-09-4.</summary>
    [Required(ErrorMessage = "Tên ca từ 1 đến 100 ký tự.")]
    [MaxLength(100, ErrorMessage = "Tên ca từ 1 đến 100 ký tự.")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Giờ bắt đầu «HH:mm» (đã chuẩn hoá bởi bộ quy đổi giờ của cột).</summary>
    [Required(ErrorMessage = "Giờ phải từ 00:00 đến 23:59.")]
    public string StartTime { get; set; } = string.Empty;

    /// <summary>Giờ kết thúc «HH:mm».</summary>
    [Required(ErrorMessage = "Giờ phải từ 00:00 đến 23:59.")]
    public string EndTime { get; set; } = string.Empty;

    /// <summary>Thứ tự 0..9999; bỏ trống ⇒ lớn nhất hiện có + 1 (R-10-09-9).</summary>
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999.")]
    public int? Order { get; set; }
}
