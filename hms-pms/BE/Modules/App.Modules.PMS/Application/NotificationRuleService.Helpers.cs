using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Hàm dùng chung của <see cref="NotificationRuleService"/>: đọc mẫu / khách sạn / chu kỳ quét (chỉ đọc), cảnh báo, dòng nhật ký, đổi sang DTO.</summary>
public partial class NotificationRuleService
{
    /// <summary>Chữ trạng thái trong nhật ký (R-14-02-28).</summary>
    private const string TextActive = "Hoạt động";

    /// <summary>Chữ trạng thái ngừng trong nhật ký.</summary>
    private const string TextInactive = "Ngừng hoạt động";

    private static APIResponse<T> Fail<T>(string message, string? field = null)
        => APIResponseWith<T>.WithMessage(false, message, field);

    private static APIResponse<T> Fail<T>(NotificationRuleError error)
        => APIResponseWith<T>.WithMessage(false, error.Message, error.Field);

    private static string JoinWarnings(IEnumerable<string> warnings) => string.Join('\n', warnings);

    /// <summary>Hàm làm gì: đọc phần cần của các mẫu thuộc khách sạn đang mở (không đọc tiêu đề / nội dung). Tham số: <paramref name="ids"/>. Trả về: Id → thông tin (mẫu không thấy không có khoá). Tác dụng phụ: một truy vấn; trong giao dịch thì giữ khoá đọc.</summary>
    private async Task<Dictionary<int, NotificationRuleTemplateInfo>> LoadTemplatesAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var wanted = ids.Distinct().ToList();
        var rows = await _templates.SearchAsync(
            x => wanted.Contains(x.Id),
            orderBy: null,
            select: x => new NotificationRuleTemplateInfo(x.Id, x.Code, x.Name, x.TriggerCode, x.Channel, x.IsActive),
            cancellationToken: ct);
        return rows.ToDictionary(x => x.Id);
    }

    private async Task<NotificationRuleTemplateInfo?> LoadTemplateAsync(int id, CancellationToken ct)
        => (await LoadTemplatesAsync([id], ct)).GetValueOrDefault(id);

    /// <summary>
    /// Hàm làm gì: cảnh báo cần xác nhận của một lượt ghi (R-14-02-9, -18): đọc điện thoại / email của khách sạn đang mở và chu kỳ quét (thiếu hàng tham số ⇒ mặc định 15, CR-07). Tham số: <paramref name="writes"/> — trạng thái sau ghi; <paramref name="ct"/>.
    /// Trả về: câu cảnh báo (rỗng = không cần xác nhận). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<List<string>> BuildWarningsAsync(IReadOnlyCollection<NotificationRuleWarningInput> writes, CancellationToken ct)
    {
        if (writes.Count == 0) return [];
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var hasContact = !string.IsNullOrWhiteSpace(hotel?.Phone) || !string.IsNullOrWhiteSpace(hotel?.Email);
        return NotificationRuleRules.Warnings(writes, hasContact, setting?.ScanIntervalMinutes ?? NotificationSettingDefaults.Values.ScanIntervalMinutes);
    }

    /// <summary>
    /// Hàm làm gì: đổi lỗi «ghi chạm 0 hàng» (concurrency token <c>UpdatedDate</c>) thành câu cho người dùng — đọc lại: quy tắc không còn ⇒ "Dữ liệu không tồn tại"; còn ⇒ ERR-STATE «tải lại» dưới ô <c>ExpectedUpdatedDate</c> (hộp hiện dải «Nạp lại»; A-145). Tham số: <paramref name="id"/>, <paramref name="ct"/>.
    /// Trả về: phản hồi từ chối; lỗi khi đọc lại ⇒ phản hồi lỗi chung. Tác dụng phụ: một truy vấn tồn tại.
    /// </summary>
    private async Task<APIResponse<NotificationRuleDTO>> ConcurrencyFailureAsync(int id, CancellationToken ct)
    {
        try
        {
            return await _repository.ExistsAsync(id, ct)
                ? CatalogEditStamp.StateChanged<NotificationRuleDTO>()
                : Fail<NotificationRuleDTO>(ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationRuleDTO>(ex); }
    }

    /// <summary>Hàm làm gì: gắn Mã / Tên / cờ hoạt động của mẫu cho các dòng (MỘT truy vấn cho cả trang). Tác dụng phụ: đổi các DTO truyền vào.</summary>
    private async Task AttachTemplatesAsync(IReadOnlyCollection<NotificationRuleDTO> items, CancellationToken ct)
    {
        var templates = await LoadTemplatesAsync(items.Where(x => x.TemplateId != null).Select(x => x.TemplateId!.Value).ToList(), ct);
        foreach (var item in items)
        {
            if (item.TemplateId is not { } id || !templates.TryGetValue(id, out var template)) continue;
            item.TemplateCode = template.Code;
            item.TemplateName = template.Name;
            item.TemplateIsActive = template.IsActive;
        }
    }

    private async Task<NotificationRuleDTO> ToDtoAsync(NotificationRule entity, CancellationToken ct)
    {
        var dto = _mapper.Map<NotificationRuleDTO>(entity);
        await AttachTemplatesAsync([dto], ct);
        await _userMapping.MapUserObjectAsync<NotificationRuleDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>Hàm làm gì: tên ô bất biến mà lệnh Sửa gửi khác bản lưu (R-14-02-3). Trả về: tên ô đầu tiên khác, hoặc null. Tác dụng phụ: không.</summary>
    private static string? ChangedImmutableField(ENotificationTriggerCode trigger, ENotificationChannel channel, EditNotificationRuleCommand model)
    {
        if (model.TriggerCode != null && model.TriggerCode != trigger)
            return nameof(model.TriggerCode);
        return model.Channel != null && model.Channel != channel ? nameof(model.Channel) : null;
    }

    /// <summary>Tên loại để ghi nhật ký: tên tiếng Việt; dòng đăng ký giữ chuỗi mã.</summary>
    private static string TriggerLabel(string code) => NotificationRuleRules.TriggerOf(code) is { } trigger ? trigger.ToDisplayName() : code;

    private static string ChannelLabel(ENotificationChannel? channel) => channel is { } value ? value.ToDisplayName() : ChangeLogText.Empty;

    private static string CreateLogLine(NotificationRule data, string templateCode)
        => $"Thêm quy tắc thông báo: {TriggerLabel(data.TriggerCode)} — {ChannelLabel(data.Channel)} (mẫu {ChangeLogText.Quote(templateCode)})";

    private static string DeleteLogLine(NotificationRule data)
        => $"Xóa quy tắc thông báo: {TriggerLabel(data.TriggerCode)} — {ChannelLabel(data.Channel)}";

    private static string ActiveChangeLine(bool before, bool after)
        => $"IsActive: {ChangeLogText.FlagText(before, TextActive, TextInactive)} → {ChangeLogText.FlagText(after, TextActive, TextInactive)}";

    private static string NumberText(int? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ChangeLogText.Empty;

    private static string TimeText(TimeOnly? value) => NotificationRuleRules.FormatSendAt(value) ?? ChangeLogText.Empty;

    /// <summary>
    /// Hàm làm gì: MỘT dòng nhật ký mỗi trường thực sự đổi (<c>TemplateId</c>, <c>LeadOffset</c>, <c>SendAtTime</c>, <c>IsActive</c>) dạng «trường: cũ → mới» (R-14-02-28); mẫu ghi Mã [AI đề xuất]. Phải gọi TRƯỚC khi gán đè. Tác dụng phụ: không.
    /// </summary>
    private static List<string> BuildChangeLines(NotificationRule before, int templateId, string? oldTemplateCode, string? newTemplateCode, int? leadOffset, TimeOnly? sendAt, bool isActive)
    {
        var lines = new List<string>();
        if (before.TemplateId != templateId)
            lines.Add($"TemplateId: {ChangeLogText.Quote(oldTemplateCode ?? NumberText(before.TemplateId))} → {ChangeLogText.Quote(newTemplateCode ?? NumberText(templateId))}");
        if (before.LeadOffset != leadOffset)
            lines.Add($"LeadOffset: {NumberText(before.LeadOffset)} → {NumberText(leadOffset)}");
        if (before.SendAtTime != sendAt)
            lines.Add($"SendAtTime: {TimeText(before.SendAtTime)} → {TimeText(sendAt)}");
        if (before.IsActive != isActive)
            lines.Add(ActiveChangeLine(before.IsActive, isActive));
        return lines;
    }
}
