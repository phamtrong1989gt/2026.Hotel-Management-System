namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Áp dụng giá (M04-F01-APPLY): ngữ cảnh lần Tìm kiếm gần nhất + các ô đã đánh dấu đổi. Không ô nào ⇒ máy chủ từ chối «Không có dữ liệu thay đổi, không cần cập nhật» (R-04-01-23).
/// </summary>
public class ApplyDayPriceCommand : DayPriceContextCommand
{
    /// <summary>Các ô đánh dấu đổi.</summary>
    public List<DayPriceCellCommand> Cells { get; set; } = [];
}
