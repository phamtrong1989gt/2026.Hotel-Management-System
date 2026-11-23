namespace App.Modules.PMS.Persistence;

/// <summary>
/// Dịch vụ (<c>Service</c>) đang trỏ tới MỘT kho qua <c>Service.WarehouseId</c> — kết quả của <c>CountByWarehouseAsync</c> (đếm gom theo lô, DC-12). <see cref="Total"/> tính MỌI dịch vụ kể cả đã Ngừng sử dụng (nền của chặn xoá IN_USE — R-02-16-12/14);
/// <see cref="Active"/> chỉ tính dịch vụ đang Sử dụng (<c>Status = true</c>) — nền của chặn Ngừng sử dụng USED_BY_ACTIVE_SERVICE (R-02-16-11b); <see cref="ActiveCodes"/> là tối đa N mã dịch vụ đầu theo <c>Code</c> trong số đó
/// (để câu báo nêu «Kho đang là kho xuất của dịch vụ [Code]»; rỗng khi người gọi không xin mã).
/// </summary>
/// <param name="Total">Số dịch vụ ở mọi trạng thái.</param>
/// <param name="Active">Số dịch vụ đang Sử dụng (<c>Status = true</c>).</param>
/// <param name="ActiveCodes">Tối đa N mã dịch vụ đang Sử dụng, sắp theo mã tăng dần; rỗng khi không xin mã hoặc không có dịch vụ đang Sử dụng.</param>
public sealed record WarehouseServiceUsage(int Total, int Active, IReadOnlyList<string> ActiveCodes);
