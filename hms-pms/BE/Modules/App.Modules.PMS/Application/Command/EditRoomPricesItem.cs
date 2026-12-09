using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một phòng-đơn của lệnh sửa giá theo đêm (<see cref="EditRoomPricesCommand"/>) — kèm dấu chống ghi đè R-06-04-7 / A-146.</summary>
public class EditRoomPricesItem
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc (lệch ⇒ ERR-STATE; bắt buộc khi Lưu).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Dấu phiên bản: <c>UpdatedDate</c> của phòng-đơn lúc nạp lưới (trống nếu chưa sửa lần nào; lệch ⇒ ERR-STATE).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Các đêm đổi giá của phòng-đơn (không trùng ngày).</summary>
    public List<EditRoomPricesNight> Nights { get; set; } = [];
}
