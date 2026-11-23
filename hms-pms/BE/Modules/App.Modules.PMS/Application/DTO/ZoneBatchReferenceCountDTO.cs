namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-02-13). Chỉ gồm dòng ĐANG Sử dụng có tổng tham chiếu &gt; 0
/// (dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo). Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (module.yaml notes.referenceCountBatch).
/// </summary>
public class ZoneBatchReferenceCountDTO
{
    /// <summary>Id khu vực.</summary>
    public int Id { get; set; }

    /// <summary>Mã khu vực.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khu vực.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số tầng + phòng (mọi trạng thái) đang trỏ tới khu vực này (&gt; 0).</summary>
    public int Count { get; set; }

    /// <summary>Số tầng + phòng đang Sử dụng trong <see cref="Count"/> — &gt; 0 ⇒ dòng này sẽ bị BatchDeactivate chặn (CHILD_ACTIVE) dù đã xác nhận. DTO vẫn trả dòng này (mọi dòng đang Sử dụng có <see cref="Count"/> &gt; 0); hộp M6 tính cả dòng này vào tổng và nêu «sẽ bị chặn» ở dòng đó, máy chủ chặn ở bảng kết quả hàng loạt (điều phối chốt 2026-11-22, thống nhất với RoomType / ServiceType).</summary>
    public int ActiveCount { get; set; }
}
