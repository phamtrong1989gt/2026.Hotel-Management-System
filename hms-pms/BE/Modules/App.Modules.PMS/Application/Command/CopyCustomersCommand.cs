namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sao chép hồ sơ khách từ khách sạn khác về khách sạn đang mở (K69 — F-03-08 R-03-08-1…26) và «Xem trước» (PreviewCopy bỏ qua <see cref="ForceCreateIds"/> / <see cref="RequestId"/>).
/// </summary>
public class CopyCustomersCommand
{
    /// <summary>Khách sạn ĐÍCH lệnh mang — CHỈ đối chiếu với khách sạn của vai trò (khác ⇒ 403, CONTEXT_MISMATCH).</summary>
    public int? HotelId { get; set; }

    /// <summary>Khách sạn nguồn (khác đích, đang Sử dụng — R-03-08-4).</summary>
    public int? SourceHotelId { get; set; }

    /// <summary>Khách nguồn đã chọn (tối đa CF-11 của đích — R-03-08-6).</summary>
    public List<int> CustomerIds { get; set; } = [];

    /// <summary>Dòng Cảnh báo trùng người dùng chọn «Vẫn tạo» (R-03-08-12); mặc định Bỏ qua.</summary>
    public List<int> ForceCreateIds { get; set; } = [];

    /// <summary>Mã ý định sao chép (DC-08, R-03-08-14).</summary>
    public string? RequestId { get; set; }
}
