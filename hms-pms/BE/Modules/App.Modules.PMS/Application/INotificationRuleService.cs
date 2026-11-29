using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ quy tắc thông báo (MOD-14 · F-14-02 đợt 1) — CRUD đơn + danh mục loại, danh sách chọn mẫu và thao tác hàng loạt. Mọi thao tác chỉ trong khách sạn đang mở (R-14-02-1). Không xử lý sự kiện, không gửi (đợt 2).
/// </summary>
public interface INotificationRuleService :
    IService<NotificationRule>,
    ICrudServiceSplit<NotificationRuleDTO, CreateNotificationRuleCommand, EditNotificationRuleCommand, NotificationRuleSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái.</summary>
    /// <param name="command">Bộ lọc (bỏ qua cột chip).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(NotificationRuleCountCommand command, CancellationToken ct = default);

    /// <summary>Danh mục cố định loại thông báo, kênh cho phép, luật số nhắc và giờ gửi (R-14-02-4, -7, -8).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mười bốn loại.</returns>
    Task<APIResponse<List<NotificationRuleCatalogDTO>>> Catalog(CancellationToken ct = default);

    /// <summary>Danh sách mẫu chọn được cho một loại + kênh (R-14-02-6).</summary>
    /// <param name="command">Loại, kênh, mẫu đang gắn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mẫu của khách sạn đang mở.</returns>
    Task<APIResponse<List<NotificationRuleTemplateOptionDTO>>> TemplateOptions(NotificationRuleTemplateOptionsCommand command, CancellationToken ct = default);

    /// <summary>Bật hàng loạt (R-14-02-74).</summary>
    /// <param name="req">Tối đa 100 Id + <c>ConfirmWarnings</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng; hoặc cảnh báo khi thiếu xác nhận.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(NotificationRuleBatchActivateRequest req, CancellationToken ct = default);

    /// <summary>Tắt hàng loạt (R-14-02-74).</summary>
    /// <param name="req">Tối đa 100 Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
