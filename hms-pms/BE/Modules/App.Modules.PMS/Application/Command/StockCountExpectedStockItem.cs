namespace App.Modules.PMS.Application.Command;

/// <summary>Tồn màn đã hiện của một dòng (Xác nhận tồn mới — R-12-04-34; Duyệt — R-12-06-11).</summary>
public class StockCountExpectedStockItem
{
    /// <summary>Id dòng.</summary>
    public int LineId { get; set; }

    /// <summary>Tồn đã hiện (có thể âm).</summary>
    public decimal ExpectedStock { get; set; }
}
