using App.Modules.PMS.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PTCore.AspNetCore;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Cửa Hotel Link báo «có đơn mới» (R-16-06-2): <c>POST api/main/ChannelWebhook/{key}</c>. Ẩn danh — mã bí mật trong đường dẫn chỉ để biết khách sạn nào cần kéo sớm;
/// KHÔNG đọc thân lời gọi, luôn trả 200 rỗng (mã đúng hay sai như nhau), mã không vào log (R-16-06-3).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("webhook")]
[DisableApiEncryption("Hotel Link gọi từ hệ thống bên thứ ba, không biết mã hoá API; PMS không đọc thân lời gọi và không trả dữ liệu")]
public sealed class ChannelWebhookController : ControllerBase
{
    private const int MaximumWebhookBytes = 1_048_576;
    private readonly IChannelWebhookService _webhook;

    public ChannelWebhookController(IChannelWebhookService webhook) => _webhook = webhook;

    [HttpPost]
    [RequestSizeLimit(MaximumWebhookBytes)]
    public async Task<IActionResult> Signal(CancellationToken ct)
    {
        // Mã nằm trong Items: ChannelWebhookPathStartupFilter đã gỡ khỏi đường dẫn trước khi request vào pipeline.
        await _webhook.SignalAsync(HttpContext.Items[ChannelWebhookPathStartupFilter.ItemKey] as string, ct);
        return Ok();
    }
}
