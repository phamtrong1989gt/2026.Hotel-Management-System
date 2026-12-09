using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Trạng thái quét của tác vụ theo lịch (MOD-14 · F-14-05, R-14-05-1, R-14-05-20) — MỘT dòng mỗi (khách sạn, loại mốc), tạo ở lần quét đầu, ghi đè được (không phải nhật ký, không cột kiểm toán).
/// Entity THEO KHÁCH SẠN (H1). Cột theo <c>_architecture/sql-table/NotificationScheduleState.sql</c> (8 cột).
/// </summary>
public class NotificationScheduleState : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Loại mốc (CHECKIN_REMINDER, CHECKOUT_REMINDER, BIRTHDAY_GREETING, HOLD_UNTIL).</summary>
    [MaxLength(50)]
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Giờ UTC+7 của lần quét gần nhất.</summary>
    public DateTime? LastScanAt { get; set; }

    /// <summary>Số ứng viên của lần quét gần nhất.</summary>
    public int? LastCandidateCount { get; set; }

    /// <summary>Số EV-17 đã phát ở lần quét gần nhất.</summary>
    public int? LastEmittedCount { get; set; }

    /// <summary>Lỗi của lần quét gần nhất (trống khi không lỗi).</summary>
    [MaxLength(1000)]
    public string? LastError { get; set; }

    /// <summary>Thời điểm lần quét đầu của chuỗi bị bỏ vì chưa đóng ngày (R-14-05-23).</summary>
    public DateTime? DaySkipSince { get; set; }
}
