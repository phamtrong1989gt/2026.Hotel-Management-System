using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Xoá giá (M04-F01-DELETE): ngữ cảnh lần Tìm kiếm gần nhất + các thứ trong tuần đã tick; máy chủ xoá thật mọi ô đang có giá trong ngữ cảnh có thứ khớp (R-04-01-27).
/// </summary>
public class DeleteDayPriceCommand : DayPriceContextCommand
{
    /// <summary>Các thứ đã tick, giá trị của <see cref="DayOfWeek"/>: 0 = Chủ nhật … 6 = Thứ bảy.</summary>
    [Required(ErrorMessage = "Bạn chưa chọn thứ trong tuần")]
    [MinLength(1, ErrorMessage = "Bạn chưa chọn thứ trong tuần")]
    public List<int> Weekdays { get; set; } = [];

    /// <summary>Số ô có giá mà hộp xác nhận đã nêu; khác số ô đang có lúc xoá ⇒ từ chối cả lệnh (R-04-01-27).</summary>
    [Required(ErrorMessage = DayPriceMessages.ContextMismatch)]
    public int? ExpectedCount { get; set; }
}
