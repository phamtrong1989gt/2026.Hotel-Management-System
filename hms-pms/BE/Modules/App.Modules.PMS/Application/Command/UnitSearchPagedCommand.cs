using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>Unit</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType).
/// Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Trạng thái (UI-01-03-1); KHÔNG có ô tìm nhanh riêng. Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện.
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá theo <c>model.yaml root.listStandard.pageSize</c> (R-01-03-18, BR-M01-040) — khung mặc định 20 / 1000.
/// </summary>
public class UnitSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-01-03-3). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-01-03-4). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
