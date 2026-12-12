using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-27 — Check-out của phòng-đơn vừa được HOÀN TÁC (F-06-14 R-06-14-15, -16): phòng, ngày hệ thống, lý do, trạng thái buồng phòng TRƯỚC Check-out
/// (<c>ReservationRoom.PrevHousekeepingStatus</c>, A-81) và giờ rời thực của lần Check-out vừa bị hoàn tác (giá trị trước khi xoá). Phát trong TX-04, trước commit.
/// MOD-05 nhận ĐỒNG BỘ (K67 — <c>HousekeepingAutoRules.ShouldRestoreOnUndoCheckout</c>; bên nhận do chuỗi #30 nối, A-127 mục 4); bên nhận ném <see cref="EventRejectedException"/> ⇒ hoàn tác rollback.
/// MOD-07 phục hồi hồ sơ khai báo (không đồng bộ). Không dữ liệu cá nhân của khách (R-06-14-18).
/// </summary>
public sealed record ReservationRoomCheckOutUndoneEvent(int HotelId, int ReservationId, int ReservationRoomId, int RoomId, DateTime SystemDate, DateTime? ActualCheckOutTime,
    EHousekeepingStatus? PrevHousekeepingStatus, string Reason, string RequestId)
{
    /// <summary>Giờ máy THẬT lúc ghi lần Check-out vừa bị hoàn tác (R-05-03-26); trống ⇒ dùng <see cref="ActualCheckOutTime"/>.</summary>
    public DateTime? CheckedOutAt { get; init; }
}
