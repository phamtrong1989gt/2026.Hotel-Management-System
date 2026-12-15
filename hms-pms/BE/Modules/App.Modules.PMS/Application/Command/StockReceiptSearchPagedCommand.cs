using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm danh sách phiếu nhập kho (GET SearchPaged / Count; R-12-03-29, A-197) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Mọi bộ lọc kết hợp bằng VÀ; KHÔNG có <c>HotelId</c>
/// (khách sạn do máy chủ suy từ vai trò — R-12-03-2). <c>Count</c> bỏ qua <see cref="Status"/> (chip Tất cả / Đã nhập / Đã huỷ đếm theo MỌI bộ lọc còn lại). <see cref="DateFrom"/> / <see cref="DateTo"/> kiểu <see cref="DateOnly"/>: gồm cả hai đầu mút.
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá. Bộ lọc Sản phẩm không phải cột của phiếu: dịch vụ đổi sang «phiếu CÓ dòng của sản phẩm này».
/// </summary>
public class StockReceiptSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Số phiếu (<c>Id</c>, khớp đúng); trống = mọi phiếu.</summary>
    public int? Id { get; set; }

    /// <summary>Trạng thái (1 Đã nhập · 2 Đã huỷ); trống = Tất cả. <c>Count</c> bỏ qua ô này.</summary>
    public EStockReceiptStatus? Status { get; set; }

    /// <summary>Người dùng (chọn MỘT trong danh sách <c>GetFilterOptions</c>): phiếu do người này lập HOẶC huỷ; trống = mọi người.</summary>
    public int? CreatedUser { get; set; }

    /// <summary>Sản phẩm (chọn MỘT): phiếu CÓ dòng của sản phẩm này; trống = mọi sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Kho (chọn nhiều, ≤ 100, kể cả kho đã Ngừng sử dụng); trống = mọi kho. Query string dạng «1,2».</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? WarehouseId { get; set; }

    /// <summary>Nhà cung cấp — chứa chữ này, không phân biệt hoa thường; trống = không lọc.</summary>
    public string? SupplierName { get; set; }

    /// <summary>Từ ngày (theo <c>Date</c> của phiếu, gồm ngày này).</summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>Đến ngày (theo <c>Date</c> của phiếu, gồm ngày này).</summary>
    public DateOnly? DateTo { get; set; }
}
