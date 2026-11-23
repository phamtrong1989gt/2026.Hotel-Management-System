namespace App.Modules.PMS.Persistence;

/// <summary>
/// Số phòng (<c>Room</c>) đang trỏ tới MỘT loại phòng qua <c>RoomTypeId</c> — kết quả của <c>CountByRoomTypeAsync</c> (đếm gom theo lô, DC-12). <see cref="Total"/> tính MỌI trạng thái (nền của chặn xoá IN_USE — R-02-04-13/20);
/// <see cref="Active"/> chỉ tính phòng đang Sử dụng (nền của chặn Ngừng sử dụng CHILD_ACTIVE — R-02-04-11).
/// </summary>
/// <param name="Total">Số phòng ở mọi trạng thái.</param>
/// <param name="Active">Số phòng đang Sử dụng (<c>Status = true</c>).</param>
public readonly record struct RoomTypeRoomCount(int Total, int Active);
