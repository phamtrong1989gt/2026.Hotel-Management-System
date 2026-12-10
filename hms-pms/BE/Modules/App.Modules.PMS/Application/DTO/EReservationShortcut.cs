namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Lối tắt nghiệp vụ của danh sách đơn (dev chốt 2026-12-03, decisions #94.2 — hàng chip của lõi): số đếm ở MÁY CHỦ theo NGÀY HỆ THỐNG của khách sạn; lọc nhiều lối tắt cùng lúc = HOẶC.
/// Giá trị cố định (FE và test so số) — chỉ THÊM ở cuối.
/// </summary>
public enum EReservationShortcut
{
    /// <summary>Có phòng-đơn Booked nhận trong ngày hệ thống.</summary>
    ArrivalToday = 1,

    /// <summary>Có phòng-đơn Checkin trả trong ngày hệ thống.</summary>
    DepartureToday = 2,

    /// <summary>Có phòng-đơn Checkin (đang ở).</summary>
    InHouse = 3,

    /// <summary>Tạm giữ quá hạn (R-06-01-10): IsHold, HoldUntil không sau giờ hiện tại, còn phòng-đơn Booked.</summary>
    OverdueHold = 4,

    /// <summary>Còn nợ: «Còn lại» của danh sách &gt; 0 (tiền phòng dự kiến + dịch vụ − đã thu − công nợ đối tác — decisions #94.5; CÙNG định nghĩa cột).</summary>
    Owing = 5,

    /// <summary>Chưa xếp hôm nay (dev chốt 2026-12-10, decisions #130): có phòng-đơn Booked CHƯA gán phòng (<c>RoomId</c> null) nhận trong NGÀY HỆ THỐNG — cùng ngày với <see cref="ArrivalToday"/>; MỘT vị từ cho cả lọc và đếm.</summary>
    Unassigned = 6,
}
