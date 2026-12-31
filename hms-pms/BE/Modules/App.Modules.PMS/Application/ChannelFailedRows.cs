using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Đưa dòng hàng đợi Lỗi (Hotel Link từ chối loại phòng) về chờ đẩy lại: lượt tự đẩy kế tiếp xử lý như dòng thường (đạt thì đóng,
/// không còn ghép / ngoài khoảng đẩy thì bỏ qua, vẫn bị từ chối thì lại Lỗi). Dòng giữ «đã thử» nên thẻ tình trạng vẫn đỏ trong lúc chờ.</summary>
public static class ChannelFailedRows
{
    public static readonly TimeSpan RetryGap = TimeSpan.FromHours(1);

    private const int BatchSize = 500;

    /// <param name="changes">Hàng đợi của khách sạn hiện hành.</param>
    /// <param name="roomTypeIds">Chỉ các loại này; null = mọi loại.</param>
    /// <param name="userAction">Người vừa sửa (đẩy tay được, lưu ghép) ⇒ thử ở nhịp kế; không thì cách lần thử trước ít nhất một giờ.</param>
    /// <param name="ct">Mã huỷ.</param>
    public static async Task RequeueAsync(IChannelChangeRepository changes, IReadOnlyCollection<int>? roomTypeIds, bool userAction, CancellationToken ct = default)
    {
        var now = AppClock.Now;   // [giờ-thật] mốc hàng đợi
        var refused = HotelLinkErrorKind.VinhVien.Code();
        var rows = await changes.SearchTopAsync(BatchSize, x => x.Status == EChannelChangeStatus.Failed
            || (userAction && x.Status == EChannelChangeStatus.Pending && x.LastErrorCode == refused && x.NextAttemptAt > now), q => q.OrderBy(x => x.Id), cancellationToken: ct);
        var wanted = rows.Where(x => roomTypeIds is null || roomTypeIds.Contains(x.RoomTypeId)).ToList();
        if (wanted.Count == 0)
            return;
        foreach (var row in wanted)
        {
            row.Status = EChannelChangeStatus.Pending;
            row.Attempts = Math.Max(1, row.Attempts);
            row.LeaseUntil = null;
            row.NextAttemptAt = !userAction && row.UpdatedDate is { } tried && tried + RetryGap > now ? tried + RetryGap : now;
            changes.Update(row);
        }

        await changes.SaveChangesAsync(ct);
    }
}
