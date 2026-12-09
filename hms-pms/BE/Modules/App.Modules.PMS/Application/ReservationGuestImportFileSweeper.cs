using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tác vụ nền dọn tệp tạm nhập khách hết hạn CF-15 (R-06-13-18; khuôn <see cref="DeclarationFileSweeper"/> — A-130 mục 2): chạy khi khởi động rồi mỗi <c>SweepMinutes</c>;
/// báo kết quả qua <c>IBackgroundJobRegistry</c> của lõi nếu có.
/// </summary>
public sealed class ReservationGuestImportFileSweeper : BackgroundService
{
    /// <summary>Mã việc nền.</summary>
    public const string JobKey = "pms.reservation.guest-import-sweeper";

    private readonly IReservationGuestImportFileStore _store;
    private readonly IServiceProvider _services;
    private readonly ILogger<ReservationGuestImportFileSweeper> _logger;
    private readonly TimeSpan _interval;

    /// <summary>Hàm làm gì: khởi tạo tác vụ dọn.</summary>
    /// <param name="store">Kho tệp tạm.</param>
    /// <param name="options">Cấu hình (chu kỳ).</param>
    /// <param name="services">Nhà cung cấp dịch vụ (registry việc nền, tuỳ chọn).</param>
    /// <param name="logger">Nhật ký.</param>
    public ReservationGuestImportFileSweeper(IReservationGuestImportFileStore store, IOptions<ReservationGuestImportFileOptions> options, IServiceProvider services, ILogger<ReservationGuestImportFileSweeper> logger)
    {
        _store = store;
        _services = services;
        _logger = logger;
        _interval = TimeSpan.FromMinutes(Math.Max(1, options?.Value.SweepMinutes ?? 10));
    }

    /// <summary>Hàm làm gì: dọn một lượt. Trả về: số tệp đã xoá (lỗi ⇒ 0, thử lại lượt sau).</summary>
    /// <param name="now">Thời điểm (UTC+7).</param>
    /// <returns>Số tệp.</returns>
    public int SweepOnce(DateTime now)
    {
        try
        {
            var removed = _store.PurgeExpired(now);
            if (removed > 0)
                _logger.LogInformation("Đã dọn {FileCount} tệp nhập khách hết hạn", removed);
            _services.GetService<IBackgroundJobRegistry>()?.ReportResult(JobKey, true, $"{removed} file", now.Add(_interval));
            return removed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Dọn tệp nhập khách hết hạn lỗi — thử lại ở lượt sau");
            _services.GetService<IBackgroundJobRegistry>()?.ReportResult(JobKey, false, ex.GetType().Name, now.Add(_interval));
            return 0;
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _services.GetService<IBackgroundJobRegistry>()?.Register(JobKey, "Dọn tệp nhập danh sách khách hết hạn", _interval);
        using var timer = new PeriodicTimer(_interval);
        do
        {
            SweepOnce(AppClock.Now);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
