namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Một dòng của lệnh lập phiếu nhập kho (F-12-03 R-12-03-3 / 5 / 20): sản phẩm + số lượng nhập theo đơn vị tính của sản phẩm. Hai trường khai kiểu «chưa chọn» (<c>?</c>) và KHÔNG <c>[Required]</c>:
/// dịch vụ tự kiểm để mỗi dòng sai nhận đúng MỘT câu nêu tên sản phẩm (R-12-03-3, R-12-03-5); số lượng nhận NGUYÊN giá trị client gửi, không làm tròn.
/// </summary>
public class StockReceiptLineItem
{
    /// <summary>Sản phẩm của dòng (cùng khách sạn, <c>UseWarehouse</c> và <c>Status</c> true); mỗi sản phẩm tối đa MỘT dòng (R-12-03-20).</summary>
    public int? ProductId { get; set; }

    /// <summary>Số lượng nhập (lớn hơn 0, tối đa 9.999.999,999, tối đa 3 chữ số thập phân — R-12-03-5).</summary>
    public decimal? Quantity { get; set; }
}
