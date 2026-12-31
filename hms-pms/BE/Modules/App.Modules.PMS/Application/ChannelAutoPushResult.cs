namespace App.Modules.PMS.Application;

/// <summary>Kết quả một nhịp đẩy tự động của một khách sạn.</summary>
/// <param name="Ran">Đã xét hàng đợi (tới hạn, giữ được lượt, đã nhận được đơn hoặc quá 30 phút).</param>
/// <param name="PullFailing">Không nhận được đơn trước khi đẩy — bên gọi nhớ mốc bắt đầu.</param>
/// <param name="Cells">Số ô đã đẩy.</param>
/// <param name="Ok">Lượt không có ô bị từ chối hay lỗi.</param>
public sealed record ChannelAutoPushResult(bool Ran, bool PullFailing, int Cells, bool Ok)
{
    public static ChannelAutoPushResult Idle { get; } = new(false, false, 0, true);
}
