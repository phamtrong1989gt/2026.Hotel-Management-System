namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một kho theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và thông báo chặn «kho xuất của dịch vụ» trong hộp sửa (R-02-16-11/12/14, DC-12; UI-02-16-3/4).
/// Năm bảng: <c>Service</c> (<c>Service.WarehouseId</c>), <c>TransactionItem</c>, <c>StockMovement</c>, <c>StockCount</c> (cột <c>WarehouseId</c>) và <c>StockTransfer</c> (<c>FromWarehouseId</c> HOẶC <c>ToWarehouseId</c>), đếm TRONG khách sạn của vai trò;
/// chỉ bảng có <see cref="Count"/> &gt; 0 mới có mặt. Hình dạng [AI-PROPOSED] (decisions.md #17).
/// </summary>
public class WarehouseReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Service</c>, <c>TransactionItem</c>, <c>StockMovement</c>, <c>StockCount</c> hoặc <c>StockTransfer</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi của bảng đó đang trỏ tới kho (mọi trạng thái; <c>StockTransfer</c> đếm theo HÀNG) — cộng các bảng ra N của IN_USE.</summary>
    public int Count { get; set; }

    /// <summary>Riêng dòng <c>Service</c>: số dịch vụ ĐANG Sử dụng dùng kho làm kho xuất (&gt; 0 nghĩa là Ngừng sử dụng bị chặn USED_BY_ACTIVE_SERVICE — R-02-16-11b); bảng khác luôn 0.</summary>
    public int ActiveCount { get; set; }

    /// <summary>Riêng dòng <c>Service</c>: tối đa 10 mã dịch vụ đang Sử dụng dùng kho làm kho xuất, sắp theo mã tăng dần — giao diện nêu dạng nhãn, KHÔNG liên kết (UI-02-16-3); bảng khác rỗng.</summary>
    public List<string> ActiveCodes { get; set; } = [];
}
