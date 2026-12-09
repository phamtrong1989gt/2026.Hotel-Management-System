using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Phòng-đơn đã chiếu cột ở CSDL (VW-03) — chỉ cột báo cáo vận hành cần (R-15-06-10…20, R-15-07-10, 16).</summary>
public sealed class OperationsReportStayRow
{
    /// <summary>Id phòng-đơn.</summary>
    public int Id { get; init; }

    /// <summary>Id đơn.</summary>
    public int ReservationId { get; init; }

    /// <summary>Loại phòng hiện tại.</summary>
    public int RoomTypeId { get; init; }

    /// <summary>Phòng (trống = chưa xếp).</summary>
    public int? RoomId { get; init; }

    /// <summary>Trạng thái.</summary>
    public EReservationRoomStatus Status { get; init; }

    /// <summary>Hình thức thuê.</summary>
    public ERentalType RentalType { get; init; }

    /// <summary>Giờ nhận.</summary>
    public DateTime CheckInTime { get; init; }

    /// <summary>Giờ trả (dự kiến).</summary>
    public DateTime CheckOutTime { get; init; }

    /// <summary>Giờ trả thật.</summary>
    public DateTime? ActualCheckOutTime { get; init; }

    /// <summary>Ngày bấm Check-out.</summary>
    public DateOnly? StatusDateSystem { get; init; }

    /// <summary>Người lớn.</summary>
    public int Adults { get; init; }

    /// <summary>Trẻ em.</summary>
    public int Childrens { get; init; }

    /// <summary>Em bé.</summary>
    public int Babies { get; init; }
}
