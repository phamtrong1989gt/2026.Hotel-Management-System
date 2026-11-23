namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả Xem trước (POST PreviewRange) hoặc Tạo (POST CreateRange) theo dải: toàn bộ dòng (≤ 1000; FE phân trang 100 dòng — R-02-05-24) và số đếm theo kết quả. Xem trước: <see cref="CanCreate"/> = không có dòng Chặn và có ít nhất một dòng Hợp lệ.
/// </summary>
public class RoomRangeResultDTO
{
    /// <summary>Các dòng theo thứ tự của dải.</summary>
    public List<RoomRangeItemDTO> Items { get; set; } = [];

    /// <summary>Số dòng Hợp lệ (xem trước) / Đã tạo (sau Tạo).</summary>
    public int ValidCount { get; set; }

    /// <summary>Số dòng Bỏ qua.</summary>
    public int SkippedCount { get; set; }

    /// <summary>Số dòng Chặn (xem trước) / Lỗi (sau Tạo).</summary>
    public int BlockedCount { get; set; }

    /// <summary>Xem trước: được phép bấm Tạo (không dòng Chặn, có dòng Hợp lệ). Sau Tạo: luôn <c>false</c>.</summary>
    public bool CanCreate { get; set; }
}
