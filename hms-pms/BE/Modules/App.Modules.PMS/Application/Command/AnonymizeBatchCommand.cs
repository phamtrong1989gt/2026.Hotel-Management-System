namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh ẩn danh hoá theo lô — thao tác con của K71 (F-03-05 R-03-05-32…35): một <see cref="RequestId"/> cho cả lệnh; máy chủ tự chia lô CF-10.
/// </summary>
public class AnonymizeBatchCommand
{
    /// <summary>Khách sạn lệnh mang — CHỈ đối chiếu (khác ⇒ 403, R-03-05-34).</summary>
    public int? HotelId { get; set; }

    /// <summary>Khách đã chọn (thuộc khách sạn của vai trò).</summary>
    public List<int> CustomerIds { get; set; } = [];

    /// <summary>Lý do 1–500 ký tự (R-03-05-3).</summary>
    public string? Reason { get; set; }

    /// <summary>Mã ý định của cả lệnh (≤ 58, không «#» — lô k mang «RequestId#k»).</summary>
    public string? RequestId { get; set; }
}
