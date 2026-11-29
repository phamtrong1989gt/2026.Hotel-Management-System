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
/// REST controller quy tắc thông báo (<see cref="NotificationRule"/>) — route <c>api/main/NotificationRule</c> (FE <c>features/main/notification-rule</c>). THEO KHÁCH SẠN (H1): mọi endpoint chỉ xử lý khách sạn của vai trò đang dùng — KHÔNG có tham số <c>HotelId</c>;
/// bản ghi khách sạn khác ⇒ 403, đơn vị chưa gán khách sạn ⇒ 400 (bộ lọc toàn cục). 11 endpoint; KHÔNG Xuất / Nhập Excel (R-14-02-73).
/// Quyền = tên hành động (R67): đọc / đếm / danh mục / danh sách chọn mẫu → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; đăng ký SSO ở script <c>sso-093</c>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class NotificationRuleController : BaseController<NotificationRule, INotificationRuleService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ quy tắc thông báo.</param>
    public NotificationRuleController(INotificationRuleService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang quy tắc của khách sạn đang mở.</summary>
    /// <param name="model">Bộ lọc + phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang quy tắc.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<NotificationRuleDTO>>> SearchPaged([FromQuery] NotificationRuleSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái kèm số đếm.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] NotificationRuleCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp một quy tắc.</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<NotificationRuleDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Danh mục cố định loại thông báo, kênh cho phép, số nhắc và giờ gửi.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mười bốn loại.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Catalog")]
    public async Task<APIResponse<List<NotificationRuleCatalogDTO>>> Catalog(CancellationToken ct)
        => await Service.Catalog(ct);

    /// <summary>Danh sách mẫu chọn được cho một loại + kênh.</summary>
    /// <param name="model">Loại, kênh, mẫu đang gắn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mẫu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("TemplateOptions")]
    public async Task<APIResponse<List<NotificationRuleTemplateOptionDTO>>> TemplateOptions([FromQuery] NotificationRuleTemplateOptionsCommand model, CancellationToken ct)
        => await Service.TemplateOptions(model, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm quy tắc.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Quy tắc đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<NotificationRuleDTO>> Create([FromBody] CreateNotificationRuleCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa quy tắc.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Quy tắc đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<NotificationRuleDTO>> Edit([FromBody] EditNotificationRuleCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá một quy tắc đã ngừng hoạt động.</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Quy tắc đã xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<NotificationRuleDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    /// <summary>Xoá hàng loạt.</summary>
    /// <param name="req">Danh sách Id + xác nhận.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Bật hàng loạt.</summary>
    /// <param name="req">Danh sách Id + <c>ConfirmWarnings</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] NotificationRuleBatchActivateRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Tắt hàng loạt.</summary>
    /// <param name="req">Danh sách Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);
}
