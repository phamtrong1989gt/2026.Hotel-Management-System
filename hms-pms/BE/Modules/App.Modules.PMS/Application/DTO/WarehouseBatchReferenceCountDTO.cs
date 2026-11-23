namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu theo TỪNG DÒNG đã chọn (POST CountReferencesBatch) — nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-16-12). Chỉ gồm dòng ĐANG Sử dụng thoả MỘT trong: có tham chiếu (<see cref="Count"/> &gt; 0), là Kho chính (<see cref="IsMain"/>),
/// hoặc có dịch vụ đang Sử dụng dùng làm kho xuất (<see cref="ActiveCount"/> &gt; 0 — luôn kéo theo <see cref="Count"/> &gt; 0). Dòng đã Ngừng sử dụng bị bỏ qua khi ngừng nên không cần cảnh báo. Hình dạng [AI-PROPOSED] (decisions.md #17).
/// </summary>
public class WarehouseBatchReferenceCountDTO
{
    /// <summary>Id kho.</summary>
    public int Id { get; set; }

    /// <summary>Mã kho.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi (năm bảng, mọi trạng thái) đang trỏ tới kho này; có thể 0 khi dòng có mặt chỉ vì là Kho chính.</summary>
    public int Count { get; set; }

    /// <summary>Số dịch vụ ĐANG Sử dụng dùng kho làm kho xuất — &gt; 0 ⇒ dòng này sẽ bị BatchDeactivate chặn (USED_BY_ACTIVE_SERVICE) dù đã xác nhận; hộp M6 vẫn tính dòng vào tổng và nêu «sẽ bị chặn» (điều phối chốt 2026-11-22).</summary>
    public int ActiveCount { get; set; }

    /// <summary>true = Kho chính (<c>Code</c> <c>KHO_CHINH</c>, không phân biệt hoa thường) ⇒ dòng này sẽ bị BatchDeactivate chặn (MAIN_WAREHOUSE_NO_DEACTIVATE) dù đã xác nhận.</summary>
    public bool IsMain { get; set; }
}
