using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// REST controller mẫu thông báo (<see cref="NotificationTemplate"/>) — route <c>api/main/NotificationTemplate</c> (FE <c>features/main/notification-template</c>). THEO KHÁCH SẠN (H1): mọi endpoint chỉ xử lý khách sạn của vai trò đang dùng — KHÔNG có tham số <c>HotelId</c>;
/// bản ghi khách sạn khác ⇒ 403, đơn vị chưa gán khách sạn ⇒ 400 (bộ lọc toàn cục). 13 endpoint; KHÔNG Xuất / Nhập Excel (R-14-01-34).
/// Quyền = tên hành động (R67): đọc / đếm / xem trước → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; đăng ký SSO ở script <c>sso-091</c>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class NotificationTemplateController : BaseController<NotificationTemplate, INotificationTemplateService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ mẫu thông báo.</param>
    public NotificationTemplateController(INotificationTemplateService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang mẫu của khách sạn đang mở.</summary>
    /// <param name="model">Bộ lọc + phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang mẫu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<NotificationTemplateDTO>>> SearchPaged([FromQuery] NotificationTemplateSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái kèm số đếm.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] NotificationTemplateCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp một mẫu kèm phiên bản hàng.</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<NotificationTemplateDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Danh mục cố định loại thông báo, kênh và biến.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mười bốn loại.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Catalog")]
    public async Task<APIResponse<List<NotificationTriggerCatalogDTO>>> Catalog(CancellationToken ct)
        => await Service.Catalog(ct);

    /// <summary>Xem trước chữ đang nhập bằng giá trị cố định (không ghi gì). POST vì nội dung dài.</summary>
    /// <param name="value">Chữ đang nhập.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chữ đã dựng.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("Preview")]
    public async Task<APIResponse<NotificationTemplatePreviewDTO>> Preview([FromBody] PreviewNotificationTemplateCommand value, CancellationToken ct)
        => await Service.Preview(value, ct);

    /// <summary>Đếm quy tắc và nhật ký gửi dùng một mẫu, theo từng bảng (trước khi xoá).</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<NotificationTemplateReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Đếm quy tắc hoạt động theo từng mẫu đã chọn (trước khi Tắt hàng loạt). POST vì danh sách Id dài.</summary>
    /// <param name="req">Chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mẫu còn quy tắc hoạt động dùng.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<NotificationTemplateBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm mẫu.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<NotificationTemplateDTO>> Create([FromBody] CreateNotificationTemplateCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa mẫu.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<NotificationTemplateDTO>> Edit([FromBody] EditNotificationTemplateCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá một mẫu.</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản vừa xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<NotificationTemplateDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH
    // ──────────────────────────────────────────

    /// <summary>Xoá hàng loạt.</summary>
    /// <param name="req">Id + xác nhận không đảo ngược.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Bật hàng loạt.</summary>
    /// <param name="req">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Tắt hàng loạt (đòi <c>ConfirmInUse</c> khi còn quy tắc hoạt động dùng).</summary>
    /// <param name="req">Id + cờ xác nhận.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng hoặc cảnh báo.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] NotificationTemplateBatchDeactivateRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);
}
