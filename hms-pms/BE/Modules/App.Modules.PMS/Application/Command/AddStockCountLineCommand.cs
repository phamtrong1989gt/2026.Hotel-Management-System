namespace App.Modules.PMS.Application.Command;

/// <summary>Thêm một sản phẩm vào phiếu Nháp (R-12-04-10, 11, 13, 14).</summary>
public class AddStockCountLineCommand : StockCountStateCommand
{
    /// <summary>Sản phẩm (dịch vụ báo «Vui lòng chọn sản phẩm.» khi trống).</summary>
    public int? ProductId { get; set; }
}
