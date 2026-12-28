namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng ở bảng «Dịch vụ đã sử dụng» của Phiếu thanh toán (R-08-07-8): dòng doanh thu tiền dương, đã gộp các dòng điều chỉnh cùng trang; mọi số không âm.</summary>
public class FolioReceiptLineDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày hệ thống của giao dịch.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Tên dịch vụ (snapshot).</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Số lượng (đã trừ phần điều chỉnh trọn số lượng).</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Chiết khấu của dòng, gồm cả phần tiền được điều chỉnh giảm; 0 = không có.</summary>
    public decimal TotalDiscount { get; set; }

    /// <summary>Thành tiền sau chiết khấu, đã gồm phí phục vụ và thuế.</summary>
    public decimal Total { get; set; }

    /// <summary>Dòng sản phẩm thụt vào dưới dòng cha (giao dịch bán theo sản phẩm). // R88-OK: dòng sản phẩm của MỘT giao dịch (vài dòng), tính để in.</summary>
    public List<FolioReceiptItemDTO> Items { get; set; } = [];
}
