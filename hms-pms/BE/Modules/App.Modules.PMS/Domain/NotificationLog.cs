using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhật ký gửi thông báo (MOD-14) — bảng DO MODULE KHÁC SỞ HỮU; ở module Customer (#20) CHỈ ĐỌC để đếm <c>CustomerId</c> khi xoá khách (R-03-03-36, DC-12; luật B1–B2).
/// KHÔNG controller / dịch vụ / DTO ở đây. Entity THEO KHÁCH SẠN. Cột theo <c>_architecture/sql-table/NotificationLog.sql</c> (cột <c>tinyint</c> để <c>byte</c>; MOD-14 đổi sang enum khi sinh).
/// </summary>
public class NotificationLog : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Loại thông báo.</summary>
    [MaxLength(50)]
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Kênh.</summary>
    public byte? Channel { get; set; }

    /// <summary>Mẫu đã dùng.</summary>
    public int? TemplateId { get; set; }

    /// <summary>Đơn đặt phòng.</summary>
    public int? ReservationId { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Hoá đơn điện tử.</summary>
    public int? EInvoiceId { get; set; }

    /// <summary>Khách nhận (MOD-03), cùng khách sạn.</summary>
    public int? CustomerId { get; set; }

    /// <summary>Địa chỉ nhận chụp lúc gửi (dữ liệu cá nhân).</summary>
    [MaxLength(200)]
    public string? RecipientAddress { get; set; }

    /// <summary>Địa chỉ đã bị che.</summary>
    public bool IsAddressMasked { get; set; }

    /// <summary>Trạng thái gửi (1 Sent, 2 Failed, 3 Skipped, 4 Bounced).</summary>
    public byte Status { get; set; }

    /// <summary>Mã lý do.</summary>
    [MaxLength(50)]
    public string? ReasonCode { get; set; }

    /// <summary>Thông điệp lỗi của nhà cung cấp.</summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>Mã nhà cung cấp.</summary>
    [MaxLength(50)]
    public string? ProviderCode { get; set; }

    /// <summary>Mã tin của nhà cung cấp.</summary>
    [MaxLength(100)]
    public string? ProviderMessageId { get; set; }

    /// <summary>Giờ gửi.</summary>
    public DateTime? SentDate { get; set; }

    /// <summary>Tiêu đề đã dựng (chỉ kênh nội bộ).</summary>
    [MaxLength(200)]
    public string? RenderedSubject { get; set; }

    /// <summary>Nội dung đã dựng (chỉ kênh nội bộ).</summary>
    [MaxLength(2000)]
    public string? RenderedBody { get; set; }

    /// <summary>Khoá chống gửi trùng.</summary>
    [MaxLength(300)]
    public string DedupKey { get; set; } = string.Empty;

    /// <summary>Sự kiện gốc.</summary>
    [MaxLength(50)]
    public string? SourceEventId { get; set; }

    /// <summary>Mã lô.</summary>
    [MaxLength(50)]
    public string? BatchId { get; set; }

    /// <summary>Lần gửi thứ mấy.</summary>
    public int AttemptNo { get; set; }

    /// <summary>Dòng nguồn của lần gửi lại.</summary>
    public int? PreviousLogId { get; set; }

    /// <summary>Gửi lại bằng tay.</summary>
    public bool IsManualResend { get; set; }

    /// <summary>Ngữ cảnh dựng.</summary>
    [MaxLength(2000)]
    public string? RenderContext { get; set; }

    /// <summary>Cờ cảnh báo cao.</summary>
    public bool IsHighAlert { get; set; }

    /// <summary>Giờ ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }
}
