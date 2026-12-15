namespace App.Modules.PMS.Application.DTO;

/// <summary>Số đếm của hàng chip trạng thái ở danh sách phiếu nhập kho (GET Count): theo MỌI bộ lọc đang áp trừ trạng thái.</summary>
public class StockReceiptCountDTO
{
    /// <summary>Tất cả = Đã nhập + Đã huỷ.</summary>
    public int All { get; set; }

    /// <summary>Đã nhập.</summary>
    public int Posted { get; set; }

    /// <summary>Đã huỷ.</summary>
    public int Cancelled { get; set; }
}
