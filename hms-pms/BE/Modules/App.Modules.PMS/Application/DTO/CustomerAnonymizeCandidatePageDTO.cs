namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lần quét của «Lập danh sách» lô ẩn danh hoá (R-03-05-31): «Đã quét a trên b khách, c khách đủ điều kiện».</summary>
public class CustomerAnonymizeCandidatePageDTO
{
    /// <summary>Id lớn nhất đã chốt ở lần quét đầu (gửi lại ở lần sau).</summary>
    public int SnapshotMaxId { get; set; }

    /// <summary>Id khách cuối của lần quét này (gửi làm <c>afterId</c> lần sau).</summary>
    public int LastId { get; set; }

    /// <summary>Số khách ĐÃ quét tới hết lần này (a).</summary>
    public int ScannedCount { get; set; }

    /// <summary>Tổng khách ứng viên (b).</summary>
    public int TotalCount { get; set; }

    /// <summary>true khi đã quét hết (a = b) — bật Chọn tất cả / Xác nhận.</summary>
    public bool IsFinished { get; set; }

    /// <summary>Khách đủ điều kiện của lần quét này.</summary>
    public List<CustomerAnonymizeCandidateDTO> Rows { get; set; } = [];
}
