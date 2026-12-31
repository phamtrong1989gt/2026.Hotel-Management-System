namespace App.Modules.PMS.Application;

/// <summary>Dọn hàng đợi (30 ngày, R-16-04-12) và nhật ký Hotel Link (90 ngày, R-16-08-6) của khách sạn đang mở.</summary>
public interface IChannelSyncCleaner
{
    Task<int> CleanAsync(DateTime now, CancellationToken ct = default);
}
