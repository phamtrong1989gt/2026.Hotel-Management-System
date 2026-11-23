namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-05-23). Chỉ gồm dòng ĐANG Sử dụng có số đếm &gt; 0
/// (dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo). Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (api.yaml dtoVariants).
/// </summary>
public class AdvancedNoteBatchReferenceCountDTO
{
    /// <summary>Id ghi chú nâng cao.</summary>
    public int Id { get; set; }

    /// <summary>Mã ghi chú nâng cao.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên ghi chú nâng cao.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Số hàng nối <c>RoomAdvancedNote</c> đang trỏ tới ghi chú này (&gt; 0).</summary>
    public int Count { get; set; }
}
