namespace App.Modules.PMS.Persistence;

/// <summary>
/// Số phòng (<c>Room</c>) đang trỏ tới MỘT tầng qua <c>FloorId</c> — kết quả của <c>CountByFloorAsync</c> (đếm gom theo lô, DC-12). <see cref="Total"/> tính MỌI trạng thái (nền của chặn xoá IN_USE — R-02-03-14);
/// <see cref="Active"/> chỉ tính phòng đang Sử dụng (nền của chặn Ngừng sử dụng CHILD_ACTIVE — R-02-03-12).
/// </summary>
/// <param name="Total">Số phòng ở mọi trạng thái.</param>
/// <param name="Active">Số phòng đang Sử dụng (<c>Status = true</c>).</param>
public readonly record struct FloorRoomCount(int Total, int Active);
