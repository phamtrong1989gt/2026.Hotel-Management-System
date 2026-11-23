namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một loại phòng theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và g-note CHILD_ACTIVE của hộp sửa (R-02-04-11/12/13/20, DC-12).
/// Bảy bảng: <c>Room</c>, <c>ReservationRoom</c>, <c>RoomMoveHistory</c> (theo HÀNG: cột From HOẶC To), <c>TicketPriceForDay</c>, <c>TicketPriceForHour</c>, <c>TicketPriceEALCheckIn</c>, <c>NightAuditAvailability</c>; chỉ bảng có <see cref="Count"/> &gt; 0 mới có mặt.
/// </summary>
public class RoomTypeReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (một trong bảy bảng trên).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi của bảng đó đang trỏ tới loại phòng (mọi trạng thái) — cộng các bảng ra N của IN_USE.</summary>
    public int Count { get; set; }

    /// <summary>Số PHÒNG đang Sử dụng trong <see cref="Count"/> — CHỈ điền ở phần tử <c>Room</c> (các bảng khác luôn 0); &gt; 0 nghĩa là Ngừng sử dụng sẽ bị chặn CHILD_ACTIVE (R-02-04-11).</summary>
    public int ActiveCount { get; set; }
}
