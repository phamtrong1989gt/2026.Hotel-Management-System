namespace App.Modules.PMS.Application.Command;

/// <summary>K64 Từ chối (R-12-06-17…21): lý do từ chối 1…500.</summary>
public class RejectStockCountCommand : StockCountStateCommand
{
    /// <summary>Ngày hệ thống màn đã đọc (yyyy-MM-dd).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Lý do từ chối (bắt buộc ở dịch vụ, 1…500 sau khi cắt).</summary>
    public string? Note { get; set; }
}
