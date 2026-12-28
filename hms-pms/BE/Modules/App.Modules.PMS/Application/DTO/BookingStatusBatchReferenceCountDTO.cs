namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-04-22). Chỉ gồm dòng ĐANG Sử dụng có số đếm &gt; 0
/// (dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo). Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (decisions #5).
/// </summary>
public class BookingStatusBatchReferenceCountDTO
{
    /// <summary>Id nguồn đặt phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã nguồn đặt phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nguồn đặt phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Số đơn đặt phòng đang trỏ tới nguồn này (&gt; 0).</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đặt phòng đang mở (Booked / In-house); 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}
