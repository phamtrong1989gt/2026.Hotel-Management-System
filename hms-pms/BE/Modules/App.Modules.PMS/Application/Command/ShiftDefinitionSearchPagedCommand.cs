using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>ShiftDefinition</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Tên và Trạng thái (UI-10-09-8); KHÔNG ô tìm nhanh riêng.
/// Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Chỉ trả ca của khách sạn đang làm việc (repository có phạm vi — R-10-09-2; KHÔNG có tham số <c>HotelId</c>).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá bằng <c>ListStandard.ClampPageSize</c> theo <c>model.yaml root.listStandard.pageSize</c> (R-10-09-21) — khung mặc định 20 / 1000. Cũng là TSearch của <c>ExportRequest&lt;ShiftDefinitionSearchPagedCommand&gt;</c> (Export).
/// </summary>
public class ShiftDefinitionSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường theo collation CSDL). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc Đang dùng (true) / Ngừng dùng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? IsActive { get; set; }
}
