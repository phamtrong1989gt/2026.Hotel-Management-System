namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một loại khiếu nại theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3) và cảnh báo ngừng sử dụng (M4) (R-01-06-8, R-01-06-9, R-01-06-10, DC-12).
/// Hiện có MỘT bảng: <c>Complaint</c> (<c>ComplaintCategoryId</c>, int NOT NULL); thêm bảng tham chiếu khác về sau không đổi giao diện.
/// </summary>
public class ComplaintCategoryReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Complaint</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó đang trỏ tới loại khiếu nại.</summary>
    public int Count { get; set; }
}
