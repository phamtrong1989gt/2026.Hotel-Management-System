using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-27 (hoàn tác Check-out — K67, F-05-03 R-05-03-26, -11, -12, -36; A-146, thay chỗ cắm decisions #8 của Buồng phòng): trả <c>HousekeepingStatus</c> của phòng về <c>PrevHousekeepingStatus</c> mang trong sự kiện,
/// ĐỒNG BỘ trong giao dịch TX-04 biến thể hoàn tác của MOD-06 (H3 — <see cref="IEventPublisher"/>; TX-04 đã khoá X hàng Room trước). Luật thuần <see cref="HousekeepingAutoRules.ShouldRestoreOnUndoCheckout"/>.
/// Không quyền, không hành động nhật ký quy trình (R-05-03-36) — vẫn ghi dòng đổi giá trị. Không mở giao dịch riêng, không nuốt lỗi: phòng không có / khác khách sạn ⇒ <see cref="EventRejectedException"/> ⇒ hoàn tác rollback (R-05-03-26).
/// </summary>
public sealed class HousekeepingCheckOutUndoneHandler : IEventHandler<ReservationRoomCheckOutUndoneEvent>
{
    private readonly IRoomRepository _rooms;
    private readonly ILogService _logService;
    private readonly IEventPublisher _events;
    private readonly ILogger<HousekeepingCheckOutUndoneHandler> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bên nhận. Tham số: repository phòng (có phạm vi, cùng DbContext với giao dịch của nơi phát); nhật ký; bộ phát sự kiện (EV-16); log kỹ thuật. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="logService">Nhật ký nghiệp vụ.</param>
    /// <param name="events">Bộ phát sự kiện.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public HousekeepingCheckOutUndoneHandler(IRoomRepository rooms, ILogService logService, IEventPublisher events, ILogger<HousekeepingCheckOutUndoneHandler> logger)
    {
        _rooms = rooms;
        _logService = logService;
        _events = events;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: xử lý EV-27. Tham số: <paramref name="event"/> — sự kiện hoàn tác Check-out; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất khi đã lưu (chưa commit — nơi phát commit).
    /// Tác dụng phụ: khi trả trạng thái — sửa hai cột buồng phòng (mốc = giờ rời thực của sự kiện, R-05-03-12), một dòng nhật ký «Hoàn tác Check-out: phòng …: HousekeepingStatus: cũ → mới», EV-16, <c>SaveChanges</c>.
    /// </summary>
    /// <remarks>[Rule] R-05-03-26: chưa ai cập nhật sau lúc ghi Check-out (mốc trống hoặc ≤ <c>CheckedOutAt</c>; sự kiện cũ dùng <c>ActualCheckOutTime</c>) ∧ <c>PrevHousekeepingStatus</c> có và khác hiện tại ⇒ trả về; ngược lại không ghi, không EV-16, vẫn thành công.
    /// Sự kiện không mang giờ rời thực (dữ liệu cũ) ⇒ không so được mốc ⇒ KHÔNG trả [AI-PROPOSED].</remarks>
    /// <param name="event">Sự kiện EV-27.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public async Task HandleAsync(ReservationRoomCheckOutUndoneEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var room = await LoadRoomAsync(@event.HotelId, @event.RoomId, ct);
        if ((@event.CheckedOutAt ?? @event.ActualCheckOutTime) is not { } stamp
            || !HousekeepingAutoRules.ShouldRestoreOnUndoCheckout(room.HousekeepingStatus, room.HousekeepingUpdatedAt, @event.PrevHousekeepingStatus, stamp))
            return;

        await HousekeepingStatusWriter.ApplyStatusAsync(room, @event.PrevHousekeepingStatus!.Value, stamp, HousekeepingAutoRules.SourceUndoCheckout, _logService, _events, null, ct);
        _rooms.Update(room);
        await _rooms.SaveChangesAsync(ct);
    }

    /// <summary>Nạp phòng THEO DÕI qua repository có phạm vi (khác khách sạn của request ⇒ 403); không có / lệch khách sạn phong bì ⇒ từ chối HANDLER_FAILED.</summary>
    private async Task<Room> LoadRoomAsync(int hotelId, int roomId, CancellationToken ct)
    {
        var room = roomId > 0 ? await _rooms.GetByIdAsync(roomId, asNoTracking: false, cancellationToken: ct) : null;
        if (room is null || room.HotelId != hotelId)
        {
            _logger.LogWarning("Buồng phòng từ chối EV-27: {RejectionCode}", HousekeepingRules.CodeHandlerFailed);
            throw new EventRejectedException(HousekeepingRules.CodeHandlerFailed, HousekeepingAutoRules.MsgHandlerFailed);
        }
        return room;
    }
}
