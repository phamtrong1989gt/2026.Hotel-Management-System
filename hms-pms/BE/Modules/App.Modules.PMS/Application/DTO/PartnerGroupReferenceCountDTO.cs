namespace App.Modules.PMS.Application.DTO;

/// <summary>Số bản ghi đang tham chiếu MỘT nhóm đối tác ở MỘT bảng (R-03-01-13, DC-12) — hộp xoá G3 cộng các dòng ra tổng N cho «Không thể xoá vì đã có N bản ghi khác sử dụng».</summary>
public class PartnerGroupReferenceCountDTO
{
    /// <summary>Tên bảng tham chiếu (Partner · Reservation · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số dòng tham chiếu (mọi trạng thái).</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đặt phòng đang mở (Booked / In-house); 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}
