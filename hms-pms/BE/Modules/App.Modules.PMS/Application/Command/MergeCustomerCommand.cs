namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh CMD-07 gộp hai hồ sơ khách (K72 — F-03-07 R-03-07-1…32) và nút «Kiểm tra điều kiện» (CheckMerge bỏ qua lý do / RequestId / mốc). Người dùng CHỌN hồ sơ giữ (R-03-07-5).
/// </summary>
public class MergeCustomerCommand
{
    /// <summary>Hồ sơ giữ.</summary>
    public int? KeepCustomerId { get; set; }

    /// <summary>Hồ sơ bị gộp.</summary>
    public int? MergedCustomerId { get; set; }

    /// <summary>Khách sạn lệnh mang — CHỈ đối chiếu (khác ⇒ 403, R-03-07-2).</summary>
    public int? HotelId { get; set; }

    /// <summary>Lý do 1–500 ký tự sau khi cắt (R-03-07-6).</summary>
    public string? Reason { get; set; }

    /// <summary>Mã ý định gộp (DC-08, R-03-07-27).</summary>
    public string? RequestId { get; set; }

    /// <summary><c>UpdatedDate</c> của hồ sơ giữ lúc mở hộp (R-03-07-12) — gửi lại NGUYÊN CHUỖI.</summary>
    public DateTime? ExpectedKeepUpdatedDate { get; set; }

    /// <summary><c>UpdatedDate</c> của hồ sơ bị gộp lúc mở hộp (R-03-07-12).</summary>
    public DateTime? ExpectedMergedUpdatedDate { get; set; }
}
