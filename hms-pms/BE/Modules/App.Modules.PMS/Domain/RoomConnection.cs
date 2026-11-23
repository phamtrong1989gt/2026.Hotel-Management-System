using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phòng thông nhau (MOD-02 · F-02-07) — bảng nối thuần, KHÔNG có <c>Id</c>, KHÔNG có <c>HotelId</c>, KHÔNG có cột kiểm toán (R-02-07-10, BR-M02-013); MODULE <c>RoomConnection</c> (#11) SỞ HỮU.
/// Mỗi cặp hai phòng chỉ MỘT dòng, <see cref="RoomId"/> &lt; <see cref="ConnectedRoomId"/> (R-02-07-1/2, <c>CK_RoomConnection_Order</c>). Khoá chính GHÉP <c>(RoomId, ConnectedRoomId)</c> khai ở <c>RoomConnectionConfiguration</c>.
/// Phạm vi khách sạn thừa hưởng từ <see cref="Room"/> (R-02-07-4): dịch vụ kiểm CẢ HAI phòng bằng <c>IRoomRepository.RequireSameHotelAsync</c>; ⇒ KHÔNG cài <c>IHotelScoped</c>, repository là repository thường. Cột theo <c>_architecture/sql-table/RoomConnection.sql</c>; không khoá ngoại vật lý (A-60).
/// </summary>
public class RoomConnection : IAggregateRoot
{
    /// <summary>Phòng có <c>Id</c> NHỎ HƠN của cặp (<see cref="Room.Id"/>) — một phần khoá chính ghép.</summary>
    public int RoomId { get; set; }

    /// <summary>Phòng có <c>Id</c> LỚN HƠN của cặp (<see cref="Room.Id"/>) — một phần khoá chính ghép; chỉ mục <c>IX_RoomConnection_ConnectedRoomId</c> phục vụ đọc chiều ngược (R-02-07-9).</summary>
    public int ConnectedRoomId { get; set; }
}
