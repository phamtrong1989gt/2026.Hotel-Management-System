namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một nguồn đặt phòng theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3) và cảnh báo ngừng sử dụng (M4) (R-01-04-8, R-01-04-9, R-01-04-11, DC-12).
/// Hiện có MỘT bảng: <c>Reservation</c> (<c>BookingStatusId</c>, hàng NULL không tính); thêm bảng tham chiếu khác về sau không đổi giao diện.
/// </summary>
public class BookingStatusReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Reservation</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó đang trỏ tới nguồn đặt phòng.</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đặt phòng đang mở (Booked / In-house); 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}
