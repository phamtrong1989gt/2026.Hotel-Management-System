using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bỏ một dòng Chưa ghi / Tồn đã đổi khỏi phiếu Nháp (R-12-04-17, 19).</summary>
public class RemoveStockCountLineCommand : StockCountStateCommand
{
    /// <summary>Id dòng cần bỏ.</summary>
    [Required(ErrorMessage = "Thiếu dòng cần bỏ.")]
    public int? LineId { get; set; }
}
