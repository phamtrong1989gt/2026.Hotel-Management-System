namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dữ liệu hộp xem phiếu (GET GetById; F-12-03 R-12-03-30): mọi trường của <see cref="StockReceiptDTO"/> + các dòng theo thứ tự dòng sổ (<c>Id</c> tăng) + ngày hệ thống.
/// [Deviation] R88 v2 muốn GetById của cha KHÔNG mang danh sách con; hợp đồng đã duyệt (<c>.local/stock-receipt/contract.md</c>) mang dòng ở đây vì mỗi phiếu ≤ 200 dòng, đọc MỘT lần cùng tồn hiện tại.
/// </summary>
public class StockReceiptDetailDTO : StockReceiptDTO
{
    /// <summary>Các dòng của phiếu (mỗi sản phẩm một dòng).</summary>
    public List<StockReceiptLineDTO> Lines { get; set; } = [];

    /// <summary>Ngày hệ thống của khách sạn (VW-01); trống khi chưa có dòng <c>TimeSystem</c>.</summary>
    public DateTime? SystemDate { get; set; }
}
