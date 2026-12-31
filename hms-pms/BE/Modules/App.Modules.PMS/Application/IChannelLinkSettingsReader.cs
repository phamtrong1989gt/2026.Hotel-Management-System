namespace App.Modules.PMS.Application;

/// <summary>Đọc ảnh cấu hình Hotel Link MỚI NHẤT của khách sạn đang mở. <c>null</c> = không có khách sạn.</summary>
public interface IChannelLinkSettingsReader
{
    Task<ChannelLinkSettings?> ReadAsync(CancellationToken ct = default);
}
