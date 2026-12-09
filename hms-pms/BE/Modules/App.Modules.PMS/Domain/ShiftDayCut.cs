using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mốc đóng ngày / mở lại ngày ghi vào ca (MOD-10 · F-10-07; EV-10, EV-11) — CHỈ GHI THÊM: <c>ShiftDayCutRecorder</c> INSERT một dòng mỗi EV-10 / EV-11 (F-10-07, A-126); báo cáo bàn giao (R-10-05-21) và kiểm GATE-06 (R-10-07-33) chỉ đọc.
/// THEO KHÁCH SẠN (H1). Biến thể audit: chỉ <see cref="CreatedDate"/>; người thực hiện ở <see cref="CutByUserId"/>.
/// </summary>
public class ShiftDayCut : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn, lấy từ phong bì sự kiện (DC-10).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã dòng nhật ký đóng ngày của MOD-11 (không khoá ngoại).</summary>
    public int NightAuditLogId { get; set; }

    /// <summary>0 Close (EV-10) · 1 Reopen (EV-11).</summary>
    public ENightAuditAction Action { get; set; }

    /// <summary>Ngày vừa đóng / được mở lại; trống khi payload thiếu (BR-M10-105).</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Thời điểm của phong bì sự kiện (UTC+7).</summary>
    public DateTime CutAt { get; set; }

    /// <summary>Người đóng ngày / mở lại ngày; trống khi phong bì thiếu.</summary>
    public int? CutByUserId { get; set; }

    /// <summary><c>EventId</c> của phong bì (DC-10): duy nhất, gặp lại thì bỏ qua.</summary>
    [MaxLength(64)]
    public string EventId { get; set; } = string.Empty;

    /// <summary>Thời điểm MOD-10 ghi dòng.</summary>
    public DateTime CreatedDate { get; set; }
}
