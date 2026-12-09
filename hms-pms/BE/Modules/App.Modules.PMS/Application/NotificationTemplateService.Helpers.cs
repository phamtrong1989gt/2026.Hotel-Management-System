using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Hàm dùng chung của <see cref="NotificationTemplateService"/>: đếm tham chiếu, câu thông báo, dòng nhật ký, đổi sang DTO.</summary>
public partial class NotificationTemplateService
{
    /// <summary>Chữ trạng thái trong nhật ký (R-14-01-29).</summary>
    private const string TextActive = "Hoạt động";

    /// <summary>Chữ trạng thái ngừng trong nhật ký.</summary>
    private const string TextInactive = "Ngừng hoạt động";

    private static APIResponse<T> Fail<T>(string message, string? field = null)
        => APIResponseWith<T>.WithMessage(false, message, field);

    /// <summary>
    /// Hàm làm gì: tổng số bản ghi tham chiếu (quy tắc mọi trạng thái + nhật ký gửi) theo từng mẫu — MỘT truy vấn gom mỗi bảng (R-14-01-14, DC-12), trong khách sạn đang mở. Tham số: <paramref name="ids"/> — Id mẫu. Trả về: Id → tổng (mẫu không tham chiếu không có khoá). Tác dụng phụ: không.
    /// </summary>
    private async Task<Dictionary<int, int>> CountReferenceTotalsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        var totals = new Dictionary<int, int>(await _ruleRepository.CountByTemplateAsync(ids, activeOnly: false, ct));
        foreach (var (id, count) in await _logRepository.CountByTemplateAsync(ids, ct))
            totals[id] = totals.GetValueOrDefault(id) + count;
        return totals;
    }

    /// <summary>
    /// Hàm làm gì: đổi lỗi «ghi chạm 0 hàng» thành câu cho người dùng — mẫu không còn ⇒ "Dữ liệu không tồn tại"; còn nhưng đã đổi ⇒ "Mẫu đã bị người khác sửa, hãy nạp lại" (R-14-01-17). Tham số: <paramref name="id"/>, <paramref name="field"/> — ô báo khi đã đổi, <paramref name="ct"/>.
    /// Trả về: phản hồi từ chối; lỗi khi đọc lại ⇒ phản hồi lỗi chung. Tác dụng phụ: một truy vấn tồn tại.
    /// </summary>
    private async Task<APIResponse<NotificationTemplateDTO>> ConcurrencyFailureAsync(int id, string? field, CancellationToken ct)
    {
        try
        {
            return await _repository.ExistsAsync(id, ct)
                ? Fail<NotificationTemplateDTO>(MSG_CONCURRENT, field)
                : Fail<NotificationTemplateDTO>(ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationTemplateDTO>(ex); }
    }

    private static string InUseMessage(int total) => $"Không thể xoá vì đã có {total} bản ghi khác sử dụng";

    /// <summary>Câu cảnh báo khi tắt MỘT mẫu đang được quy tắc dùng (R-14-01-13) [AI đề xuất câu chữ].</summary>
    private static string DeactivateWarning(int activeRules)
        => $"Mẫu đang được {activeRules} quy tắc thông báo hoạt động sử dụng. Sau khi tắt, thông báo dùng mẫu này sẽ bị bỏ qua.";

    /// <summary>Câu cảnh báo khi Tắt hàng loạt mà thiếu xác nhận (R-14-01-37) [AI đề xuất câu chữ].</summary>
    private static string DeactivateBatchWarning(int activeRules)
        => $"Có {activeRules} quy tắc thông báo hoạt động đang dùng các mẫu đã chọn. Cần xác nhận trước khi tắt; chưa mẫu nào được ghi.";

    private async Task<NotificationTemplateDTO> ToDtoAsync(NotificationTemplate entity)
    {
        var dto = _mapper.Map<NotificationTemplateDTO>(entity);
        await _userMapping.MapUserObjectAsync<NotificationTemplateDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: tên ô bất biến (Loại, Kênh) mà lệnh Sửa gửi khác bản lưu (R-14-01-5, -6). Mã đã tách ra <c>CODE_IMMUTABLE</c> (R-14-01-2, dev 2026-12-09) — xem <see cref="IsCodeChanged"/>.
    /// Trả về: tên ô đầu tiên khác, hoặc null. Tác dụng phụ: không.
    /// </summary>
    private static string? ChangedImmutableField(NotificationTemplate existing, EditNotificationTemplateCommand model)
    {
        if (model.TriggerCode != null && model.TriggerCode != existing.TriggerCode)
            return nameof(model.TriggerCode);
        return model.Channel != null && model.Channel != existing.Channel ? nameof(model.Channel) : null;
    }

    /// <summary>
    /// Hàm làm gì: lệnh Sửa có mang Mã khác mã đang lưu không (R-14-01-2, dev 2026-12-09 — mã lỗi CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô <c>Code</c>, chung với mọi danh mục: <see cref="CatalogCodeLock"/>).
    /// Lệnh đã bỏ khoảng trắng và đổi CHỮ HOA ở setter nên so KHÔNG phân biệt hoa thường (mã lưu cũ viết thường vẫn gửi lại được chính nó). Mã không gửi (null) ⇒ không đổi. Tác dụng phụ: không.
    /// </summary>
    private static bool IsCodeChanged(NotificationTemplate existing, EditNotificationTemplateCommand model)
        => model.Code != null && !string.Equals(model.Code, existing.Code, StringComparison.OrdinalIgnoreCase);

    private static string CreateLogLine(NotificationTemplate data)
        => $"Thêm mẫu thông báo: {ChangeLogText.Quote(data.Name)} (mã {ChangeLogText.Quote(data.Code)})";

    private static string DeleteLogLine(NotificationTemplate data)
        => $"Xóa mẫu thông báo: {ChangeLogText.Quote(data.Name)} (mã {ChangeLogText.Quote(data.Code)})";

    private static string ActiveChangeLine(bool before, bool after)
        => $"IsActive: {ChangeLogText.FlagText(before, TextActive, TextInactive)} → {ChangeLogText.FlagText(after, TextActive, TextInactive)}";

    /// <summary>Hàm làm gì: MỘT dòng nhật ký mỗi trường thực sự đổi; nội dung chỉ ghi "đã đổi" vì dài hơn cột <c>adm.Log.Action</c> và không lưu bản cũ (R-14-01-29, -31). Phải gọi TRƯỚC khi gán đè. Tác dụng phụ: không.</summary>
    private static List<string> BuildChangeLines(NotificationTemplate before, string name, string? subject, string body, bool isActive)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Name, name, StringComparison.Ordinal))
            lines.Add($"Name: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(name)}");
        if (!string.Equals(before.Subject, subject, StringComparison.Ordinal))
            lines.Add($"Subject: {ChangeLogText.Quote(before.Subject)} → {ChangeLogText.Quote(subject)}");
        if (!string.Equals(before.BodyTemplate, body, StringComparison.Ordinal))
            lines.Add("BodyTemplate: đã đổi");
        if (before.IsActive != isActive)
            lines.Add(ActiveChangeLine(before.IsActive, isActive));
        return lines;
    }
}
