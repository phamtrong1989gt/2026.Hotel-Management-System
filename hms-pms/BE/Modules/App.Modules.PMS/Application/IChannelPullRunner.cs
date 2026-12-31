using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT lượt kéo đơn của khách sạn đang mở (F-16-06): giữ hạn thuê, kéo, ghi hộp thư, áp, báo đã nhận, ghi tình trạng. Dùng chung cho job, «Kéo ngay» và lượt đẩy phòng trống (#51 gọi trước khi đẩy).
/// Không ném lỗi Hotel Link ra ngoài.
/// </summary>
public interface IChannelPullRunner
{
    Task<ChannelPullResult> RunAsync(EChannelReceivedVia via, CancellationToken ct = default);
}
