namespace App.Modules.PMS.Application;

/// <summary>
/// HÀM THUẦN tách biến <c>{{Tên}}</c> của chữ mẫu thông báo — dùng chung cho bộ kiểm (<see cref="NotificationTemplateRules"/>) và bộ dựng (<see cref="NotificationTemplateRenderer"/>) nên hai bên không bao giờ hiểu khác nhau; #45 dùng lại.
/// Quét MỘT lượt (tuyến tính theo độ dài chữ).
/// </summary>
public static class NotificationTemplateTokenizer
{
    /// <summary>
    /// Hàm làm gì: liệt kê theo thứ tự các đoạn <c>{{…}}</c>, <c>{{</c> không đóng và <c>}}</c> đứng riêng. Ngoặc đơn là chữ thường. Tham số: <paramref name="text"/> — chữ (null = rỗng). Trả về: các đoạn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Tiêu đề hoặc nội dung.</param>
    /// <returns>Các đoạn theo vị trí tăng dần.</returns>
    public static IEnumerable<NotificationTemplateToken> Scan(string? text)
    {
        if (string.IsNullOrEmpty(text))
            yield break;

        var open = -1;
        var index = 0;
        while (index < text.Length - 1)
        {
            if (text[index] == '{' && text[index + 1] == '{')
            {
                if (open >= 0)
                    yield return new NotificationTemplateToken(ENotificationTemplateTokenKind.Unclosed, open, index - open, string.Empty);
                open = index;
                index += 2;
                continue;
            }

            if (text[index] == '}' && text[index + 1] == '}')
            {
                yield return open < 0
                    ? new NotificationTemplateToken(ENotificationTemplateTokenKind.Stray, index, 2, string.Empty)
                    : new NotificationTemplateToken(ENotificationTemplateTokenKind.Variable, open, index + 2 - open, text.Substring(open + 2, index - open - 2));
                open = -1;
                index += 2;
                continue;
            }

            index++;
        }

        if (open >= 0)
            yield return new NotificationTemplateToken(ENotificationTemplateTokenKind.Unclosed, open, text.Length - open, string.Empty);
    }
}
