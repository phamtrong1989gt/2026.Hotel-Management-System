using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mốc «đã xem tới» cảnh báo vận hành của MỘT người dùng ở MỘT khách sạn (MOD-14 · F-14-06, R-14-06-23) — tạo khi bấm «Đánh dấu đã xem» lần đầu, ghi đè được, không cột kiểm toán.
/// Entity THEO KHÁCH SẠN (H1). Cột theo <c>_architecture/sql-table/NotificationAlertSeen.sql</c> (4 cột).
/// </summary>
public class NotificationAlertSeen : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã người dùng của core.</summary>
    public int UserId { get; set; }

    /// <summary>Giờ UTC+7 lúc bấm Đánh dấu đã xem.</summary>
    public DateTime LastSeenAt { get; set; }
}
