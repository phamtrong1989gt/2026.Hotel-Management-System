namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-04-12). Chỉ gồm dòng ĐANG Sử dụng có tổng tham chiếu &gt; 0
/// (dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo). Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (module.yaml notes.referenceCountBatch).
/// </summary>
public class RoomTypeBatchReferenceCountDTO
{
    /// <summary>Id loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi (7 bảng, RoomMoveHistory đếm theo hàng) đang trỏ tới loại phòng này (&gt; 0).</summary>
    public int Count { get; set; }

    /// <summary>Số PHÒNG đang Sử dụng trong <see cref="Count"/> — &gt; 0 ⇒ dòng này sẽ bị BatchDeactivate chặn (CHILD_ACTIVE) dù đã xác nhận; tổng ở hộp M6 vẫn tính cả dòng này và nêu số từng dòng (điều phối chốt 2026-11-22).</summary>
    public int ActiveRoomCount { get; set; }
}
