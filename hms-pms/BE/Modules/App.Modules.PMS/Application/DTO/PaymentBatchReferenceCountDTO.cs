namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-07-23). Chỉ gồm dòng ĐANG Sử dụng có số đếm &gt; 0
/// (dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo). Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (module.yaml notes.referenceCountBatch).
/// </summary>
public class PaymentBatchReferenceCountDTO
{
    /// <summary>Id hình thức thanh toán.</summary>
    public int Id { get; set; }

    /// <summary>Mã hình thức thanh toán.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hình thức thanh toán.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Số đơn đặt phòng đang trỏ tới hình thức này (&gt; 0).</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đặt phòng đang mở (Booked / In-house); 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}
