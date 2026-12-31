namespace App.Modules.PMS.Application;

/// <summary>Cửa DUY NHẤT ghi <c>ChannelSyncLog</c>: che bí mật và dữ liệu khách, cắt độ dài, nuốt lỗi ghi (R-16-01-20).</summary>
public interface IChannelSyncLogWriter
{
    Task WriteAsync(ChannelSyncLogEntry entry, CancellationToken ct = default);
}
