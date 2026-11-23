using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang <c>Hotel</c> (GET SearchPaged) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Mã số thuế, Điện thoại, Email (UI-02-01-2; đúng năm cột mà «ô tìm nhanh» của SRS quét — R-02-01-51);
/// Địa chỉ KHÔNG tìm; KHÔNG ô tìm nhanh riêng. Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện. Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá (R-02-01-51). Cũng là TSearch của <c>ExportRequest&lt;HotelSearchPagedCommand&gt;</c> (Export).
/// </summary>
public class HotelSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã (không phân biệt hoa thường theo collation CSDL). Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên. Rỗng = không lọc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Mã số thuế. Rỗng = không lọc.</summary>
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Điện thoại. Rỗng = không lọc.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Email. Rỗng = không lọc.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Lọc Sử dụng (true) / Ngừng sử dụng (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua trường này.</summary>
    public bool? Status { get; set; }
}
