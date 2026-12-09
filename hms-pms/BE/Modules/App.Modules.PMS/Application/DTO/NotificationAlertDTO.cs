using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng M7 / hộp M8 (F-14-06 R-14-06-18, 20, 15).</summary>
public class NotificationAlertDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Loại cảnh báo.</summary>
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Tên loại.</summary>
    public string? TriggerName { get; set; }

    /// <summary>Trạng thái (Sent / Failed).</summary>
    public ENotificationLogStatus Status { get; set; }

    /// <summary>Mã lý do.</summary>
    public string? ReasonCode { get; set; }

    /// <summary>Cảnh báo cao.</summary>
    public bool IsHighAlert { get; set; }

    /// <summary>Tiêu đề.</summary>
    public string? RenderedSubject { get; set; }

    /// <summary>Nội dung.</summary>
    public string? RenderedBody { get; set; }

    /// <summary>Dòng «Lỗi dựng nội dung» (Failed KHONG_DOC_DUOC_DU_LIEU).</summary>
    public bool IsRenderError { get; set; }
}
