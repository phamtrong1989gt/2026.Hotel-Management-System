namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một ghi chú nâng cao theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3) và cảnh báo ngừng sử dụng (M4) (R-01-05-8, R-01-05-9, R-01-05-11, DC-12).
/// Hiện có MỘT bảng: <c>RoomAdvancedNote</c> (<c>AdvancedNoteId</c>, mỗi hàng nối = một phòng gắn nhãn); thêm bảng tham chiếu khác về sau không đổi giao diện.
/// </summary>
public class AdvancedNoteReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>RoomAdvancedNote</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó đang trỏ tới ghi chú nâng cao.</summary>
    public int Count { get; set; }
}
