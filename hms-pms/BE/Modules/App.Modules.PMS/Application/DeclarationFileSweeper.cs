using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tác vụ nền dọn file khai báo hết hạn (R-07-02-16; A-130 mục 2): chạy khi khởi động rồi định kỳ (<see cref="DeclarationFileStoreOptions.SweepMinutes"/>, mặc định 5 phút) — dùng hạ tầng việc nền của .NET
/// (<see cref="BackgroundService"/>) như các job của lõi, báo trạng thái vào <see cref="IBackgroundJobRegistry"/> khi có. CHỈ xoá tệp; không ghi CSDL (lô được đánh dấu <c>FileDeletedAt</c> ở đường xử lý yêu cầu).
/// </summary>
public sealed class DeclarationFileSweeper : BackgroundService
{
    /// <summary>Khoá job trong sổ việc nền.</summary>
    public const string JobKey = "pms.declaration.file-sweeper";

    private readonly IDeclarationFileStore _store;
    private readonly IServiceProvider _services;
    private readonly ILogger<DeclarationFileSweeper> _logger;
    private readonly TimeSpan _interval;

    /// <summary>Hàm làm gì: khởi tạo job. Tham số: kho tệp; cấu hình; bộ cấp dịch vụ (lấy sổ việc nền nếu có); log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="store">Kho tệp tạm.</param>
    /// <param name="options">Cấu hình kho tệp.</param>
    /// <param name="services">Bộ cấp dịch vụ.</param>
    /// <param name="logger">Log.</param>
    public DeclarationFileSweeper(IDeclarationFileStore store, IOptions<DeclarationFileStoreOptions> options, IServiceProvider services, ILogger<DeclarationFileSweeper> logger)
    {
        _store = store;
        _services = services;
        _logger = logger;
        _interval = TimeSpan.FromMinutes(Math.Max(1, options?.Value.SweepMinutes ?? 5));
    }

    /// <summary>
    /// Hàm làm gì: MỘT lượt dọn. Tham số: giờ hiện tại. Trả về: số file đã xoá. Tác dụng phụ: xoá tệp; lỗi được ghi log, không ném.
    /// </summary>
    /// <param name="now">Giờ hiện tại (UTC+7).</param>
    /// <returns>Số file đã xoá.</returns>
    public int SweepOnce(DateTime now)
    {
        try
        {
            var removed = _store.PurgeExpired(now);
            if (removed > 0) _logger.LogInformation("Đã dọn {FileCount} file khai báo lưu trú hết hạn", removed);
            _services.GetService<IBackgroundJobRegistry>()?.ReportResult(JobKey, true, $"{removed} file", now.Add(_interval));
            return removed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Dọn file khai báo lưu trú hết hạn lỗi — thử lại ở lượt sau");
            _services.GetService<IBackgroundJobRegistry>()?.ReportResult(JobKey, false, ex.GetType().Name, now.Add(_interval));
            return 0;
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _services.GetService<IBackgroundJobRegistry>()?.Register(JobKey, "Dọn file khai báo lưu trú hết hạn", _interval);
        using var timer = new PeriodicTimer(_interval);
        do
        {
            SweepOnce(AppClock.Now);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
