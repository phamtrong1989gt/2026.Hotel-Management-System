namespace App.Modules.PMS.Application.Command;

/// <summary>K63 Duyệt (R-12-06-3…16): ghi chú duyệt 1…500 + ExpectedStock của các dòng cần ghi đã hiện (không lưu — R-12-06-11).</summary>
public class ApproveStockCountCommand : PostStockCountCommand
{
    /// <summary>Ghi chú duyệt (bắt buộc ở dịch vụ, 1…500 sau khi cắt).</summary>
    public string? Note { get; set; }
}
