using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Vùng đệm của lô thông báo (MOD-14 · F-14-02, BR-M14-079…082) — bảng sở hữu của module NotificationLog (#45). Lượt #45 CHỈ dọn dòng đã gộp quá 7 ngày (R-14-05-4); ghi / gộp lô thuộc #43 đợt 2.
/// Entity THEO KHÁCH SẠN (H1). Cột theo <c>_architecture/sql-table/NotificationBatchItem.sql</c> (12 cột); CHECK ở CSDL. Bảng dữ liệu tạm, không cột kiểm toán.
/// </summary>
public class NotificationBatchItem : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã lô của sự kiện dòng; trống với EV-20 ngoài lô.</summary>
    [MaxLength(50)]
    public string? BatchId { get; set; }

    /// <summary>Mã lần thao tác của EV-20.</summary>
    [MaxLength(64)]
    public string? RequestId { get; set; }

    /// <summary>Loại thông báo (chỉ EV-03, EV-09, EV-20).</summary>
    [MaxLength(50)]
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Loại huỷ của EV-09 (0 NoShow, 2 Cancel).</summary>
    public byte? CancelType { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>EventId của sự kiện dòng (duy nhất).</summary>
    [MaxLength(50)]
    public string SourceEventId { get; set; } = string.Empty;

    /// <summary>EventId của EV-26 đã gộp dòng này.</summary>
    [MaxLength(50)]
    public string? ConsumedByEventId { get; set; }

    /// <summary>Giờ UTC+7 lúc đánh dấu đã gộp.</summary>
    public DateTime? ConsumedDate { get; set; }

    /// <summary>Giờ UTC+7 lúc ghi.</summary>
    public DateTime CreatedDate { get; set; }
}
