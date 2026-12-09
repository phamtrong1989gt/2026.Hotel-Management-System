namespace App.Modules.PMS.Persistence;

/// <summary>Phòng-đơn cần chạy bước làm mới khai báo (nút Làm mới dữ liệu — R-07-01-37): Id phòng-đơn và Id đơn (mỗi đơn một nhóm, một giao dịch).</summary>
/// <param name="ReservationRoomId">Phòng-đơn.</param>
/// <param name="ReservationId">Đơn.</param>
public sealed record StayRoomToRefresh(int ReservationRoomId, int ReservationId);
