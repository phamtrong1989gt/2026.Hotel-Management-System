namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp Chi tiết M2 (F-14-04 R-14-04-53): mọi cột trừ DedupKey / RenderContext + cờ nút gửi lại (R-14-04-35, 36).</summary>
public class NotificationLogDetailDTO : NotificationLogDTO
{
    /// <summary>Mẫu.</summary>
    public int? TemplateId { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Hoá đơn điện tử.</summary>
    public int? EInvoiceId { get; set; }

    /// <summary>Khách.</summary>
    public int? CustomerId { get; set; }

    /// <summary>Thông điệp lỗi (hằng văn bản khi đã che).</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Nhà cung cấp.</summary>
    public string? ProviderCode { get; set; }

    /// <summary>Mã tin của nhà cung cấp.</summary>
    public string? ProviderMessageId { get; set; }

    /// <summary>Tiêu đề (Internal).</summary>
    public string? RenderedSubject { get; set; }

    /// <summary>Nội dung (Internal).</summary>
    public string? RenderedBody { get; set; }

    /// <summary>Sự kiện gốc.</summary>
    public string? SourceEventId { get; set; }

    /// <summary>Mã lô.</summary>
    public string? BatchId { get; set; }

    /// <summary>Dòng nguồn.</summary>
    public int? PreviousLogId { get; set; }

    /// <summary>Dòng nối tiếp (nếu có).</summary>
    public int? FollowUpLogId { get; set; }

    /// <summary>Cảnh báo cao.</summary>
    public bool IsHighAlert { get; set; }

    /// <summary>Được Gửi lại.</summary>
    public bool CanResend { get; set; }

    /// <summary>Được Gửi lại tới địa chỉ khác.</summary>
    public bool CanResendOther { get; set; }
}
