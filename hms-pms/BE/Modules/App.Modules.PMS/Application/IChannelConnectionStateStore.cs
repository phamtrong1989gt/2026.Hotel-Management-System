using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cửa đọc / ghi tình trạng chạy của kết nối kênh bán (khách sạn của request) và giữ hạn thuê lượt đẩy, lượt kéo.
/// Khách sạn chưa có dòng cấu hình ⇒ các hàm ghi trả <c>false</c>, không tạo dòng.
/// </summary>
public interface IChannelConnectionStateStore
{
    Task<ChannelConnectionState?> GetAsync(CancellationToken ct = default);

    /// <summary>Ghi kết quả xác thực với Hotel Link.</summary>
    Task<bool> SetAuthAsync(bool ok, CancellationToken ct = default);

    /// <summary>Mã hoặc khoá đổi ⇒ «chưa kiểm tra»; <paramref name="clearCatalog"/> bỏ luôn danh sách loại phòng của khách sạn cũ.</summary>
    Task<bool> ResetAuthAsync(bool clearCatalog, CancellationToken ct = default);

    Task<bool> SetRoomCatalogAsync(string catalogJson, CancellationToken ct = default);

    Task<bool> SetFirstLivePullDoneAsync(bool done, CancellationToken ct = default);

    /// <summary>Giữ lượt đẩy; trả mốc hết hạn làm «vé» để nhả, <c>null</c> = đang có lượt khác.</summary>
    Task<DateTime?> TryAcquirePushLeaseAsync(TimeSpan duration, CancellationToken ct = default);

    /// <summary>Nhả lượt đẩy — chỉ khi vé còn là vé đang giữ.</summary>
    Task<bool> ReleasePushLeaseAsync(DateTime lease, CancellationToken ct = default);

    Task<DateTime?> TryAcquirePullLeaseAsync(TimeSpan duration, CancellationToken ct = default);

    Task<bool> ReleasePullLeaseAsync(DateTime lease, CancellationToken ct = default);

    /// <summary>Gia hạn hạn thuê đẩy đang giữ: chỉ khi mốc còn đúng của mình; trả mốc mới, <c>null</c> = đã mất hạn.</summary>
    Task<DateTime?> RenewPushLeaseAsync(DateTime lease, TimeSpan duration, CancellationToken ct = default);

    /// <summary>Gia hạn hạn thuê kéo, như <see cref="RenewPushLeaseAsync"/>.</summary>
    Task<DateTime?> RenewPullLeaseAsync(DateTime lease, TimeSpan duration, CancellationToken ct = default);

    Task<bool> RecordPushAsync(bool ok, int cells, string? message, CancellationToken ct = default);

    /// <summary>Ghi kết quả lượt kéo; yêu cầu kéo có từ trước <paramref name="startedAt"/> được xoá.</summary>
    Task<bool> RecordPullAsync(DateTime startedAt, bool ok, int newOrders, string? message, CancellationToken ct = default);

    /// <summary>Webhook xin kéo ngay.</summary>
    Task<bool> RequestPullAsync(CancellationToken ct = default);
}
