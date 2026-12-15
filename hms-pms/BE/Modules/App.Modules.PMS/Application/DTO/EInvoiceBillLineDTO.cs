namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng dịch vụ của bill ở hộp chọn bill (quyết định EInvoice #35).</summary>
public class EInvoiceBillLineDTO
{
    /// <summary>Ngày hệ thống của giao dịch.</summary>
    public DateTime Date { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá gồm thuế (tổng chia số lượng).</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Thành tiền gồm thuế.</summary>
    public decimal Amount { get; set; }
}
