using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ mẫu thông báo (MOD-14 · F-14-01) — CRUD đơn + danh mục loại / biến, xem trước, đếm tham chiếu và thao tác hàng loạt. Mọi thao tác chỉ trong khách sạn đang mở (R-14-01-1).
/// </summary>
public interface INotificationTemplateService :
    IService<NotificationTemplate>,
    ICrudServiceSplit<NotificationTemplateDTO, CreateNotificationTemplateCommand, EditNotificationTemplateCommand, NotificationTemplateSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái.</summary>
    /// <param name="command">Bộ lọc (bỏ qua cột chip).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(NotificationTemplateCountCommand command, CancellationToken ct = default);

    /// <summary>Danh mục cố định loại thông báo, kênh cho phép và biến (R-14-01-5, -6, -9).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mười bốn loại.</returns>
    Task<APIResponse<List<NotificationTriggerCatalogDTO>>> Catalog(CancellationToken ct = default);

    /// <summary>Xem trước chữ đang nhập bằng giá trị cố định (R-14-01-18).</summary>
    /// <param name="command">Chữ đang nhập.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chữ đã dựng hoặc lỗi như khi lưu.</returns>
    Task<APIResponse<NotificationTemplatePreviewDTO>> Preview(PreviewNotificationTemplateCommand command, CancellationToken ct = default);

    /// <summary>Đếm quy tắc và nhật ký gửi đang trỏ tới một mẫu, theo từng bảng (R-14-01-14).</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm.</returns>
    Task<APIResponse<List<NotificationTemplateReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm quy tắc hoạt động theo từng mẫu đang hoạt động đã chọn (hộp Tắt hàng loạt — R-14-01-37).</summary>
    /// <param name="req">Chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mẫu còn quy tắc hoạt động dùng.</returns>
    Task<APIResponse<List<NotificationTemplateBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Bật hàng loạt (R-14-01-36).</summary>
    /// <param name="req">Danh sách Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Tắt hàng loạt, máy chủ đòi xác nhận khi còn quy tắc hoạt động dùng (R-14-01-37).</summary>
    /// <param name="req">Danh sách Id + cờ xác nhận.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng, hoặc cảnh báo cần xác nhận.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(NotificationTemplateBatchDeactivateRequest req, CancellationToken ct = default);
}
