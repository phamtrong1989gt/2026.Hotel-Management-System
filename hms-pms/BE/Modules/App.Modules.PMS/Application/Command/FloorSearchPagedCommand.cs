using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>Floor</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Khu vực (CHỌN MỘT), Mã, Tên, Trạng thái (UI-02-03-2/3); KHÔNG có ô tìm nhanh riêng; Thứ tự chỉ sắp, không có ô tìm.
/// Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Chỉ trả tầng của khách sạn đang làm việc (repository có phạm vi — R-02-03-1; KHÔNG có tham số <c>HotelId</c>).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá bằng <c>ListStandard</c> theo <c>model.yaml root.listStandard.pageSize</c> (R-02-03-18) — khung mặc định 20 / 1000.
/// </summary>
public class FloorSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc đúng MỘT khu vực (ô lọc <c>select-api</c> chọn một — GAP G1: khung không có lọc chọn nhiều cho khoá ngoại tới danh mục theo khách sạn); null = mọi khu vực.</summary>
    public int? ZoneId { get; set; }

    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-02-03-4). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-02-03-6). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
