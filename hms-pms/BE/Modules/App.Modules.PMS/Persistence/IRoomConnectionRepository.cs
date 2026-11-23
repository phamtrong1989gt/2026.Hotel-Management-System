using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="RoomConnection"/> (bảng nối thuần KHÔNG <c>HotelId</c>, KHÔNG <c>Id</c> ⇒ repository thường) — bảng của module Phòng thông nhau (#11, F-02-07). Khoá chính GHÉP <c>(RoomId, ConnectedRoomId)</c> (không có <c>Id</c>) nên các hàm theo <c>Id</c>
/// của <see cref="IEntityBaseRepository{T}"/> KHÔNG dùng được — đọc / xoá bằng điều kiện. Phạm vi khách sạn do DỊCH VỤ bảo đảm (kiểm hai phòng bằng <c>IRoomRepository</c> có phạm vi — R-02-07-4).
/// </summary>
public interface IRoomConnectionRepository : IEntityBaseRepository<RoomConnection>, IRoutedRepository<IRoomConnectionRepository>
{
    /// <summary>
    /// Hàm làm gì: đọc MỌI cặp có phòng <paramref name="roomId"/> ở MỘT TRONG HAI cột (mỗi cặp chỉ ghi một dòng — R-02-07-9), không theo dõi thay đổi.
    /// Tham số: <paramref name="roomId"/> — Id phòng đang mở; <paramref name="ct"/> — token huỷ. Trả về: các dòng cặp. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomId">Id phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các cặp chứa phòng này (cả hai chiều).</returns>
    Task<List<RoomConnection>> GetByRoomAsync(int roomId, CancellationToken ct = default);
}
