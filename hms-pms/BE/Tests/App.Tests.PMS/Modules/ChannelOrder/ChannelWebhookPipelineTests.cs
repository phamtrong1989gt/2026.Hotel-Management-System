using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>R-16-06-3 trên pipeline thật: gọi quá tần suất (429 trước action) và gọi sai mã đều không để mã vào nhật ký.</summary>
public sealed class ChannelWebhookPipelineTests
{
    private const string Secret = "Ma-bi-mat-webhook_123";

    [Fact]
    public void ModuleDangKyBoLocCheMa()
        => new ServiceCollection().AddPmsModule().Should().Contain(x => x.ServiceType == typeof(IStartupFilter) && x.ImplementationType == typeof(ChannelWebhookPathStartupFilter));

    [Fact]
    public async Task QuaTanSuatVaSaiMa_NhatKyKhongCoMa()
    {
        var log = new Collector();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var serilog = new LoggerConfiguration().MinimumLevel.Verbose()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)   // như LogStreams.UseStandardSchema của lõi
            .Enrich.FromLogContext().WriteTo.Sink(log).CreateLogger();
        builder.Logging.ClearProviders().AddProvider(new SerilogLoggerProvider(serilog)).SetMinimumLevel(LogLevel.Trace)
            .AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);   // mức ghim của phần mềm
        builder.Services.AddSingleton<IStartupFilter, ChannelWebhookPathStartupFilter>();
        var seen = new ConcurrentQueue<string?>();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter("webhook", x => { x.PermitLimit = 1; x.Window = TimeSpan.FromMinutes(5); x.QueueLimit = 0; });
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.RequestServices.GetRequiredService<ILogger<ChannelWebhookPipelineTests>>()
                    .LogWarning("429 {Path}{Query}", context.HttpContext.Request.Path, context.HttpContext.Request.QueryString);
                return ValueTask.CompletedTask;
            };
        });
        await using var app = builder.Build();
        app.UseRateLimiter();
        app.MapPost("/api/main/ChannelWebhook", (HttpContext http) =>
        {
            seen.Enqueue(http.Items[ChannelWebhookPathStartupFilter.ItemKey] as string);
            return Results.Ok();
        }).RequireRateLimiting("webhook");
        await app.StartAsync();

        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        var first = await client.PostAsync($"/api/main/ChannelWebhook/{Secret}", null);
        var second = await client.PostAsync($"/api/main/ChannelWebhook/{Secret}", null);
        var wrong = await client.PostAsync($"/api/main/channelwebhook/{Secret}-sai", null);
        await app.StopAsync();

        ((int)first.StatusCode, (int)second.StatusCode, (int)wrong.StatusCode).Should().Be((200, 429, 429));
        seen.Should().Equal(Secret);
        log.Lines.Should().Contain(x => x.StartsWith("429 ", StringComparison.Ordinal));
        log.Lines.Should().NotContain(x => x.Contains(Secret, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Nhận đúng cái tệp nhật ký thật nhận: câu đã dựng cộng mọi thuộc tính (kể cả RequestPath do khung gắn).</summary>
    private sealed class Collector : ILogEventSink
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public void Emit(LogEvent logEvent)
            => Lines.Enqueue(logEvent.RenderMessage() + " | " + string.Join("; ", logEvent.Properties.Select(x => x.Key + "=" + x.Value)) + logEvent.Exception);
    }
}
