namespace App.Modules.PMS.Application.Command;

/// <summary>
/// «Thử lại dòng lỗi» của lô ẩn danh hoá (F-03-05 R-03-05-33): chỉ chạy lại dòng Lỗi của các lô thuộc <see cref="BatchRequestId"/>, cập nhật CHÍNH lô đó.
/// </summary>
public class RetryAnonymizeBatchCommand
{
    /// <summary>Khách sạn lệnh mang — CHỈ đối chiếu (khác ⇒ 403).</summary>
    public int? HotelId { get; set; }

    /// <summary>Mã yêu cầu GỐC của lệnh lô.</summary>
    public string? BatchRequestId { get; set; }

    /// <summary>Lý do 1–500 ký tự (nhập lại — không lưu ở Customer / BatchOperation) [AI-PROPOSED].</summary>
    public string? Reason { get; set; }
}
