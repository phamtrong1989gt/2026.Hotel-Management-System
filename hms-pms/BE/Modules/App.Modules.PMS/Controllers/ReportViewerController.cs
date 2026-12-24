using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Chuyển tiếp lệnh của viewer báo cáo (đọc trang, xuất, in) sang Report Service — Report Service chỉ ở mạng nội bộ.
/// Tài khoản còn hiệu lực là đủ: quyền «In» của từng báo cáo đã kiểm lúc MỞ PHIÊN (<c>ViewPdf</c>), và phiên chỉ chủ của nó đọc được.
/// </summary>
[AuthorizeActiveUser]
[DisableApiEncryption("Viewer báo cáo của DevExpress gửi fetch thường, không đi qua lớp mã hoá của HttpClient")]
[ApiController]
[Route("api/report-viewer")]
public sealed class ReportViewerController(IReportViewer viewer, ICurrentUserService user) : ControllerBase
{
    /// <summary>
    /// Đường DUY NHẤT của viewer được mở; thiết kế / trình dựng truy vấn không chuyển tiếp.
    /// <para>
    /// Thân phản hồi phải được ghi ở bước THỰC THI KẾT QUẢ (<see cref="ForwardResult"/>), không ghi ngay trong action: bộ lọc kết quả toàn cục
    /// <c>SyncVersionHeadersFilter</c> đặt header <c>X-Catalog-Version</c> ở <c>OnResultExecuting</c> — chạy SAU action. Ghi thân trong action rồi trả <c>EmptyResult</c>
    /// thì bộ lọc đặt header khi phản hồi đã bắt đầu ⇒ <c>InvalidOperationException</c> «Headers are read-only», Kestrel cắt luồng HTTP/2
    /// (<c>ERR_HTTP2_PROTOCOL_ERROR</c>) và viewer báo «Could not open report … Failed to fetch» (phát hiện 2026-12-21 khi mở báo cáo ở màn «Báo cáo» và «Xem bản in»).
    /// </para>
    /// </summary>
    [HttpGet("DXXRDV"), HttpPost("DXXRDV")]
    public IActionResult Forward()
        => new ForwardResult(viewer, user.UserId.ToString(CultureInfo.InvariantCulture));

    /// <summary>Chuyển tiếp lệnh của viewer sang Report Service lúc thực thi kết quả (sau mọi bộ lọc kết quả đã đặt header xong).</summary>
    private sealed class ForwardResult(IReportViewer viewer, string owner) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context)
            => viewer.ForwardAsync(context.HttpContext, owner, context.HttpContext.RequestAborted);
    }
}
