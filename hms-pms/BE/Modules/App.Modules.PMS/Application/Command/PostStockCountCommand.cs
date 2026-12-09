namespace App.Modules.PMS.Application.Command;

/// <summary>
/// K61 Ghi phiếu (Lines RỖNG — lệnh không mang số đếm / tồn, R-12-04-21) và «Xác nhận tồn mới và ghi lại» (Lines ≥ 1 — R-12-04-34). <c>ExpectedDate</c> thiếu / sai ⇒ ERR-INPUT (R-12-04-37).
/// </summary>
public class PostStockCountCommand : StockCountStateCommand
{
    /// <summary>Ngày hệ thống màn đã đọc (yyyy-MM-dd).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Tồn đã hiện của các dòng (chỉ ConfirmPost / Approve; ≤ 1000, không trùng LineId).</summary>
    public List<StockCountExpectedStockItem> Lines { get; set; } = [];
}
