namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh ẩn danh hoá MỘT khách (K71 — F-03-05 R-03-05-1…21) và nút «Kiểm tra điều kiện» (CheckAnonymize bỏ qua <see cref="Reason"/> / <see cref="RequestId"/>).
/// </summary>
public class AnonymizeCustomerCommand
{
    /// <summary>Khách cần ẩn danh hoá (cùng khách sạn của vai trò).</summary>
    public int? CustomerId { get; set; }

    /// <summary>Khách sạn lệnh mang — CHỈ đối chiếu với khách sạn của vai trò (khác ⇒ 403, R-03-05-26).</summary>
    public int? HotelId { get; set; }

    /// <summary>Lý do 1–500 ký tự sau khi cắt; chỉ vào nhật ký, KHÔNG lưu ở Customer (R-03-05-3).</summary>
    public string? Reason { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64 — DC-08), sinh một lần khi mở hộp.</summary>
    public string? RequestId { get; set; }
}
