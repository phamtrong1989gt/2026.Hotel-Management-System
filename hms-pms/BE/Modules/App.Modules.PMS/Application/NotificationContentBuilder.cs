using System.Net;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// HÀM THUẦN dựng tiêu đề + nội dung từ mẫu PMS (R-14-04-14, R-14-04-15, R-14-06-17; DEV CHỐT 2 — HtmlBody của Email HTML-encode). Dùng lại <see cref="NotificationTemplateRenderer"/> và
/// <see cref="NotificationTemplateTokenizer"/> của #42 nên bộ kiểm mẫu và bộ dựng không hiểu biến khác nhau.
/// </summary>
public static class NotificationContentBuilder
{
    /// <summary>
    /// Hàm làm gì: dựng nội dung. (a) giá trị biến bỏ ký tự điều khiển / xuống dòng; (b) biến thiếu = chuỗi rỗng, GuestName / BuyerName thiếu = «Quý khách»; (c) mẫu dùng biến bắt buộc mà giá trị trống ⇒ <c>null</c> (Failed KHONG_DOC_DUOC_DU_LIEU);
    /// (d) Subject một dòng, ≤ 200; nội dung cắt theo kênh (Email 20000, SMS 500, Internal 2000), giữ phần <c>{{OptOutText}}</c> khi mẫu đặt biến này ở cuối.
    /// Tham số: mẫu tiêu đề, mẫu nội dung, giá trị, kênh. Trả về: (tiêu đề, nội dung) hoặc <c>null</c> khi thiếu biến bắt buộc. Tác dụng phụ: không.
    /// </summary>
    /// <param name="subjectTemplate">Mẫu tiêu đề.</param>
    /// <param name="bodyTemplate">Mẫu nội dung.</param>
    /// <param name="values">Giá trị biến (chưa làm sạch).</param>
    /// <param name="channel">Kênh.</param>
    /// <returns>Nội dung đã dựng hoặc null.</returns>
    public static (string Subject, string Body)? Build(string? subjectTemplate, string bodyTemplate, IReadOnlyDictionary<string, string?> values, ENotificationChannel channel)
    {
        ArgumentNullException.ThrowIfNull(values);
        var clean = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in NotificationVariables.All.Keys)
            clean[name] = string.Empty;
        foreach (var (key, value) in values)
            clean[key] = Sanitize(value);
        if (clean[NotificationVariables.GuestName].Length == 0)
            clean[NotificationVariables.GuestName] = NotificationLogRules.DefaultGuestName;
        if (clean[NotificationVariables.BuyerName].Length == 0)
            clean[NotificationVariables.BuyerName] = NotificationLogRules.DefaultGuestName;

        var used = NotificationTemplateTokenizer.Scan(subjectTemplate).Concat(NotificationTemplateTokenizer.Scan(bodyTemplate))
            .Where(t => t.Kind == ENotificationTemplateTokenKind.Variable).Select(t => t.Name.Trim()).ToHashSet(StringComparer.Ordinal);
        if (used.Any(v => NotificationLogRules.RequiredVariables.Contains(v) && clean.GetValueOrDefault(v, string.Empty).Length == 0))
            return null;

        var subject = Sanitize(NotificationTemplateRenderer.Render(subjectTemplate, clean));
        var body = NotificationTemplateRenderer.Render(bodyTemplate, clean) ?? string.Empty;
        var limit = channel switch { ENotificationChannel.Email => 20000, ENotificationChannel.Sms => 500, _ => NotificationLogRules.InternalBodyMax };
        if (body.Length > limit)
        {
            var optOut = clean[NotificationVariables.OptOutText];
            body = optOut.Length > 0 && optOut.Length < limit && bodyTemplate.TrimEnd().EndsWith("{{" + NotificationVariables.OptOutText + "}}", StringComparison.Ordinal)
                ? body[..(limit - optOut.Length)] + optOut
                : body[..limit];
        }

        return (NotificationLogRules.Cut(subject, NotificationLogRules.SubjectMax) ?? string.Empty, body);
    }

    /// <summary>Hàm làm gì: thân HTML của Email — nội dung văn bản thuần đã mã hoá HTML, xuống dòng thành <c>&lt;br&gt;</c> (R-14-04-57). Tham số: nội dung. Trả về: HTML. Tác dụng phụ: không.</summary>
    /// <param name="text">Nội dung văn bản.</param>
    /// <returns>HTML.</returns>
    public static string Html(string text) => WebUtility.HtmlEncode(text).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br>", StringComparison.Ordinal);

    /// <summary>Hàm làm gì: bỏ ký tự điều khiển / xuống dòng (thay khoảng trắng) rồi cắt hai đầu — R-14-04-15 (a). Trả về: chuỗi sạch (null ⇒ rỗng).</summary>
    private static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        var chars = value.Select(c => char.IsControl(c) ? ' ' : c).ToArray();
        return new string(chars).Trim();
    }
}
