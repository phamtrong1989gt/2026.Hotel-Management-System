using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chốt MỘT lần lúc khởi động (A-237 · K5-5): so bảng kê script với sổ <c>adm.SchemaVersion</c>. Thiếu script: chặn (Production, hoặc <c>Pms:SchemaCheck:Mode = Block</c>) hoặc ghi lỗi rồi chạy.
/// Không đọc được sổ (không nối được CSDL…) ⇒ chỉ cảnh báo, không nói là thiếu script; thiếu hẳn BẢNG sổ = thiếu mọi script.
/// </summary>
public sealed class SchemaScriptStartupCheck : IHostedService
{
    private readonly ILogger<SchemaScriptStartupCheck> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    /// <summary>Nhận nhật ký, cấu hình, môi trường và nhà máy context nhỏ (cùng chuỗi kết nối nghiệp vụ).</summary>
    public SchemaScriptStartupCheck(ILogger<SchemaScriptStartupCheck> logger, IConfiguration configuration, IHostEnvironment environment, IDbContextFactory<HotelLookupDbContext> contexts)
    {
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
        ReadRecorded = ct => ReadFromDatabaseAsync(contexts, ct);
    }

    /// <summary>Đọc sổ: tên script đã ghi; <c>null</c> = không có bảng sổ; ném lỗi = không đọc được — test đổi được.</summary>
    internal Func<CancellationToken, Task<IReadOnlyList<string>?>> ReadRecorded { get; set; }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string>? recorded;
        try
        {
            recorded = await ReadRecorded(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Chưa kiểm được CSDL đã đủ script hay chưa: không đọc được sổ script");
            return;
        }

        var missing = SchemaScriptRules.Missing(SchemaScriptRules.RequiredScripts(), recorded ?? []);
        if (missing.Count == 0)
            return;

        var message = SchemaScriptRules.MissingMessage(missing);
        if (SchemaScriptRules.Blocks(_configuration[$"{SchemaCheckOptions.Section}:{nameof(SchemaCheckOptions.Mode)}"], _environment.IsProduction()))
            throw new InvalidOperationException(message);
        _logger.LogError("{Message}", message);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task<IReadOnlyList<string>?> ReadFromDatabaseAsync(IDbContextFactory<HotelLookupDbContext> contexts, CancellationToken ct)
    {
        await using var context = await contexts.CreateDbContextAsync(ct);
        var table = await context.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]").ToListAsync(ct);   // hotel-scope-ok: chỉ đọc bảng hệ thống lúc khởi động, không có dữ liệu theo khách sạn
        if (table[0] == 0)
            return null;
        return await context.Database.SqlQueryRaw<string>("SELECT [Script] AS [Value] FROM adm.SchemaVersion").ToListAsync(ct);   // hotel-scope-ok: sổ script toàn CSDL, chỉ đọc
    }
}
