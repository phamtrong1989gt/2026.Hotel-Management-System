namespace App.Modules.PMS.Application.Command;

/// <summary>Lưu nháp theo trang (R-12-04-18, 35): các dòng đã sửa của trang đang xem; mỗi lần bấm một <c>RequestId</c> mới.</summary>
public class SaveStockCountDraftCommand : StockCountStateCommand
{
    /// <summary>Dòng đã sửa (≤ 100; không trùng LineId).</summary>
    public List<StockCountDraftLineItem> Lines { get; set; } = [];
}
