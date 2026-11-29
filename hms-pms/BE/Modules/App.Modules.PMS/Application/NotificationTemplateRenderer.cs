using System.Text;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// BỘ DỰNG THUẦN chữ mẫu thông báo: thay từng biến <c>{{Tên}}</c> bằng giá trị cấp vào. Xem trước dùng giá trị CỐ ĐỊNH (R-14-01-18); việc gửi (#45) gọi cùng hàm với giá trị thật. Không đọc CSDL, không trạng thái.
/// </summary>
public static class NotificationTemplateRenderer
{
    /// <summary>Giá trị xem trước cố định theo tên biến (<see cref="NotificationVariables"/>).</summary>
    public static IReadOnlyDictionary<string, string> PreviewValues { get; } =
        NotificationVariables.All.ToDictionary(pair => pair.Key, pair => pair.Value.PreviewValue, StringComparer.Ordinal);

    /// <summary>
    /// Hàm làm gì: thay mọi biến có trong <paramref name="values"/>; đoạn không có giá trị giữ nguyên chữ (bộ kiểm đã chặn trước đó). Giá trị được chèn nguyên văn, KHÔNG quét lại (giá trị chứa <c>{{…}}</c> không bị thay tiếp).
    /// Tham số: <paramref name="template"/> — chữ mẫu, <paramref name="values"/> — tên biến → giá trị. Trả về: chữ đã dựng (null → null). Tác dụng phụ: không.
    /// </summary>
    /// <param name="template">Chữ mẫu.</param>
    /// <param name="values">Giá trị.</param>
    /// <returns>Chữ đã dựng.</returns>
    public static string? Render(string? template, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (template is null)
            return null;

        var result = new StringBuilder(template.Length);
        var copied = 0;
        foreach (var token in NotificationTemplateTokenizer.Scan(template))
        {
            if (token.Kind != ENotificationTemplateTokenKind.Variable || !values.TryGetValue(token.Name, out var value))
                continue;

            result.Append(template, copied, token.Start - copied).Append(value);
            copied = token.Start + token.Length;
        }

        return result.Append(template, copied, template.Length - copied).ToString();
    }
}
