using System.Text.RegularExpressions;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// BỘ KIỂM THUẦN của mẫu thông báo (F-14-01 R-14-01-2 … R-14-01-12): chuẩn hoá và kiểm Mã, Tên, kênh theo loại, Tiêu đề, Nội dung theo kênh, biến <c>{{Tên}}</c>, cảnh báo thiếu <c>{{OptOutText}}</c>.
/// Không đọc CSDL, không trạng thái — máy chủ dùng khi lưu và xem trước; #43 / #45 và test của script nạp dùng lại.
/// </summary>
public static partial class NotificationTemplateRules
{
    /// <summary>Độ dài tối đa của Mã (cột <c>nvarchar(50)</c>).</summary>
    public const int CodeMaxLength = 50;

    /// <summary>Độ dài tối đa của Tên (cột <c>nvarchar(200)</c>).</summary>
    public const int NameMaxLength = 200;

    /// <summary>Độ dài tối đa của Tiêu đề (cột <c>nvarchar(200)</c>).</summary>
    public const int SubjectMaxLength = 200;

    /// <summary>Giới hạn Nội dung kênh Email (ký tự Unicode, R-14-01-8).</summary>
    public const int EmailBodyMaxLength = 20000;

    /// <summary>Giới hạn Nội dung kênh SMS.</summary>
    public const int SmsBodyMaxLength = 500;

    /// <summary>Giới hạn Nội dung kênh nội bộ.</summary>
    public const int InternalBodyMaxLength = 2000;

    /// <summary>Số đoạn biến sai tối đa nêu trong một câu lỗi.</summary>
    public const int MaxInvalidShown = 20;

    /// <summary>Độ dài tối đa của một đoạn biến sai nêu trong câu lỗi.</summary>
    public const int MaxInvalidLength = 40;

    /// <summary>Câu lỗi Mã (R-14-01-2).</summary>
    public const string CodeMessage = "Mã không được trống, tối đa 50 ký tự, chỉ gồm chữ hoa, số, gạch dưới";

    /// <summary>Câu lỗi Tên trống (R-14-01-4).</summary>
    public const string NameRequiredMessage = "Tên không được để trống";

    /// <summary>Câu lỗi Tên quá dài [AI đề xuất câu chữ].</summary>
    public const string NameLengthMessage = "Tên tối đa 200 ký tự";

    /// <summary>Câu lỗi loại thông báo ngoài danh mục [AI đề xuất câu chữ].</summary>
    public const string TriggerMessage = "Loại thông báo không hợp lệ";

    /// <summary>Câu lỗi kênh không thuộc loại (R-14-01-6).</summary>
    public const string ChannelMessage = "Loại thông báo này không dùng kênh đã chọn";

    /// <summary>Câu lỗi Tiêu đề của kênh Email / nội bộ (R-14-01-7).</summary>
    public const string SubjectMessage = "Tiêu đề không được trống, không xuống dòng, tối đa 200 ký tự";

    /// <summary>Câu lỗi SMS có Tiêu đề [AI đề xuất câu chữ].</summary>
    public const string SmsSubjectMessage = "SMS không có tiêu đề, hãy để trống";

    /// <summary>Đầu câu lỗi biến (R-14-01-9).</summary>
    public const string VariableMessagePrefix = "Mẫu có biến không hợp lệ: ";

    /// <summary>Câu cảnh báo thiếu <c>{{OptOutText}}</c> (R-14-01-12).</summary>
    public const string MissingOptOutMessage = "Mẫu nhắc và tiếp thị nên có {{OptOutText}} (hướng dẫn từ chối nhận thông báo)";

    /// <summary>Hai lượt ghi chạm nhau (deadlock) — cùng câu «tải lại» của quy tắc thông báo (<see cref="NotificationRuleRules.ConcurrentWriteMessage"/>; A-140) [AI đề xuất].</summary>
    public const string ConcurrentWriteMessage = NotificationRuleRules.ConcurrentWriteMessage;

    /// <summary>Mã dòng lỗi deadlock ở thao tác hàng loạt (cùng mã phía quy tắc).</summary>
    public const string CodeConcurrentWrite = NotificationRuleRules.CodeConcurrentWrite;

    /// <summary>Hàm làm gì: chuẩn hoá Mã — bỏ khoảng trắng hai đầu và đổi sang chữ hoa (R-14-01-2). Tham số: <paramref name="code"/> — chuỗi nhập. Trả về: Mã đã chuẩn hoá (null → rỗng). Tác dụng phụ: không.</summary>
    /// <param name="code">Mã nhập.</param>
    /// <returns>Mã chuẩn hoá.</returns>
    public static string NormalizeCode(string? code) => code?.Trim().ToUpperInvariant() ?? string.Empty;

    /// <summary>Hàm làm gì: giới hạn độ dài Nội dung của một kênh. Tham số: <paramref name="channel"/>. Trả về: số ký tự Unicode tối đa. Tác dụng phụ: không.</summary>
    /// <param name="channel">Kênh.</param>
    /// <returns>Giới hạn.</returns>
    public static int MaxBodyLength(ENotificationChannel channel) => channel switch
    {
        ENotificationChannel.Sms => SmsBodyMaxLength,
        ENotificationChannel.Internal => InternalBodyMaxLength,
        _ => EmailBodyMaxLength,
    };

    /// <summary>Hàm làm gì: kênh có Tiêu đề hay không (SMS không có — R-14-01-7). Tham số: <paramref name="channel"/>. Trả về: true khi cần Tiêu đề. Tác dụng phụ: không.</summary>
    /// <param name="channel">Kênh.</param>
    /// <returns>Có tiêu đề.</returns>
    public static bool HasSubject(ENotificationChannel channel) => channel != ENotificationChannel.Sms;

    /// <summary>Hàm làm gì: kiểm Mã đã chuẩn hoá (A-Z, 0-9, gạch dưới, 1..50). Tham số: <paramref name="code"/>. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationTemplateError? CheckCode(string? code)
        => code is null || code.Length > CodeMaxLength || !CodePattern().IsMatch(code) ? new NotificationTemplateError("Code", "CODE_INVALID", CodeMessage) : null;

    /// <summary>Hàm làm gì: kiểm Tên (bắt buộc sau khi bỏ khoảng trắng, ≤ 200 — R-14-01-4). Tham số: <paramref name="name"/>. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="name">Tên.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationTemplateError? CheckName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new NotificationTemplateError("Name", "REQUIRED", NameRequiredMessage);
        return name.Trim().Length > NameMaxLength ? new NotificationTemplateError("Name", "LENGTH", NameLengthMessage) : null;
    }

    /// <summary>Hàm làm gì: kiểm loại thuộc danh mục và kênh thuộc kênh cho phép của loại (R-14-01-5, R-14-01-6). Tham số: <paramref name="trigger"/>, <paramref name="channel"/>. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <param name="channel">Kênh.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationTemplateError? CheckChannel(ENotificationTriggerCode trigger, ENotificationChannel channel)
    {
        var definition = NotificationTriggerCatalog.Find(trigger);
        if (definition is null)
            return new NotificationTemplateError("TriggerCode", "TRIGGER_INVALID", TriggerMessage);
        return definition.Channels.Contains(channel) ? null : new NotificationTemplateError("Channel", "CHANNEL_NOT_ALLOWED", ChannelMessage);
    }

    /// <summary>
    /// Hàm làm gì: kiểm Tiêu đề theo kênh (R-14-01-7): Email / nội bộ bắt buộc, ≤ 200, một dòng, không ký tự điều khiển; SMS phải trống (chỉ khoảng trắng coi là trống). Tham số: <paramref name="channel"/>, <paramref name="subject"/>. Trả về: lỗi hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="channel">Kênh.</param>
    /// <param name="subject">Tiêu đề.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationTemplateError? CheckSubject(ENotificationChannel channel, string? subject)
    {
        if (!HasSubject(channel))
            return string.IsNullOrWhiteSpace(subject) ? null : new NotificationTemplateError("Subject", "SUBJECT_INVALID", SmsSubjectMessage);

        // Ký tự ngắt dòng Unicode U+2028 / U+2029 không thuộc nhóm "control" nên kiểm riêng.
        var invalid = string.IsNullOrWhiteSpace(subject) || subject.Length > SubjectMaxLength || subject.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029');
        return invalid ? new NotificationTemplateError("Subject", "SUBJECT_INVALID", SubjectMessage) : null;
    }

    /// <summary>Hàm làm gì: kiểm Nội dung: bắt buộc (chỉ khoảng trắng coi là trống) và không vượt giới hạn của kênh tính theo ký tự Unicode (R-14-01-8). Tham số: <paramref name="channel"/>, <paramref name="body"/>. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="channel">Kênh.</param>
    /// <param name="body">Nội dung.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationTemplateError? CheckBody(ENotificationChannel channel, string? body)
    {
        var max = MaxBodyLength(channel);
        // Một ký tự Unicode tối đa 2 đơn vị UTF-16 ⇒ dài hơn 2 × giới hạn thì chắc chắn vượt, khỏi đếm.
        var invalid = string.IsNullOrWhiteSpace(body) || body.Length > max * 2 || body.EnumerateRunes().Count() > max;
        return invalid ? new NotificationTemplateError("BodyTemplate", "BODY_INVALID", $"Nội dung không được trống và tối đa {FolioRules.Num(max)} ký tự") : null;
    }

    /// <summary>
    /// Hàm làm gì: liệt kê các đoạn biến SAI trong một ô chữ: biến ngoài danh sách của loại (phân biệt hoa thường, không cho khoảng trắng trong ngoặc — R-14-01-9, -10), biến dùng sai kênh hoặc sai ô (<c>BookingTerms</c> chỉ ở nội dung Email — R-14-01-11), <c>{{</c> không đóng, <c>}}</c> đứng riêng.
    /// Tham số: <paramref name="trigger"/>, <paramref name="channel"/>, <paramref name="text"/> — chữ của ô, <paramref name="isBody"/> — ô Nội dung. Trả về: các đoạn sai (đã cắt ngắn, không trùng). Tác dụng phụ: không.
    /// </summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="text">Chữ.</param>
    /// <param name="isBody">Ô Nội dung.</param>
    /// <returns>Đoạn sai.</returns>
    public static IReadOnlyList<string> FindInvalidVariables(ENotificationTriggerCode trigger, ENotificationChannel channel, string? text, bool isBody)
    {
        var allowed = NotificationTriggerCatalog.Find(trigger)?.Variables ?? [];
        var invalid = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var token in NotificationTemplateTokenizer.Scan(text))
        {
            if (token.Kind == ENotificationTemplateTokenKind.Variable && IsAllowed(allowed, token.Name, channel, isBody))
                continue;

            var shown = Shorten(text!, token);
            if (seen.Add(shown))
                invalid.Add(shown);
        }

        return invalid;
    }

    /// <summary>
    /// Hàm làm gì: kiểm biến của Tiêu đề rồi Nội dung và dựng MỘT lỗi nêu mọi đoạn sai (tối đa <see cref="MaxInvalidShown"/>) — ô lỗi là ô đầu tiên có đoạn sai. Tham số: loại, kênh, tiêu đề, nội dung. Trả về: lỗi hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="subject">Tiêu đề.</param>
    /// <param name="body">Nội dung.</param>
    /// <returns>Lỗi <c>VARIABLE_INVALID</c> hoặc null.</returns>
    public static NotificationTemplateError? CheckVariables(ENotificationTriggerCode trigger, ENotificationChannel channel, string? subject, string? body)
    {
        var inSubject = FindInvalidVariables(trigger, channel, subject, false);
        var inBody = FindInvalidVariables(trigger, channel, body, true);
        if (inSubject.Count == 0 && inBody.Count == 0)
            return null;

        var all = inSubject.Concat(inBody).Distinct(StringComparer.Ordinal).ToList();
        var list = string.Join(", ", all.Take(MaxInvalidShown));
        if (all.Count > MaxInvalidShown)
            list += $" và {all.Count - MaxInvalidShown} đoạn khác";
        return new NotificationTemplateError(inSubject.Count > 0 ? "Subject" : "BodyTemplate", "VARIABLE_INVALID", VariableMessagePrefix + list);
    }

    /// <summary>
    /// Hàm làm gì: kiểm trọn phần nội dung của mẫu theo thứ tự loại / kênh → Tiêu đề → Nội dung → biến (độ dài kiểm TRƯỚC khi quét biến). Tham số: loại, kênh, tiêu đề, nội dung. Trả về: lỗi ĐẦU TIÊN hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="subject">Tiêu đề.</param>
    /// <param name="body">Nội dung.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationTemplateError? CheckContent(ENotificationTriggerCode trigger, ENotificationChannel channel, string? subject, string? body)
        => CheckChannel(trigger, channel)
           ?? CheckSubject(channel, subject)
           ?? CheckBody(channel, body)
           ?? CheckVariables(trigger, channel, HasSubject(channel) ? subject : null, body);

    /// <summary>Hàm làm gì: mẫu thuộc loại được dùng <c>{{OptOutText}}</c> (nhóm nhắc và tiếp thị) mà Nội dung không có biến đó (R-14-01-12). Tham số: <paramref name="trigger"/>, <paramref name="body"/>. Trả về: true khi cần cảnh báo. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <param name="body">Nội dung.</param>
    /// <returns>Thiếu hướng dẫn từ chối.</returns>
    public static bool IsMissingOptOut(ENotificationTriggerCode trigger, string? body)
        => NotificationTriggerCatalog.Find(trigger)?.Variables.Contains(NotificationVariables.OptOutText) == true
           && !NotificationTemplateTokenizer.Scan(body).Any(t => t.Kind == ENotificationTemplateTokenKind.Variable && t.Name == NotificationVariables.OptOutText);

    private static bool IsAllowed(IReadOnlyList<string> allowed, string name, ENotificationChannel channel, bool isBody)
    {
        if (!allowed.Contains(name, StringComparer.Ordinal) || !NotificationVariables.All.TryGetValue(name, out var variable))
            return false;
        return (variable.OnlyChannel is null || variable.OnlyChannel == channel) && (!variable.BodyOnly || isBody);
    }

    private static string Shorten(string text, NotificationTemplateToken token)
    {
        int length;
        if (token.Kind == ENotificationTemplateTokenKind.Unclosed)
        {
            // Đoạn không đóng: nêu "{{" cùng chữ liền sau tới khoảng trắng đầu tiên, không nêu cả phần còn lại của ô.
            length = 2;
            while (length <= MaxInvalidLength && token.Start + length < text.Length && !char.IsWhiteSpace(text[token.Start + length]))
                length++;
        }
        else
        {
            length = Math.Min(token.Length, MaxInvalidLength + 1);
        }

        var oneLine = text.Substring(token.Start, length).Replace('\r', ' ').Replace('\n', ' ');
        return oneLine.Length > MaxInvalidLength ? oneLine[..MaxInvalidLength] + "…" : oneLine;
    }

    [GeneratedRegex(@"^[A-Z0-9_]+\z")]
    private static partial Regex CodePattern();
}
