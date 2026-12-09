using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// LUẬT THUẦN của quy tắc thông báo (MOD-14 · F-14-02 đợt 1): kênh cho phép, số nhắc, giờ gửi, dòng đăng ký của module khác, kiểm mẫu, cảnh báo cần xác nhận và câu cho người dùng. Không đọc CSDL, không trạng thái.
/// Danh mục 14 loại + kênh cho phép lấy từ <see cref="NotificationTriggerCatalog"/> (#42) — không viết lại. Giờ gửi đọc / viết bằng <see cref="ShiftDefinitionRules"/> (HH:mm, không giây).
/// </summary>
public static class NotificationRuleRules
{
    /// <summary>Giờ gửi điền sẵn ở loại bắt buộc (R-14-02-8).</summary>
    public const string DefaultSendAt = "09:00";

    /// <summary>Câu thiếu / sai loại thông báo [AI đề xuất].</summary>
    public const string TriggerMessage = "Chọn loại thông báo";

    /// <summary>Câu thiếu kênh [AI đề xuất].</summary>
    public const string ChannelRequiredMessage = "Chọn kênh";

    /// <summary>Câu thiếu mẫu [AI đề xuất].</summary>
    public const string TemplateRequiredMessage = "Chọn mẫu";

    /// <summary>Kênh ngoài danh mục của loại (R-14-02-4).</summary>
    public const string ChannelNotAllowedMessage = "Loại thông báo này không dùng kênh đã chọn";

    /// <summary>Trùng bộ ba (R-14-02-2).</summary>
    public const string DuplicateMessage = "Đã có quy tắc cho loại thông báo và kênh này";

    /// <summary>Mẫu không khớp / không hoạt động khi chọn (R-14-02-5).</summary>
    public const string TemplateMismatchMessage = "Mẫu không khớp loại thông báo hoặc kênh của quy tắc";

    /// <summary>Lượt ghi để quy tắc hoạt động mà mẫu đã ngừng (R-14-02-72).</summary>
    public const string TemplateInactiveMessage = "Mẫu của quy tắc đã ngừng hoạt động";

    /// <summary>Số nhắc loại ngày ngoài khoảng (R-14-02-7).</summary>
    public const string ReminderDayRangeMessage = "Số ngày nhắc phải từ 0 đến 30";

    /// <summary>Số nhắc trả phòng ngoài khoảng (R-14-02-7).</summary>
    public const string CheckOutRangeMessage = "Số phút nhắc trả phòng phải từ 15 đến 720";

    /// <summary>Số nhắc hạn giữ phòng ngoài khoảng (R-14-02-7).</summary>
    public const string HoldRangeMessage = "Số phút nhắc hạn giữ phòng phải từ 15 đến 1440";

    /// <summary>Loại không dùng số nhắc (R-14-02-7).</summary>
    public const string LeadNotAllowedMessage = "Loại thông báo này không dùng số nhắc";

    /// <summary>Giờ gửi thiếu / sai dạng (R-14-02-8).</summary>
    public const string SendAtFormatMessage = "Giờ gửi phải có dạng HH:mm";

    /// <summary>Loại không dùng giờ gửi (R-14-02-8).</summary>
    public const string SendAtNotAllowedMessage = "Loại thông báo này không dùng giờ gửi";

    /// <summary>Chặn xoá quy tắc đang hoạt động (R-14-02-12).</summary>
    public const string RuleActiveMessage = "Quy tắc đang hoạt động. Ngừng hoạt động trước khi xoá.";

    /// <summary>Đổi trường bất biến [AI đề xuất].</summary>
    public const string ImmutableMessage = "Không đổi được Loại thông báo và Kênh của quy tắc đã tạo";

    /// <summary>Dòng đăng ký của module khác chỉ đọc (R-14-02-16) [AI đề xuất].</summary>
    public const string RegisteredMessage = "Dòng đăng ký của module khác chỉ xem, không sửa hoặc xoá được";

    /// <summary>Cảnh báo khách sạn không có điện thoại và email (R-14-02-18).</summary>
    public const string MissingContactWarning = "Khách sạn chưa có điện thoại và email: hướng dẫn từ chối nhận thông báo sẽ trống";

    /// <summary>Hai lượt ghi chạm nhau (deadlock) [AI đề xuất].</summary>
    public const string ConcurrentWriteMessage = "Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại";

    /// <summary>Mã lỗi trùng bộ ba.</summary>
    public const string CodeDuplicate = "DUPLICATE";

    /// <summary>Mã lỗi kênh không cho phép.</summary>
    public const string CodeChannelNotAllowed = "CHANNEL_NOT_ALLOWED";

    /// <summary>Mã lỗi mẫu không khớp.</summary>
    public const string CodeTemplateMismatch = "TEMPLATE_MISMATCH";

    /// <summary>Mã lỗi mẫu đã ngừng.</summary>
    public const string CodeTemplateInactive = "TEMPLATE_INACTIVE";

    /// <summary>Mã lỗi số nhắc thiếu / ngoài khoảng.</summary>
    public const string CodeLeadInvalid = "LEAD_OFFSET_INVALID";

    /// <summary>Mã lỗi số nhắc ở loại không dùng.</summary>
    public const string CodeLeadNotAllowed = "LEAD_OFFSET_NOT_ALLOWED";

    /// <summary>Mã lỗi giờ gửi sai dạng.</summary>
    public const string CodeSendAtInvalid = "SEND_AT_INVALID";

    /// <summary>Mã lỗi giờ gửi ở loại không dùng.</summary>
    public const string CodeSendAtNotAllowed = "SEND_AT_NOT_ALLOWED";

    /// <summary>Mã chặn xoá quy tắc đang hoạt động.</summary>
    public const string CodeRuleActive = "RULE_ACTIVE";

    /// <summary>Mã dòng đăng ký chỉ đọc.</summary>
    public const string CodeRegisteredReadOnly = "REGISTERED_READONLY";

    /// <summary>Mã cần xác nhận cảnh báo.</summary>
    public const string CodeConfirmRequired = "CONFIRM_REQUIRED";

    /// <summary>Mã xung đột ghi đồng thời.</summary>
    public const string CodeConcurrentWrite = "CONCURRENT_WRITE";

    private static readonly NotificationRuleLeadSpec NoLead = new(ENotificationLeadUnit.None, 0, 0, null, null);

    /// <summary>Hàm làm gì: luật số nhắc của một loại (khoảng, đơn vị, giá trị điền sẵn, câu lỗi — R-14-02-7). Tham số: <paramref name="trigger"/> — loại. Trả về: luật; loại không dùng ⇒ <see cref="ENotificationLeadUnit.None"/>. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <returns>Luật số nhắc.</returns>
    public static NotificationRuleLeadSpec LeadRule(ENotificationTriggerCode trigger) => trigger switch
    {
        ENotificationTriggerCode.CheckInReminder => new(ENotificationLeadUnit.Day, 0, 30, 1, ReminderDayRangeMessage),
        ENotificationTriggerCode.BirthdayGreeting => new(ENotificationLeadUnit.Day, 0, 30, 0, ReminderDayRangeMessage),
        ENotificationTriggerCode.CheckOutReminder => new(ENotificationLeadUnit.Minute, 15, 720, 60, CheckOutRangeMessage),
        ENotificationTriggerCode.HoldUntilAlert => new(ENotificationLeadUnit.Minute, 15, 1440, 60, HoldRangeMessage),
        _ => NoLead,
    };

    /// <summary>Hàm làm gì: loại này bắt buộc giờ gửi hay không (R-14-02-8). Tham số: <paramref name="trigger"/>. Trả về: true ở nhắc nhận phòng và chúc mừng sinh nhật. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại thông báo.</param>
    /// <returns>Bắt buộc.</returns>
    public static bool RequiresSendAt(ENotificationTriggerCode trigger)
        => trigger is ENotificationTriggerCode.CheckInReminder or ENotificationTriggerCode.BirthdayGreeting;

    /// <summary>Hàm làm gì: đổi chuỗi mã lưu ở cột <c>TriggerCode</c> sang loại của MOD-14. Tham số: <paramref name="code"/>. Trả về: loại; null khi là loại mốc của module khác (R-14-02-3, -16). Tác dụng phụ: không.</summary>
    /// <param name="code">Chuỗi mã.</param>
    /// <returns>Loại hoặc null.</returns>
    public static ENotificationTriggerCode? TriggerOf(string? code)
    {
        foreach (var definition in NotificationTriggerCatalog.All)
            if (string.Equals(NotificationTriggerCodes.ToCode(definition.Trigger), code, StringComparison.Ordinal))
                return definition.Trigger;
        return null;
    }

    /// <summary>Hàm làm gì: dòng ĐĂNG KÝ loại mốc của module khác — chỉ đọc (R-14-02-16). Tham số: chuỗi mã loại và kênh của dòng. Trả về: true khi loại ngoài 14 mã hoặc kênh trống. Tác dụng phụ: không.</summary>
    /// <param name="triggerCode">Chuỗi mã loại.</param>
    /// <param name="channel">Kênh.</param>
    /// <returns>Là dòng đăng ký.</returns>
    public static bool IsRegistered(string? triggerCode, ENotificationChannel? channel) => channel is null || TriggerOf(triggerCode) is null;

    /// <summary>Hàm làm gì: giờ gửi đã lưu thành chữ HH:mm. Tham số: <paramref name="value"/>. Trả về: chữ, hoặc null khi trống. Tác dụng phụ: không.</summary>
    /// <param name="value">Giờ.</param>
    /// <returns>Chữ.</returns>
    public static string? FormatSendAt(TimeOnly? value) => value is { } time ? ShiftDefinitionRules.FormatTime(time) : null;

    /// <summary>Hàm làm gì: kênh phải thuộc kênh cho phép của loại (R-14-02-4). Tham số: loại, kênh. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại.</param>
    /// <param name="channel">Kênh.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationRuleError? CheckChannel(ENotificationTriggerCode trigger, ENotificationChannel channel)
        => NotificationTriggerCatalog.Find(trigger) is { } definition && definition.Channels.Contains(channel)
            ? null
            : new NotificationRuleError("Channel", CodeChannelNotAllowed, ChannelNotAllowedMessage);

    /// <summary>Hàm làm gì: số nhắc bắt buộc và đúng khoảng ở bốn loại mốc, phải trống ở loại khác (R-14-02-7). Tham số: loại, số. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại.</param>
    /// <param name="leadOffset">Số nhắc.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationRuleError? CheckLeadOffset(ENotificationTriggerCode trigger, int? leadOffset)
    {
        var rule = LeadRule(trigger);
        if (rule.Unit == ENotificationLeadUnit.None)
            return leadOffset is null ? null : new NotificationRuleError("LeadOffset", CodeLeadNotAllowed, LeadNotAllowedMessage);
        return leadOffset is { } value && value >= rule.Min && value <= rule.Max
            ? null
            : new NotificationRuleError("LeadOffset", CodeLeadInvalid, rule.RangeMessage!);
    }

    /// <summary>Hàm làm gì: giờ gửi dạng HH:mm bắt buộc ở hai loại, phải trống ở loại khác (R-14-02-8). Tham số: loại, chữ nhập. Trả về: lỗi hoặc null; <paramref name="sendAt"/> = giờ đã đọc (null khi để trống hợp lệ hoặc lỗi). Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại.</param>
    /// <param name="text">Chữ nhập.</param>
    /// <param name="sendAt">Giờ đã đọc.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationRuleError? CheckSendAt(ENotificationTriggerCode trigger, string? text, out TimeOnly? sendAt)
    {
        sendAt = null;
        if (!RequiresSendAt(trigger))
            return string.IsNullOrWhiteSpace(text) ? null : new NotificationRuleError("SendAtTime", CodeSendAtNotAllowed, SendAtNotAllowedMessage);
        if (!ShiftDefinitionRules.TryParseTime(text, out var time))
            return new NotificationRuleError("SendAtTime", CodeSendAtInvalid, SendAtFormatMessage);
        sendAt = time;
        return null;
    }

    /// <summary>Hàm làm gì: mẫu MỚI CHỌN phải có, cùng loại, cùng kênh và đang hoạt động (R-14-02-5, -6). Tham số: loại, kênh của quy tắc; mẫu (null = không thấy trong khách sạn). Trả về: lỗi TEMPLATE_MISMATCH hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="template">Mẫu.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationRuleError? CheckChosenTemplate(ENotificationTriggerCode trigger, ENotificationChannel channel, NotificationRuleTemplateInfo? template)
        => template is not null && template.TriggerCode == trigger && template.Channel == channel && template.IsActive
            ? null
            : new NotificationRuleError("TemplateId", CodeTemplateMismatch, TemplateMismatchMessage);

    /// <summary>Hàm làm gì: mẫu GIỮ NGUYÊN của quy tắc sắp để hoạt động phải khớp và còn hoạt động (R-14-02-72). Tham số: như <see cref="CheckChosenTemplate"/>. Trả về: TEMPLATE_MISMATCH khi không khớp, TEMPLATE_INACTIVE khi đã ngừng, hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="trigger">Loại.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="template">Mẫu.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationRuleError? CheckActivationTemplate(ENotificationTriggerCode trigger, ENotificationChannel channel, NotificationRuleTemplateInfo? template)
    {
        if (template is null || template.TriggerCode != trigger || template.Channel != channel)
            return new NotificationRuleError("TemplateId", CodeTemplateMismatch, TemplateMismatchMessage);
        return template.IsActive ? null : new NotificationRuleError("TemplateId", CodeTemplateInactive, TemplateInactiveMessage);
    }

    /// <summary>Hàm làm gì: câu cảnh báo số phút nhắc nhỏ hơn hai lần chu kỳ quét (R-14-02-9). Tham số: <paramref name="scanMinutes"/> — chu kỳ quét của khách sạn. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="scanMinutes">Chu kỳ quét.</param>
    /// <returns>Câu.</returns>
    public static string ScanWarning(int scanMinutes)
        => string.Format(CultureInfo.InvariantCulture,
            "Chu kỳ quét của khách sạn là {0} phút, số phút nhắc nên không nhỏ hơn {1} phút, nhắc có thể trễ hoặc bị bỏ lỡ", scanMinutes, scanMinutes * 2L);

    /// <summary>
    /// Hàm làm gì: các cảnh báo cần xác nhận của một lượt ghi (R-14-02-9, -18) — mỗi câu tối đa MỘT lần dù nhiều dòng cùng dính. R-14-02-9 áp dòng loại phút khi lượt ghi để quy tắc HOẠT ĐỘNG hoặc đặt số nhắc mới (tắt quy tắc mà không đổi số nhắc thì không hỏi — thống nhất với Tắt hàng loạt) [AI đề xuất]; R-14-02-18 chỉ dòng ĐANG HOẠT ĐỘNG sau khi ghi
    /// thuộc nhóm nhắc và tiếp thị. Tham số: <paramref name="writes"/> — trạng thái sau ghi; <paramref name="hotelHasContact"/> — khách sạn có điện thoại hoặc email; <paramref name="scanMinutes"/> — chu kỳ quét. Trả về: danh sách (rỗng = không cần xác nhận). Tác dụng phụ: không.
    /// </summary>
    /// <param name="writes">Trạng thái sau ghi.</param>
    /// <param name="hotelHasContact">Có liên hệ.</param>
    /// <param name="scanMinutes">Chu kỳ quét.</param>
    /// <returns>Cảnh báo.</returns>
    public static List<string> Warnings(IReadOnlyCollection<NotificationRuleWarningInput> writes, bool hotelHasContact, int scanMinutes)
    {
        ArgumentNullException.ThrowIfNull(writes);
        var warnings = new List<string>();
        // Cùng MỘT hàm điều kiện với tham số gửi thông báo (#44, R-14-03-25) — không chép lại phép so (A-140).
        if (writes.Any(w => (w.IsActive || w.LeadChanged) && LeadRule(w.Trigger).Unit == ENotificationLeadUnit.Minute && w.LeadOffset is { } lead && NotificationSettingRules.IsScanTooSlow(scanMinutes, lead)))
            warnings.Add(ScanWarning(scanMinutes));
        if (!hotelHasContact && writes.Any(w => w.IsActive && NotificationTriggerCatalog.Find(w.Trigger)?.Group == ENotificationTriggerGroup.ReminderMarketing))
            warnings.Add(MissingContactWarning);
        return warnings;
    }
}
