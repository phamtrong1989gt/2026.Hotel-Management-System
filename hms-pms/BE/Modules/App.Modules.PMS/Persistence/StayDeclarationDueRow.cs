namespace App.Modules.PMS.Persistence;

/// <summary>Một khách (hoặc một dòng thiếu khách) còn phải khai báo lưu trú, chỉ phần cần để nhắc (không dữ liệu cá nhân).</summary>
/// <param name="ReservationRoomId">Phòng-đơn.</param>
/// <param name="HasGuest">Của một khách; false = hồ sơ dòng thiếu khách.</param>
/// <param name="HasRecord">Đã có hồ sơ; false = phải «Làm mới dữ liệu» ở màn Khai báo lưu trú thì mới có hồ sơ để khai.</param>
/// <param name="Deadline">Hạn khai báo; trống khi chưa xác định (R-07-04-10).</param>
public sealed record StayDeclarationDueRow(int ReservationRoomId, bool HasGuest, bool HasRecord, DateTime? Deadline);
