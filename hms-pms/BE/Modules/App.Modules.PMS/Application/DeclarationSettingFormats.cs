using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Danh sách bộ chuyển đổi định dạng file xuất ĐÃ CÀI (R-07-05-10). Giai đoạn 1 chỉ có bộ mặc định chạy thử, lưu là <c>null</c>; khi cổng có mẫu thì THÊM một mục ở đây cùng bộ chuyển đổi mới (OQ-M07-001).
/// </summary>
public static class DeclarationSettingFormats
{
    /// <summary>Tên hiển thị của bộ mặc định (mã trống).</summary>
    public const string DefaultName = "Mặc định (chạy thử)";

    private static readonly (string? Code, string Name)[] _installed = [(null, DefaultName)];

    /// <summary>Hàm làm gì: danh sách cho ô chọn (bản mới mỗi lần). Trả về: các bộ đã cài. Tác dụng phụ: không.</summary>
    /// <returns>Các bộ chuyển đổi đã cài.</returns>
    public static List<DeclarationSettingFormatOptionDTO> Options()
        => _installed.Select(x => new DeclarationSettingFormatOptionDTO { Code = x.Code, Name = x.Name }).ToList();

    /// <summary>Hàm làm gì: chuẩn hoá mã client gửi — cắt khoảng trắng đầu cuối, rỗng ⇒ <c>null</c> (bộ mặc định). Tham số: <paramref name="code"/> — mã thô. Trả về: mã chuẩn. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã thô.</param>
    /// <returns>Mã đã chuẩn hoá hoặc null.</returns>
    public static string? Normalize(string? code)
    {
        var trimmed = code?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Hàm làm gì: mã (đã chuẩn hoá) có thuộc danh sách đã cài không (so từng ký tự). Tham số: <paramref name="code"/> — mã. Trả về: <c>true</c> khi đã cài. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã đã chuẩn hoá.</param>
    /// <returns>Đã cài hay chưa.</returns>
    public static bool IsInstalled(string? code) => _installed.Any(x => string.Equals(x.Code, code, StringComparison.Ordinal));

    /// <summary>Hàm làm gì: tên hiển thị của một mã (dùng cho nhật ký); mã không còn trong danh sách ⇒ chính mã đó. Tham số: <paramref name="code"/> — mã. Trả về: tên. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã đã lưu.</param>
    /// <returns>Tên hiển thị.</returns>
    public static string DisplayName(string? code)
    {
        var found = _installed.FirstOrDefault(x => string.Equals(x.Code, code, StringComparison.Ordinal));
        return found.Name ?? code ?? DefaultName;
    }
}
