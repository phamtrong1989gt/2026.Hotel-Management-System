namespace App.Modules.PMS.Application.Command;

/// <summary>Ô chọn sản phẩm của M3 (R-12-04-10): từ khoá + phiếu (bỏ sản phẩm đã có dòng).</summary>
public class StockCountProductLookupCommand
{
    /// <summary>Từ khoá Mã / Tên (tuỳ chọn).</summary>
    public string? Key { get; set; }

    /// <summary>Phiếu (tuỳ chọn) — có thì bỏ sản phẩm đã có dòng (R-12-04-11).</summary>
    public int? StockCountId { get; set; }
}
