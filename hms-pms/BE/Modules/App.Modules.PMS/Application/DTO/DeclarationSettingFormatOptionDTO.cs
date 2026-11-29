namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bộ chuyển đổi định dạng file xuất đã cài (R-07-05-10): <see cref="Code"/> trống = bộ mặc định.</summary>
public class DeclarationSettingFormatOptionDTO
{
    /// <summary>Mã lưu ở <c>FormatCode</c>; trống = bộ mặc định.</summary>
    public string? Code { get; set; }

    /// <summary>Tên hiển thị.</summary>
    public string Name { get; set; } = string.Empty;
}
