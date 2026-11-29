using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>AdvancedNote</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Loại (chọn nhiều, có «Chưa phân loại»), Trạng thái (UI-01-05-1, UI-01-05-4);
/// KHÔNG có ô tìm nhanh riêng. Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện (riêng Loại do dịch vụ dựng tay — xem <see cref="Type"/>). Danh mục THEO KHÁCH SẠN (A-97): KHÔNG có tham số <c>HotelId</c> — repository lọc theo khách sạn của vai trò (A-83, R-01-05-17).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá theo <c>model.yaml root.listStandard.pageSize</c> (R-01-05-18, BR-M01-040) — khung mặc định 20 / 1000. KHÔNG Xuất / Nhập Excel nên lệnh này không làm TSearch của <c>ExportRequest</c>.
/// </summary>
public class AdvancedNoteSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-01-05-3). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-01-05-4). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Lọc theo Loại — ô lọc select CHỌN NHIỀU (R87): FE gửi dạng <c>"0,1"</c>. Danh sách RỖNG = không lọc. Tên thuộc tính = tên cột (<c>Type</c>, KHÔNG <c>TypeIn</c>).
    /// <c>[SearchIgnore]</c>: <c>SearchBuilder</c> sẽ AND danh sách này với phần còn lại, nhưng lựa chọn «Chưa phân loại» (<see cref="TypeUnclassified"/>) phải kết hợp bằng OR với danh sách (<c>Type IN (…) OR Type IS NULL</c>, R-01-05-12)
    /// nên dịch vụ dựng điều kiện Loại bằng tay MỘT lần cho cả SearchPaged lẫn Count (GAP G6 — khung chưa có khoá «ô lọc enum cho phép giá trị trống»).
    /// </summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EAdvancedNoteType>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    [SearchIgnore]
    public List<EAdvancedNoteType> Type { get; set; } = [];

    /// <summary>
    /// Lựa chọn «Chưa phân loại» của ô lọc Loại: <c>true</c> ⇒ lấy thêm các dòng có Loại TRỐNG (<c>Type IS NULL</c>), OR với <see cref="Type"/>; <c>false</c> / <c>null</c> = không chọn.
    /// Tên gọi và cách truyền [AI-PROPOSED — GAP G6, decisions #7: khung không có khoá khai]; FE gửi <c>TypeUnclassified=true</c> cùng <c>Type=…</c> khi người dùng chọn «Chưa phân loại».
    /// </summary>
    [SearchIgnore]
    public bool? TypeUnclassified { get; set; }

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
