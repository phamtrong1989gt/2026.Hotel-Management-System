namespace App.Modules.PMS.Application.Command;

/// <summary>Từ khoá tìm sản phẩm theo Mã / Tên cho ô chọn / ô lọc của module Kho.</summary>
public class StockProductLookupCommand
{
    /// <summary>Từ khoá (tuỳ chọn).</summary>
    public string? Key { get; set; }
}
