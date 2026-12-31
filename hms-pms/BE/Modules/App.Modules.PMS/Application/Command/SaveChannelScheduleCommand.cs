using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lưu lịch đẩy và lịch kéo (R-16-01-12).</summary>
public class SaveChannelScheduleCommand
{
    [Required(ErrorMessage = "Chọn bật hay tắt tự đẩy")]
    public bool? PushEnabled { get; set; }

    [Required(ErrorMessage = "Nhập chu kỳ đẩy")]
    [Range(1, 1440, ErrorMessage = "Chu kỳ đẩy phải từ 1 đến 1440 phút")]
    public int? PushIntervalMinutes { get; set; }

    [Required(ErrorMessage = "Nhập số ngày đẩy trước")]
    [Range(1, 720, ErrorMessage = "Số ngày đẩy trước phải từ 1 đến 720")]
    public int? PushDays { get; set; }

    [Required(ErrorMessage = "Chọn bật hay tắt tự kéo")]
    public bool? PullEnabled { get; set; }

    [Required(ErrorMessage = "Nhập chu kỳ kéo đơn")]
    [Range(1, 1440, ErrorMessage = "Chu kỳ kéo đơn phải từ 1 đến 1440 phút")]
    public int? PullIntervalMinutes { get; set; }

    [Required(ErrorMessage = "Nhập số ngày lấy lùi")]
    [Range(1, 30, ErrorMessage = "Số ngày lấy lùi phải từ 1 đến 30")]
    public int? PullLookbackDays { get; set; }

    /// <summary>Mốc khoá lạc quan nhận từ <c>Get</c> (<c>updatedDate</c>); chưa có dòng cấu hình thì null (A-142).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }
}
