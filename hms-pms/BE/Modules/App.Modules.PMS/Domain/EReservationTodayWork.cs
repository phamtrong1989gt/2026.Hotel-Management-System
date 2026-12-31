namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại «việc hôm nay» của một đơn (F-06-01 R-06-01-30). Giá trị là THỨ TỰ hiện trong danh sách (trừ <see cref="RoomMoney"/>); giao diện ánh xạ theo SỐ (<c>TODAY_WORK_KINDS</c> ở FE) — không đổi số đã có, việc mới lấy số mới.
/// </summary>
public enum EReservationTodayWork : byte
{
    /// <summary>Đang ở, đã quá ngày trả (NA-02).</summary>
    Overdue = 0,

    /// <summary>Đang ở, ngày trả là hôm nay (NA-02).</summary>
    CheckOut = 1,

    /// <summary>Đã quá ngày nhận mà khách chưa đến (NA-03).</summary>
    NotArrived = 2,

    /// <summary>Đang ở thuê ngày, chưa ghi tiền phòng đêm nay (NA-06).</summary>
    RoomCharge = 3,

    /// <summary>Khách đến hôm nay, phòng-đơn chưa xếp phòng (NA-03).</summary>
    Assign = 4,

    /// <summary>Khách đến hôm nay, đã xếp phòng nhưng chưa nhập khách (NA-03).</summary>
    GuestArriving = 5,

    /// <summary>Khách đến hôm nay, đã xếp phòng và có khách, chưa Check-in (NA-03).</summary>
    CheckIn = 6,

    /// <summary>Đang ở nhưng chưa nhập khách nào (không chặn Đóng ngày).</summary>
    GuestStaying = 7,

    /// <summary>Đơn tạm giữ đã quá hạn giữ (NA-04, mức Cảnh báo).</summary>
    HoldExpired = 8,

    /// <summary>Phòng đã trả / huỷ / No-show trong ngày mà bill chưa về 0: khách còn nợ, hoặc còn dư tiền của khách (NA-07, NA-19).</summary>
    Unsettled = 9,

    /// <summary>Chưa khai báo lưu trú xong: khách có hồ sơ chưa khai báo (NA-05 khi đã quá hạn), hoặc khách đã nhận phòng mà chưa có hồ sơ (NA-31). Không chặn Đóng ngày.</summary>
    Declaration = 10,

    /// <summary>Phòng phải trả, mọi bill đã về 0 mà tiền ĐÍNH phòng còn thiếu hoặc thu thừa (R-08-09-34, Reservation #148): Check-out vẫn chặn. Hiện NGAY SAU việc trả phòng, không theo số.</summary>
    RoomMoney = 11,
}
