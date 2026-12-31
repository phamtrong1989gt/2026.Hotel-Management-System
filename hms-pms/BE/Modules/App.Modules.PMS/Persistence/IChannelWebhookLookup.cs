namespace App.Modules.PMS.Persistence;

/// <summary>Cửa DUY NHẤT tra mã webhook XUYÊN KHÁCH SẠN (lời gọi ẩn danh, không có vai trò) — chỉ ĐỌC, chỉ trả khách sạn cần kéo; việc ghi làm sau, trong phạm vi khách sạn.</summary>
public interface IChannelWebhookLookup
{
    /// <summary>Khách sạn đang Sử dụng, đang bật Hotel Link và có đúng mã này; <c>null</c> = không có.</summary>
    Task<ChannelWebhookTarget?> FindAsync(string webhookKey, CancellationToken ct = default);
}
