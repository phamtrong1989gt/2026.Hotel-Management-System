namespace App.Modules.PMS.Application;

/// <summary>Một thao tác tiền của đơn dựng từ nhật ký (một mục «Tiền» của tab Lịch sử).</summary>
/// <param name="Id">Mã dòng nhật ký mở đầu thao tác (khoá và con trỏ).</param>
/// <param name="At">Giờ ghi.</param>
/// <param name="UserId">Người làm.</param>
/// <param name="Action">Mã hành động của nhật ký.</param>
/// <param name="Title">Tên việc.</param>
/// <param name="ReservationRoomId">Phòng-đơn được đính khoản tiền (trống = không đính / nhiều phòng).</param>
/// <param name="Rooms">Mọi phòng-đơn thao tác chạm tới (đính hoặc giữ Folio) — để lọc theo phòng.</param>
/// <param name="Detail">«Tên · số tiền · Folio».</param>
/// <param name="Reason">Lý do / ghi chú.</param>
public sealed record ReservationMoneyOperation(int Id, DateTime At, int UserId, string Action, string Title, int? ReservationRoomId, IReadOnlySet<int> Rooms, string Detail, string? Reason);
