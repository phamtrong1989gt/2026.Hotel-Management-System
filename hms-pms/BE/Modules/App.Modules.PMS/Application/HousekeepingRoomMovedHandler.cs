using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-04 (Đổi phòng — K66 nguồn 2, F-05-03 R-05-03-25, -30): đặt phòng CŨ về Dirty (kể cả DoNotDisturb), phòng mới không đổi, ĐỒNG BỘ trong giao dịch TX-02 của MOD-06 (TX-02 đã khoá hai hàng Room theo Id tăng dần).
/// Chạy lặp lại được (phòng cũ đã Dirty ⇒ không ghi thêm). Không mở giao dịch riêng, không nuốt lỗi: phòng không có / khác khách sạn ⇒ <see cref="EventRejectedException"/> ⇒ Đổi phòng rollback.
/// </summary>
public sealed class HousekeepingRoomMovedHandler : IEventHandler<ReservationRoomMovedEvent>
{
    private readonly IRoomRepository _rooms;
    private readonly ILogService _logService;
    private readonly IEventPublisher _events;
    private readonly ILogger<HousekeepingRoomMovedHandler> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bên nhận. Tham số: repository phòng (có phạm vi); nhật ký; bộ phát sự kiện (EV-16); log kỹ thuật. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="logService">Nhật ký nghiệp vụ.</param>
    /// <param name="events">Bộ phát sự kiện.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public HousekeepingRoomMovedHandler(IRoomRepository rooms, ILogService logService, IEventPublisher events, ILogger<HousekeepingRoomMovedHandler> logger)
    {
        _rooms = rooms;
        _logService = logService;
        _events = events;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: xử lý EV-04. Tham số: <paramref name="event"/> — sự kiện Đổi phòng; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất khi đã lưu (chưa commit).
    /// Tác dụng phụ: phòng cũ chưa Dirty ⇒ Dirty + mốc giờ máy chủ (R-05-03-12), một dòng nhật ký, EV-16, <c>SaveChanges</c>.
    /// </summary>
    /// <param name="event">Sự kiện EV-04.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public async Task HandleAsync(ReservationRoomMovedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var room = @event.FromRoomId > 0 ? await _rooms.GetByIdAsync(@event.FromRoomId, asNoTracking: false, cancellationToken: ct) : null;
        if (room is null || room.HotelId != @event.HotelId)
        {
            _logger.LogWarning("Buồng phòng từ chối EV-04: {RejectionCode}", HousekeepingRules.CodeHandlerFailed);
            throw new EventRejectedException(HousekeepingRules.CodeHandlerFailed, HousekeepingAutoRules.MsgHandlerFailed);
        }
        if (!HousekeepingAutoRules.ShouldDirtyOnMove(room.HousekeepingStatus))
            return;

        await HousekeepingStatusWriter.ApplyStatusAsync(room, EHousekeepingStatus.Dirty, AppClock.Now, HousekeepingAutoRules.SourceMove, _logService, _events, null, ct);
        _rooms.Update(room);
        await _rooms.SaveChangesAsync(ct);
    }
}
