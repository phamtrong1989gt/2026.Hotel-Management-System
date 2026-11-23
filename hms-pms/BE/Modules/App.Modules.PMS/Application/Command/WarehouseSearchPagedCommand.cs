using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>Warehouse</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Trạng thái (UI-02-16-5); KHÔNG có ô tìm nhanh riêng.
/// Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Chỉ trả kho của khách sạn đang làm việc (repository có phạm vi — R-02-16-1; KHÔNG có tham số <c>HotelId</c>).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá bằng <c>ListStandard.ClampPageSize</c> theo <c>model.yaml root.listStandard.pageSize</c> (R-02-16-19) — khung mặc định 20 / 1000.
/// </summary>
public class WarehouseSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-02-16-4). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-02-16-4). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này (R-02-16-10).</summary>
    public bool? IsActive { get; set; }
}
