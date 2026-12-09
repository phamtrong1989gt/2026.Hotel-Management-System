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
/// Controller module NotificationLog (#45; MOD-14 F-14-04 / 05 / 06) — route <c>api/main/NotificationLog</c>. Quyền SSO theo DEV CHỐT 3 (A-147): <c>Index</c> (M1 + Count) · <c>Detail</c> (M2) · <c>Resend</c> (K74, CẢ hai nút)
/// · <c>Schedule</c> (M5) · <c>RunNow</c> (M6) · <c>Alerts</c> (M7 + huy hiệu) · <c>MarkSeen</c>. KHÔNG Thêm / Sửa / Xoá / Xuất / Nhập (R-14-04-4, R-14-06-21, DEV CHỐT 4). Không tham số HotelId (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class NotificationLogController : BaseController<NotificationLog, INotificationLogService>
{
    /// <summary>Hàm làm gì: khởi tạo. Tham số: dịch vụ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ của module.</param>
    public NotificationLogController(INotificationLogService service) : base(service)
    {
    }

    /// <summary>M1 — danh sách nhật ký gửi (R-14-04-51, 52).</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang kết quả.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<NotificationLogDTO>>> SearchPaged([FromQuery] NotificationLogSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>M1 — chip trạng thái.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<ENotificationLogStatus>>>> Count([FromQuery] NotificationLogCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Danh mục ô lọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh mục.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Catalog")]
    public async Task<APIResponse<NotificationLogCatalogDTO>> Catalog(CancellationToken ct)
        => await Service.Catalog(ct);

    /// <summary>M2 — chi tiết dòng nhật ký.</summary>
    /// <param name="id">Id dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<NotificationLogDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>M3 — Gửi lại (K74 ResendNotification).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Resend")]
    [HttpPost("Resend")]
    public async Task<APIResponse<NotificationResendResultDTO>> Resend([FromBody] NotificationResendCommand value, CancellationToken ct)
        => await Service.Resend(value, ct);

    /// <summary>M4 — Gửi lại tới địa chỉ khác (K74, cùng quyền Resend — tệp luồng §3).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Resend")]
    [HttpPost("ResendOther")]
    public async Task<APIResponse<NotificationResendResultDTO>> ResendOther([FromBody] NotificationResendOtherCommand value, CancellationToken ct)
        => await Service.ResendOther(value, ct);

    /// <summary>M5 — trạng thái quét theo lịch.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trạng thái.</returns>
    [AuthorizePermission("Schedule")]
    [HttpGet("GetSchedule")]
    public async Task<APIResponse<NotificationScheduleDTO>> GetSchedule(CancellationToken ct)
        => await Service.GetSchedule(ct);

    /// <summary>M6 — Chạy ngay.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả quét.</returns>
    [AuthorizePermission("RunNow")]
    [HttpPost("RunNow")]
    public async Task<APIResponse<NotificationRunNowResultDTO>> RunNow(CancellationToken ct)
        => await Service.RunNow(ct);

    /// <summary>M7 — danh sách cảnh báo vận hành.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang kết quả.</returns>
    [AuthorizePermission("Alerts")]
    [HttpGet("SearchAlerts")]
    public async Task<APIResponse<List<NotificationAlertDTO>>> SearchAlerts([FromQuery] NotificationAlertSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchAlerts(model, ct);

    /// <summary>M8 — một cảnh báo.</summary>
    /// <param name="id">Id dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Cảnh báo.</returns>
    [AuthorizePermission("Alerts")]
    [HttpGet("GetAlert/{id}")]
    public async Task<APIResponse<NotificationAlertDTO>> GetAlert(int id, CancellationToken ct)
        => await Service.GetAlert(id, ct);

    /// <summary>Huy hiệu cảnh báo mới + dải «chưa đóng ngày».</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tóm tắt.</returns>
    [AuthorizePermission("Alerts")]
    [HttpGet("AlertSummary")]
    public async Task<APIResponse<NotificationAlertSummaryDTO>> AlertSummary(CancellationToken ct)
        => await Service.AlertSummary(ct);

    /// <summary>Đánh dấu đã xem cảnh báo (theo người dùng).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tóm tắt sau khi đặt.</returns>
    [AuthorizePermission("MarkSeen")]
    [HttpPost("MarkSeen")]
    public async Task<APIResponse<NotificationAlertSummaryDTO>> MarkSeen(CancellationToken ct)
        => await Service.MarkSeen(ct);
}
