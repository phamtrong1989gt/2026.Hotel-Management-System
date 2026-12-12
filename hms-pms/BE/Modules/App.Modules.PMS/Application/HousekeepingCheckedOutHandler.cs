using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-08 (Check-out — K66 nguồn 1, F-05-03 R-05-03-24, -30): đặt phòng của phòng-đơn vừa Check-out về Dirty, ĐỒNG BỘ trong giao dịch TX-04 của MOD-06 (H3 — <see cref="IEventPublisher"/>; TX-04 đã khoá hàng Room trước).
/// Không quyền, không hành động nhật ký quy trình (R-05-03-36) — vẫn ghi dòng đổi giá trị. Không mở giao dịch riêng, không nuốt lỗi: phòng không có / khác khách sạn ⇒ <see cref="EventRejectedException"/> ⇒ Check-out rollback (R-05-03-2).
/// </summary>
public sealed class HousekeepingCheckedOutHandler : IEventHandler<ReservationRoomCheckedOutEvent>
{
    private readonly IRoomRepository _rooms;
    private readonly ILogService _logService;
    private readonly IEventPublisher _events;
    private readonly ILogger<HousekeepingCheckedOutHandler> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bên nhận. Tham số: repository phòng (có phạm vi, cùng DbContext với giao dịch của nơi phát); nhật ký; bộ phát sự kiện (EV-16); log kỹ thuật. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="logService">Nhật ký nghiệp vụ.</param>
    /// <param name="events">Bộ phát sự kiện.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public HousekeepingCheckedOutHandler(IRoomRepository rooms, ILogService logService, IEventPublisher events, ILogger<HousekeepingCheckedOutHandler> logger)
    {
        _rooms = rooms;
        _logService = logService;
        _events = events;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: xử lý EV-08. Tham số: <paramref name="event"/> — sự kiện Check-out; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất khi đã lưu (chưa commit — nơi phát commit).
    /// Tác dụng phụ: khi cần đặt Dirty — sửa ba cột buồng phòng, một dòng nhật ký, EV-16, <c>SaveChanges</c>.
    /// </summary>
    /// <remarks>[Rule] HousekeepingUpdatedAt trống hoặc ≤ giờ máy lúc ghi Check-out ∧ chưa Dirty ⇒ Dirty, mốc = giờ đó (R-05-03-24); ngược lại không ghi, vẫn thành công.</remarks>
    /// <param name="event">Sự kiện EV-08.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public async Task HandleAsync(ReservationRoomCheckedOutEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var room = await LoadRoomAsync(@event.HotelId, @event.RoomId, ct);
        // So và đóng dấu trên CÙNG đồng hồ với cập nhật tay (giờ máy thật): giờ rời thực đi theo ngày hệ thống, có thể sớm hơn lần «Đã dọn» vừa đánh.
        var stamp = @event.CheckedOutAt ?? @event.ActualCheckOutTime;
        if (!HousekeepingAutoRules.ShouldDirtyOnCheckout(room.HousekeepingStatus, room.HousekeepingUpdatedAt, stamp))
            return;

        await HousekeepingStatusWriter.ApplyStatusAsync(room, EHousekeepingStatus.Dirty, stamp, HousekeepingAutoRules.SourceCheckout, _logService, _events, null, ct);
        _rooms.Update(room);
        await _rooms.SaveChangesAsync(ct);
    }

    /// <summary>Nạp phòng THEO DÕI qua repository có phạm vi (khác khách sạn của request ⇒ 403); không có / lệch khách sạn phong bì ⇒ từ chối HANDLER_FAILED.</summary>
    private async Task<Room> LoadRoomAsync(int hotelId, int roomId, CancellationToken ct)
    {
        var room = roomId > 0 ? await _rooms.GetByIdAsync(roomId, asNoTracking: false, cancellationToken: ct) : null;
        if (room is null || room.HotelId != hotelId)
        {
            _logger.LogWarning("Buồng phòng từ chối EV-08: {RejectionCode}", HousekeepingRules.CodeHandlerFailed);
            throw new EventRejectedException(HousekeepingRules.CodeHandlerFailed, HousekeepingAutoRules.MsgHandlerFailed);
        }
        return room;
    }
}
