namespace App.Modules.PMS.Application.DTO;

/// <summary>Số tham chiếu của MỘT dòng đã chọn (chỉ dòng có tổng &gt; 0) cho hộp đếm-trước của «Xoá hàng loạt» (<c>CountReferencesBatch</c>).</summary>
public class PartnerBatchReferenceCountDTO
{
    /// <summary>Id đối tác.</summary>
    public int Id { get; set; }

    /// <summary>Mã đối tác.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi đang tham chiếu.</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đặt phòng đang mở (Booked / In-house); 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}
