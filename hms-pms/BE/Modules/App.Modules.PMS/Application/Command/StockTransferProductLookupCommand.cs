namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số ô chọn sản phẩm của chuyển kho (GET SearchProducts; query string) — tìm theo Mã hoặc Tên ở máy chủ.</summary>
public class StockTransferProductLookupCommand
{
    /// <summary>Từ khoá theo Mã / Tên sản phẩm (tuỳ chọn).</summary>
    public string? Key { get; set; }
}
