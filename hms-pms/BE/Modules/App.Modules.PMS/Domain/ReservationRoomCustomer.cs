using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khách của phòng-đơn (MOD-06) — bảng DO MODULE KHÁC SỞ HỮU; ở module Customer (#20) CHỈ ĐỌC để đếm <c>CustomerId</c> khi xoá khách (R-03-03-36, DC-12; luật B1–B2).
/// KHÔNG controller / dịch vụ / DTO ở đây. Entity THEO KHÁCH SẠN. Cột theo <c>_architecture/sql-table/ReservationRoomCustomer.sql</c>.
/// </summary>
public class ReservationRoomCustomer : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách sạn của đơn.</summary>
    public int HotelId { get; set; }

    /// <summary>Khách (MOD-03), cùng khách sạn (INV-37).</summary>
    public int CustomerId { get; set; }

    /// <summary>Giờ vào của khách (UTC+7).</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Giờ rời của khách; trống = đang ở.</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Ô tick «Không có giấy tờ» (D88).</summary>
    public bool NoIdDocument { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }
}
