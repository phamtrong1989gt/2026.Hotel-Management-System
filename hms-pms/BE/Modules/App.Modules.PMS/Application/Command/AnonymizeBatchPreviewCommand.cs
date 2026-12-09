namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Một lần quét của «Lập danh sách» ẩn danh hoá theo lô (F-03-05 R-03-05-29/31): 50 khách sau <see cref="AfterId"/>, không quá <see cref="SnapshotMaxId"/>.
/// </summary>
public class AnonymizeBatchPreviewCommand
{
    /// <summary>Khách sạn lệnh mang — CHỈ đối chiếu (khác ⇒ 403).</summary>
    public int? HotelId { get; set; }

    /// <summary>«Tạo trước ngày» — bắt buộc, không sau hôm nay UTC+7; lấy khách <c>CreatedDate</c> &lt; ngày này.</summary>
    public DateTime? CreatedBefore { get; set; }

    /// <summary>Id khách cuối của lần quét trước (trống = bắt đầu).</summary>
    public int? AfterId { get; set; }

    /// <summary>Id lớn nhất chốt ở lần quét đầu (khách tạo sau không tính — R-03-05-31); trống = máy chủ chốt.</summary>
    public int? SnapshotMaxId { get; set; }
}
