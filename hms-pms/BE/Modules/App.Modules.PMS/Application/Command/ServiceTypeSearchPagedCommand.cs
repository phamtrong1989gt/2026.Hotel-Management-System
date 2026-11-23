using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>ServiceType</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên (chứa), Bản chất (chọn nhiều), Trạng thái (UI-02-09-5; R-02-09-22);
/// KHÔNG ô tìm nhanh riêng; Gắn phòng / Loại thanh toán chỉ hiển thị, KHÔNG có ô lọc. Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá theo <c>model.yaml root.listStandard.pageSize</c> (R-02-09-22).
/// Cũng là TSearch của <c>ExportRequest&lt;ServiceTypeSearchPagedCommand&gt;</c> (Export). Chỉ loại dịch vụ của khách sạn đang làm việc — repository có phạm vi tự lọc, lệnh KHÔNG mang <c>HotelId</c> (H1).
/// </summary>
public class ServiceTypeSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-02-09-4). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-02-09-5). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Lọc theo Bản chất — ô chọn NHIỀU (Doanh thu / Thanh toán), tên = tên cột (R87 / C33). Rỗng = không lọc (bộ dựng điều kiện bỏ qua danh sách rỗng). FE gửi dạng «0,1»; binder dấu phẩy + <c>JsonConverter</c> để cùng bộ lọc đi qua thân POST <c>Export</c> (R47, R75).
    /// </summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EServiceTypeNature>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EServiceTypeNature> Nature { get; set; } = [];

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
