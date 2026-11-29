using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// REST controller của MOD-11 «Đóng ngày» — route <c>api/main/NightAudit</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/night-audit</c>); entity gốc <see cref="TimeSystem"/>.
/// Đợt 1 (F-11-01): MỘT endpoint đọc <c>CurrentDate</c> với quyền <c>Index</c> (R67; dev chốt 2026-11-26). Dòng ngày hệ thống do bên nhận sự kiện tạo, không có endpoint ghi (R-11-01-1, 13). <c>HashRole = MD5("nightaudit/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class NightAuditController : BaseController<TimeSystem, INightAuditService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ MOD-11 (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ MOD-11.</param>
    public NightAuditController(INightAuditService service) : base(service)
    {
    }

    /// <summary>Ngày hệ thống của khách sạn đang làm việc (hộp «Ngày hệ thống»): khách sạn, ngày hệ thống, ngày đồng hồ UTC+7, chênh lệch.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu hiển thị; khách sạn chưa có dòng ⇒ <c>HasBusinessDate = false</c>.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CurrentDate")]
    public async Task<APIResponse<NightAuditCurrentDateDTO>> CurrentDate(CancellationToken ct)
        => await Service.GetCurrentDate(ct);
}
