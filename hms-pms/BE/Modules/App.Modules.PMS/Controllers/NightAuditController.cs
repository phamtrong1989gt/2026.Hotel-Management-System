using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// REST controller của MOD-11 «Đóng ngày» — route <c>api/main/NightAudit</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/night-audit</c>); entity gốc <see cref="TimeSystem"/>.
/// Đợt 1 (F-11-01): <c>CurrentDate</c> (<c>Index</c>). Đợt 2 (A-114): xem trước + <c>CloseDay</c> (quyền <c>CloseDay</c>, K23), xem trước + <c>ReopenDay</c> (quyền <c>ReopenDay</c>, K24), nhật ký (<c>Index</c> / <c>Detail</c>).
/// Đợt 3 (A-135): xem trước + <c>SetDate</c> (quyền <c>SetDate</c>, K25); Rà soát dữ liệu <c>Scan*</c> (quyền <c>ScanIndex</c> / <c>ScanRun</c> / <c>ScanExport</c>, decisions #30).
/// Màn xem trước dùng CHUNG quyền của lệnh (decisions #19). KHÔNG Create / Edit / Delete / Export (R-11-04-1). <c>HashRole = MD5("nightaudit/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class NightAuditController : BaseController<TimeSystem, INightAuditService>
{
    private readonly INightAuditScanService _scan;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ MOD-11 (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ MOD-11.</param>
    /// <param name="scan">Dịch vụ Rà soát dữ liệu (F-11-06, đợt 3).</param>
    public NightAuditController(INightAuditService service, INightAuditScanService scan) : base(service)
    {
        _scan = scan;
    }

    // ── ĐỌC ──

    /// <summary>Ngày hệ thống của khách sạn đang làm việc (hộp «Ngày hệ thống»): khách sạn, ngày hệ thống, ngày đồng hồ UTC+7, chênh lệch.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu hiển thị; khách sạn chưa có dòng ⇒ <c>HasBusinessDate = false</c>.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CurrentDate")]
    public async Task<APIResponse<NightAuditCurrentDateDTO>> CurrentDate(CancellationToken ct)
        => await Service.GetCurrentDate(ct);

    /// <summary>Danh sách nhật ký đóng ngày (F-11-04 M1).</summary>
    /// <param name="model">Lọc / sắp / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang nhật ký.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<NightAuditLogDTO>>> SearchPaged([FromQuery] NightAuditLogSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Số đếm chip Loại (F-11-04 M1).</summary>
    /// <param name="model">Lọc ngày.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountByAction")]
    public async Task<APIResponse<NightAuditActionCountDTO>> CountByAction([FromQuery] NightAuditLogSearchPagedCommand model, CancellationToken ct)
        => await Service.CountByAction(model, ct);

    /// <summary>Một dòng nhật ký đóng ngày (F-11-04 M2).</summary>
    /// <param name="id">Id dòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng nhật ký.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<NightAuditLogDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Xem trước Đóng ngày — GATE-05 không khoá (F-11-02 M1 / M2).</summary>
    /// <param name="model">Lọc / trang đầu bảng Vướng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Màn Đóng ngày.</returns>
    [AuthorizePermission("CloseDay")]
    [HttpGet("PreviewClose")]
    public async Task<APIResponse<NightAuditClosePreviewDTO>> PreviewClose([FromQuery] NightAuditIssueQuery model, CancellationToken ct)
        => await Service.PreviewClose(model, ct);

    /// <summary>Một trang Vướng của lượt xem trước Đóng ngày (bản lưu tạm 60 phút).</summary>
    /// <param name="model">Lượt / lọc / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang Vướng.</returns>
    [AuthorizePermission("CloseDay")]
    [HttpGet("CloseIssues")]
    public async Task<APIResponse<NightAuditIssuePageDTO>> CloseIssues([FromQuery] NightAuditIssueQuery model, CancellationToken ct)
        => await Service.CloseIssues(model, ct);

    /// <summary>Xem trước Mở lại ngày — GATE-06 không khoá (F-11-03 M1).</summary>
    /// <param name="model">Lọc / trang đầu bảng Vướng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Màn Mở lại ngày.</returns>
    [AuthorizePermission("ReopenDay")]
    [HttpGet("PreviewReopen")]
    public async Task<APIResponse<NightAuditReopenPreviewDTO>> PreviewReopen([FromQuery] NightAuditIssueQuery model, CancellationToken ct)
        => await Service.PreviewReopen(model, ct);

    /// <summary>Một trang Vướng của lượt xem trước Mở lại ngày.</summary>
    /// <param name="model">Lượt / lọc / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang Vướng.</returns>
    [AuthorizePermission("ReopenDay")]
    [HttpGet("ReopenIssues")]
    public async Task<APIResponse<NightAuditIssuePageDTO>> ReopenIssues([FromQuery] NightAuditIssueQuery model, CancellationToken ct)
        => await Service.ReopenIssues(model, ct);

    // ── GHI ──

    /// <summary>K23 Đóng ngày (TX-08).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    [AuthorizePermission("CloseDay")]
    [HttpPost("CloseDay")]
    public async Task<APIResponse<NightAuditCommandResultDTO>> CloseDay([FromBody] CloseDayCommand value, CancellationToken ct)
        => await Service.CloseDay(value, ct);

    /// <summary>K24 Mở lại ngày (TX-08).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    [AuthorizePermission("ReopenDay")]
    [HttpPost("ReopenDay")]
    public async Task<APIResponse<NightAuditCommandResultDTO>> ReopenDay([FromBody] ReopenDayCommand value, CancellationToken ct)
        => await Service.ReopenDay(value, ct);

    // ── ĐỢT 3 (A-135): SỬA NGÀY HỆ THỐNG (F-11-05) ──

    /// <summary>Xem trước Sửa ngày hệ thống (F-11-05 M1): D · C · L · ExpectedLogId; N hợp lệ ⇒ GATE-06 không khoá (FromDate = min(N, D)).</summary>
    /// <param name="model">Ngày mới N + trang Vướng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Màn Sửa ngày hệ thống.</returns>
    [AuthorizePermission("SetDate")]
    [HttpGet("PreviewSetDate")]
    public async Task<APIResponse<NightAuditSetDatePreviewDTO>> PreviewSetDate([FromQuery] NightAuditSetDateQuery model, CancellationToken ct)
        => await Service.PreviewSetDate(model, ct);

    /// <summary>Một trang Vướng của lượt xem trước Sửa ngày (hết hạn ⇒ chạy lại).</summary>
    /// <param name="model">Mã lượt + N + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang Vướng.</returns>
    [AuthorizePermission("SetDate")]
    [HttpGet("SetDateIssues")]
    public async Task<APIResponse<NightAuditIssuePageDTO>> SetDateIssues([FromQuery] NightAuditSetDateQuery model, CancellationToken ct)
        => await Service.SetDateIssues(model, ct);

    /// <summary>K25 Sửa ngày hệ thống (TX-18).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    [AuthorizePermission("SetDate")]
    [HttpPost("SetDate")]
    public async Task<APIResponse<NightAuditCommandResultDTO>> SetDate([FromBody] SetDateCommand value, CancellationToken ct)
        => await Service.SetDate(value, ct);

    // ── ĐỢT 3 (A-135): RÀ SOÁT DỮ LIỆU (F-11-06) ──

    /// <summary>Đầu màn Rà soát dữ liệu (khoảng mặc định, danh mục bộ lọc, lượt gần nhất).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đầu màn.</returns>
    [AuthorizePermission("ScanIndex")]
    [HttpGet("ScanInfo")]
    public async Task<APIResponse<NightAuditScanInfoDTO>> ScanInfo(CancellationToken ct)
        => await _scan.ScanInfo(ct);

    /// <summary>Chạy rà soát (M11-F06-RUN_SCAN).</summary>
    /// <param name="value">Khoảng ngày + bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ (rời trang ⇒ dừng, không lưu).</param>
    /// <returns>Kết quả tổng.</returns>
    [AuthorizePermission("ScanRun")]
    [HttpPost("Scan")]
    public async Task<APIResponse<NightAuditScanResultDTO>> Scan([FromBody] NightAuditScanCommand value, CancellationToken ct)
        => await _scan.Scan(value, ct);

    /// <summary>Chạy lại riêng một ngày của lượt (R-11-06-26).</summary>
    /// <param name="value">Mã lượt + ngày.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tổng.</returns>
    [AuthorizePermission("ScanRun")]
    [HttpPost("ScanDay")]
    public async Task<APIResponse<NightAuditScanResultDTO>> ScanDay([FromBody] NightAuditScanDayCommand value, CancellationToken ct)
        => await _scan.ScanDay(value, ct);

    /// <summary>Đọc lại kết quả tổng của lượt.</summary>
    /// <param name="model">Mã lượt + bộ lọc + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tổng.</returns>
    [AuthorizePermission("ScanIndex")]
    [HttpGet("ScanResult")]
    public async Task<APIResponse<NightAuditScanResultDTO>> ScanResult([FromQuery] NightAuditScanQuery model, CancellationToken ct)
        => await _scan.ScanResult(model, ct);

    /// <summary>Một trang dòng vướng của lượt.</summary>
    /// <param name="model">Mã lượt + bộ lọc + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang vướng.</returns>
    [AuthorizePermission("ScanIndex")]
    [HttpGet("ScanIssues")]
    public async Task<APIResponse<NightAuditScanIssuePageDTO>> ScanIssues([FromQuery] NightAuditScanQuery model, CancellationToken ct)
        => await _scan.ScanIssues(model, ct);

    /// <summary>Xuất Excel đúng phần đang hiển thị (ghi nhật ký TRƯỚC; trả tệp).</summary>
    /// <param name="value">Mã lượt + bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp xlsx hoặc phong bì lỗi.</returns>
    [AuthorizePermission("ScanExport")]
    [HttpPost("ScanExport")]
    public async Task<IActionResult> ScanExport([FromBody] NightAuditScanQuery value, CancellationToken ct)
    {
        var result = await _scan.ScanExport(value, ct);
        return result.Status && result.Data is { } file
            ? File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName)
            : Ok(result);
    }
}
