using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT chỗ duy nhất ĐỔI <c>Room.HousekeepingStatus</c> (F-05-03 R-05-03-3, -11, -12, -35, -36): đặt trạng thái + <c>HousekeepingUpdatedAt</c> trên bản ghi ĐANG THEO DÕI, ghi dòng nhật ký «HousekeepingStatus: cũ → mới»
/// (TRƯỚC khi người gọi lưu — R68) và phát EV-16. KHÔNG chạm <c>UpdatedDate</c> / <c>UpdatedUser</c> hay cột nào khác của <c>Room</c>; KHÔNG lưu, KHÔNG mở giao dịch (người gọi lo). Dịch vụ K65 và ba bên nhận K66 dùng chung.
/// </summary>
public static class HousekeepingStatusWriter
{
    /// <summary>
    /// Hàm làm gì: đổi trạng thái buồng phòng của <paramref name="room"/> (đang theo dõi) sang <paramref name="newStatus"/>, ghi mốc <paramref name="updatedAt"/>, ghi nhật ký và phát EV-16.
    /// Tham số: phòng; trạng thái mới; mốc; tiền tố nhật ký (hành động K65 hoặc nguồn K66); bộ ghi nhật ký; bộ phát sự kiện; lô (khi là dòng lô); token huỷ.
    /// Trả về: tác vụ. Tác dụng phụ: sửa ba cột trong bộ nhớ, MỘT dòng nhật ký (chưa lưu), phát EV-16 đồng bộ. Trạng thái không đổi ⇒ không làm gì.
    /// </summary>
    /// <param name="room">Phòng đang theo dõi.</param>
    /// <param name="newStatus">Trạng thái mới.</param>
    /// <param name="updatedAt">Mốc ghi vào HousekeepingUpdatedAt.</param>
    /// <param name="logPrefix">Tiền tố dòng nhật ký.</param>
    /// <param name="log">Bộ ghi nhật ký của người gọi (cùng giao dịch).</param>
    /// <param name="events">Bộ phát sự kiện H3.</param>
    /// <param name="batchId">Lô, hoặc null.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public static async Task ApplyStatusAsync(Room room, EHousekeepingStatus newStatus, DateTime updatedAt, string logPrefix, ILogService log, IEventPublisher events, int? batchId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(room);
        var oldStatus = room.HousekeepingStatus;
        if (oldStatus == newStatus)
            return;
        room.HousekeepingStatus = newStatus;
        room.HousekeepingUpdatedAt = updatedAt;
        await log.AddLogAsync("Housekeeping", room.Id, HousekeepingRules.StatusLogLine(logPrefix, room.Code, oldStatus, newStatus));
        await events.PublishAsync(new HousekeepingStatusChangedEvent(room.HotelId, room.Id, oldStatus, newStatus, updatedAt, logPrefix, batchId), ct);
    }
}
