namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng giao dịch hiệu lực ở thân phiếu (R-08-07-8): ngày hệ thống, dịch vụ, số lượng, giá, chiết khấu, phí, thuế, thành tiền (giữ dấu của <c>Total</c>) kèm dòng sản phẩm của giao dịch bán sản phẩm.</summary>
public class FolioReceiptLineDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày hệ thống của giao dịch.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Tên dịch vụ (snapshot).</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Tổng chiết khấu.</summary>
    public decimal TotalDiscount { get; set; }

    /// <summary>Tổng phí dịch vụ.</summary>
    public decimal TotalService { get; set; }

    /// <summary>Tổng thuế.</summary>
    public decimal TotalTax { get; set; }

    /// <summary>Thành tiền (giữ dấu: thanh toán, đặt cọc âm; hoàn tiền dương).</summary>
    public decimal Total { get; set; }

    /// <summary>Dòng sản phẩm thụt vào dưới dòng cha (giao dịch bán theo sản phẩm). // R88-OK: dòng sản phẩm của MỘT giao dịch (vài dòng), tính để in.</summary>
    public List<FolioReceiptItemDTO> Items { get; set; } = [];
}
