using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Serilog.Context;
using Serilog.Core;
using Serilog.Events;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chạy TRƯỚC toàn bộ pipeline (R-16-06-3): địa chỉ công khai <c>…/api/main/ChannelWebhook/{mã}</c> được cất mã vào <c>HttpContext.Items</c> rồi đổi đường dẫn thành
/// <c>…/api/main/ChannelWebhook</c> ⇒ bộ chặn tần suất (429 trước action) và các middleware sau đó không thấy mã.
/// <para>Khung web đã chụp đường dẫn GỐC vào phạm vi nhật ký <c>RequestPath</c> TRƯỚC middleware đầu tiên ⇒ mỗi dòng ghi trong lời gọi vẫn mang mã: đẩy thêm vào <c>LogContext</c> một bộ làm giàu
/// ghi đè thuộc tính đó bằng đường dẫn đã che. Dòng «Request starting / finished» của khung nằm ngoài pipeline — bị mức Warning của nhóm <c>Microsoft</c> chặn sẵn.</para>
/// </summary>
public sealed class ChannelWebhookPathStartupFilter : IStartupFilter
{
    public const string ItemKey = "pms.channel.webhook-key";

    private const string Route = "/api/main/ChannelWebhook";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, following) =>
        {
            if (!Mask(context))
            {
                await following(context);
                return;
            }

            using (LogContext.Push(new MaskedRequestPath(context.Request.PathBase + context.Request.Path)))
                await following(context);
        });
        next(app);
    };

    /// <summary>Che mã khỏi đường dẫn của một lời gọi webhook; <c>false</c> = không phải lời gọi có mã.</summary>
    public static bool Mask(HttpContext context)
    {
        var path = context.Request.Path.Value;
        var at = path?.IndexOf(Route + "/", StringComparison.OrdinalIgnoreCase) ?? -1;
        if (at < 0)
            return false;
        context.Items[ItemKey] = path![(at + Route.Length + 1)..].TrimEnd('/');
        var masked = path[..at] + Route;
        context.Request.Path = masked;
        if (context.Features.Get<IHttpRequestFeature>() is { } request)
            request.RawTarget = masked;
        return true;
    }

    private sealed class MaskedRequestPath(string path) : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
            => logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("RequestPath", path));
    }
}
