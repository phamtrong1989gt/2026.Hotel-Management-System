using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>Zone</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Loại (chọn nhiều), Trạng thái (UI-02-02-2); KHÔNG có ô tìm nhanh riêng.
/// Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Chỉ trả khu vực của khách sạn đang làm việc (repository có phạm vi — R-02-02-1; KHÔNG có tham số <c>HotelId</c>).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá theo <c>model.yaml root.listStandard.pageSize</c> (R-02-02-18) — khung mặc định 20 / 1000. Cũng là TSearch của <c>ExportRequest&lt;ZoneSearchPagedCommand&gt;</c> (Export).
/// </summary>
public class ZoneSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-02-02-4). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-02-02-4). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Lọc theo Loại — ô lọc select CHỌN NHIỀU (R87): FE gửi dạng <c>"0,1"</c>; <c>JsonConverter</c> để cùng bộ lọc đi qua thân POST /Export. Danh sách RỖNG = không lọc. Tên thuộc tính = tên cột (<c>Type</c>, KHÔNG <c>TypeIn</c>).
    /// </summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EZoneType>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EZoneType> Type { get; set; } = [];

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
