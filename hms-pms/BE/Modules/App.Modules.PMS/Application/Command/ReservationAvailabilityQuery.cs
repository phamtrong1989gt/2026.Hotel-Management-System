namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn Tồn theo loại phòng cho khoảng [ngày nhận, ngày trả) (VW-02 dạng loại phòng; R-06-02-7, R-06-03-15).</summary>
public class ReservationAvailabilityQuery
{
    /// <summary>Loại phòng; trống = mọi loại đang Sử dụng của khách sạn.</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Ngày nhận (phần ngày).</summary>
    public DateTime? From { get; set; }

    /// <summary>Ngày trả (phần ngày, nửa mở).</summary>
    public DateTime? To { get; set; }
}
