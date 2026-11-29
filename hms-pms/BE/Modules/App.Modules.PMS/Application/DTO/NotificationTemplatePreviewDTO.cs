namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả xem trước bằng giá trị cố định (R-14-01-18).</summary>
public class NotificationTemplatePreviewDTO
{
    /// <summary>Tiêu đề đã dựng; null với SMS hoặc khi chưa nhập.</summary>
    public string? Subject { get; set; }

    /// <summary>Nội dung đã dựng.</summary>
    public string Body { get; set; } = string.Empty;
}
