using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hộp thư đơn nhận từ Hotel Link — <c>dbo.ChannelOrder</c> (MOD-16, F-16-06 / F-16-07). Một dòng = MỘT PHIÊN BẢN của một đơn kênh; chỉ hệ thống ghi.
/// Nguồn DDL: <c>_architecture/sql-table/ChannelOrder.sql</c>. Dữ liệu cá nhân (<see cref="GuestName"/> và phần khách trong <see cref="Content"/>) bị làm trống sau 30 ngày kể từ ngày trả (R-16-06-12).
/// </summary>
public class ChannelOrder : IAggregateRoot, IHotelScoped
{
    public const int CodeMaxLength = 100;
    public const int SourceNameMaxLength = 100;
    public const int ReasonCodeMaxLength = 40;
    public const int ReasonMessageMaxLength = 500;
    public const int GuestNameMaxLength = 200;
    public const int RoomsTextMaxLength = 500;
    public const int CurrencyMaxLength = 10;

    public int Id { get; set; }

    public int HotelId { get; set; }

    /// <summary>Mã đơn của Hotel Link; bằng <c>Reservation.OnlineCode</c> của đặt phòng đã áp.</summary>
    [MaxLength(CodeMaxLength)]
    public string ChannelOrderCode { get; set; } = string.Empty;

    [MaxLength(CodeMaxLength)]
    public string? OtaReference { get; set; }

    [MaxLength(SourceNameMaxLength)]
    public string? SourceName { get; set; }

    public EChannelNotificationType NotificationType { get; set; }

    public string VersionHash { get; set; } = string.Empty;

    public EChannelOrderStatus Status { get; set; }

    [MaxLength(ReasonCodeMaxLength)]
    public string? ReasonCode { get; set; }

    [MaxLength(ReasonMessageMaxLength)]
    public string? ReasonMessage { get; set; }

    /// <summary>Số lần áp đã hỏng vì lỗi tạm (R-16-07-13).</summary>
    public int Attempts { get; set; }

    public DateTime? NextAttemptAt { get; set; }

    [MaxLength(GuestNameMaxLength)]
    public string? GuestName { get; set; }

    public DateTime ArrivalDate { get; set; }

    public DateTime DepartureDate { get; set; }

    public int RoomCount { get; set; }

    [MaxLength(RoomsTextMaxLength)]
    public string? RoomsText { get; set; }

    public decimal TotalAmount { get; set; }

    [MaxLength(CurrencyMaxLength)]
    public string CurrencyCode { get; set; } = "VND";

    /// <summary>JSON chuẩn hoá của đơn (<c>ChannelOrderContent</c>).</summary>
    public string Content { get; set; } = string.Empty;

    public DateTime ReceivedAt { get; set; }

    public EChannelReceivedVia ReceivedVia { get; set; }

    public EChannelAckState AckState { get; set; }

    public DateTime? AckedAt { get; set; }

    public int? ReservationId { get; set; }

    public DateTime? AppliedAt { get; set; }

    public DateTime? PersonalDataClearedAt { get; set; }

    public DateTime CreatedDate { get; set; }

    public int CreatedUser { get; set; }

    /// <summary>Cùng <see cref="Status"/> là concurrency token: hai lượt cùng nhận xử lý một đơn thì một lượt thua (R-16-07-18).</summary>
    public DateTime? UpdatedDate { get; set; }

    public int? UpdatedUser { get; set; }
}
