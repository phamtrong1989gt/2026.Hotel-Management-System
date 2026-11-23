namespace App.Modules.PMS.Persistence;

/// <summary>
/// Số bản ghi con (<c>Floor</c> / <c>Room</c>) đang trỏ tới MỘT khu vực qua <c>ZoneId</c> — kết quả của <c>CountByZoneAsync</c> (đếm gom theo lô, DC-12). <see cref="Total"/> tính MỌI trạng thái (nền của chặn xoá IN_USE — R-02-02-14, và của chặn đổi Loại ZONE_HAS_ROOMS — R-02-02-10);
/// <see cref="Active"/> chỉ tính dòng đang Sử dụng (nền của chặn Ngừng sử dụng CHILD_ACTIVE — R-02-02-11).
/// </summary>
/// <param name="Total">Số dòng con ở mọi trạng thái.</param>
/// <param name="Active">Số dòng con đang Sử dụng (<c>Status = true</c>).</param>
public readonly record struct ZoneChildCount(int Total, int Active);
