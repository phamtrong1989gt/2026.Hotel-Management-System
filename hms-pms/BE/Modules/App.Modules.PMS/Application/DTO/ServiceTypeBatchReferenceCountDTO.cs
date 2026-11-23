namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-09-17). Chỉ gồm dòng ĐANG Sử dụng có số đếm &gt; 0
/// (dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo). Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm.
/// </summary>
public class ServiceTypeBatchReferenceCountDTO
{
    /// <summary>Id loại dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Số dịch vụ đang trỏ tới loại này (mọi dịch vụ, &gt; 0).</summary>
    public int Count { get; set; }

    /// <summary>Số dịch vụ ĐANG Sử dụng trong <see cref="Count"/> — &gt; 0 ⇒ dòng này sẽ bị chặn HAS_ACTIVE_CHILD khi ngừng sử dụng (R-02-09-16); giao diện ghi «sẽ bị chặn».</summary>
    public int ActiveCount { get; set; }
}
