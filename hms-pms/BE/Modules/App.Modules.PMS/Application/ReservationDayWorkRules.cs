using System.Linq.Expressions;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Điều kiện «việc phải xử lý trong ngày» của đơn — MỘT định nghĩa cho kiểm Đóng ngày (NA-02, NA-03, NA-04 — cả khách sạn) và danh sách «Việc hôm nay» của một đơn (F-06-01 R-06-01-30).
/// Đổi điều kiện ở đây thì cả hai nơi đổi theo. Biểu thức dịch được sang SQL (kiểm Đóng ngày) và chạy được trên danh sách đã nạp (một đơn). Hàm thuần, không tác dụng phụ.
/// </summary>
public static class ReservationDayWorkRules
{
    /// <summary>NA-02: phòng đang ở có ngày trả KHÔNG sau ngày <paramref name="businessDate"/> (kể cả thuê giờ).</summary>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <returns>Điều kiện trên phòng-đơn.</returns>
    public static Expression<Func<ReservationRoom, bool>> DueCheckout(DateTime businessDate)
    {
        var dayAfter = businessDate.Date.AddDays(1);
        return x => x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < dayAfter;
    }

    /// <summary>NA-03: phòng Booked có ngày nhận KHÔNG sau ngày <paramref name="businessDate"/>.</summary>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <returns>Điều kiện trên phòng-đơn.</returns>
    public static Expression<Func<ReservationRoom, bool>> NotArrived(DateTime businessDate)
    {
        var dayAfter = businessDate.Date.AddDays(1);
        return x => x.Status == EReservationRoomStatus.Booked && x.CheckInTime < dayAfter;
    }

    /// <summary>NA-04 (phần của đơn): đơn tạm giữ có hạn giữ đã qua so với giờ nghiệp vụ. Người gọi còn phải kiểm đơn có phòng Booked.</summary>
    /// <param name="businessNow">Giờ nghiệp vụ (<see cref="ReservationActualTimeRules.BusinessNow"/>).</param>
    /// <returns>Điều kiện trên đơn.</returns>
    public static Expression<Func<Reservation, bool>> HoldExpired(DateTime businessNow)
        => x => x.IsHold && x.HoldUntil != null && x.HoldUntil < businessNow;

    /// <summary>
    /// Việc của một phòng ĐẾN HẠN TRẢ (đã thoả <see cref="DueCheckout"/>): quá ngày trả hay đúng ngày trả.
    /// </summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <returns>Loại việc.</returns>
    public static EReservationTodayWork CheckoutWork(ReservationRoom room, DateTime businessDate)
        => room.CheckOutTime < businessDate.Date ? EReservationTodayWork.Overdue : EReservationTodayWork.CheckOut;

    /// <summary>
    /// Việc của một phòng CHƯA ĐẾN (đã thoả <see cref="NotArrived"/>) — chỉ BƯỚC KẾ TIẾP: quá ngày nhận ⇒ khách không đến; đúng ngày ⇒ xếp phòng → nhập khách → Check-in. Loại phòng không lưu trú không đòi khách.
    /// </summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <param name="needsGuest">Phòng còn thiếu khách (không khách nào đang ở và loại phòng có lưu trú).</param>
    /// <returns>Loại việc.</returns>
    public static EReservationTodayWork ArrivalWork(ReservationRoom room, DateTime businessDate, bool needsGuest)
    {
        if (room.CheckInTime < businessDate.Date)
            return EReservationTodayWork.NotArrived;
        if (room.RoomId is null)
            return EReservationTodayWork.Assign;
        return needsGuest ? EReservationTodayWork.GuestArriving : EReservationTodayWork.CheckIn;
    }

    /// <summary>Việc còn thì Đóng ngày bị CHẶN (NA-02, NA-03, NA-06, NA-07, NA-19); ba việc còn lại chỉ nên làm (chưa nhập khách; NA-04, NA-05, NA-31 mức Cảnh báo).</summary>
    /// <param name="kind">Loại việc.</param>
    /// <returns>true khi chặn Đóng ngày.</returns>
    public static bool BlocksDayClose(EReservationTodayWork kind) => kind is not (EReservationTodayWork.GuestStaying or EReservationTodayWork.HoldExpired or EReservationTodayWork.Declaration);
}
