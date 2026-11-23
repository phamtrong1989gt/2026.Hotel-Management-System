using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>RoomType</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Sức chứa, Trạng thái (UI-02-04-2); KHÔNG có ô tìm nhanh riêng; Thứ tự chỉ sắp, không có ô tìm.
/// Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Chỉ trả loại phòng của khách sạn đang làm việc (repository có phạm vi — R-02-04-1; KHÔNG có tham số <c>HotelId</c>).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá theo <c>model.yaml root.listStandard.pageSize</c> (R-02-04-17) — khung mặc định 20 / 1000. Cũng là TSearch của <c>ExportRequest&lt;RoomTypeSearchPagedCommand&gt;</c> (Export).
/// </summary>
public class RoomTypeSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL — R-02-04-4). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên (không phân biệt hoa thường — R-02-04-4). Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc đúng Sức chứa (cột số nguyên, khớp đúng giá trị); null = không lọc.</summary>
    public int? GuestNumber { get; set; }

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
