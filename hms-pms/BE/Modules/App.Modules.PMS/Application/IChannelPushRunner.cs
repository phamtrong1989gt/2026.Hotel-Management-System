namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT bộ đẩy dùng chung cho job và đẩy tay: đọc số Hotel Link theo đoạn ≤ 10 ngày, chỉ gửi ô khác, gộp ngày, kết quả theo từng loại phòng, ghi nhật ký. Không ném lỗi Hotel Link ra ngoài.
/// </summary>
public interface IChannelPushRunner
{
    Task<ChannelPushReport> RunAsync(ChannelPushRequest request, CancellationToken ct = default);
}
