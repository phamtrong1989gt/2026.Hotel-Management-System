using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang phiếu chuyển kho (GET SearchPaged; R-12-07-25 / 26) — kế thừa <see cref="BaseSearchPagedCommand"/> (PageIndex, PageSize, SortBy, SortType). Tên thuộc tính = tên cột của
/// <c>StockTransfer</c> để <c>SearchBuilder</c> tự dựng điều kiện; <see cref="DateFrom"/> / <see cref="DateTo"/> kiểu <see cref="DateOnly"/> nên lõi lọc GỒM CẢ hai ngày đầu mút (bỏ một đầu = không giới hạn phía đó).
/// KHÔNG có <c>HotelId</c> (khách sạn do máy chủ suy từ vai trò — R-12-07-2). Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá.
/// </summary>
public class StockTransferSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Số phiếu (<c>Id</c>, khớp đúng); trống = mọi phiếu.</summary>
    public int? Id { get; set; }

    /// <summary>Người tạo phiếu (chọn MỘT trong danh sách <c>GetFilterOptions</c>); trống = mọi người.</summary>
    public int? CreatedUser { get; set; }

    /// <summary>Sản phẩm (chọn MỘT); trống = mọi sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Kho nguồn (chọn nhiều, kể cả kho đã Ngừng sử dụng); trống = mọi kho. Query string dạng «1,2».</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? FromWarehouseId { get; set; }

    /// <summary>Kho đích (chọn nhiều, kể cả kho đã Ngừng sử dụng); trống = mọi kho. Query string dạng «1,2».</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? ToWarehouseId { get; set; }

    /// <summary>Từ ngày (theo <c>Date</c> của phiếu, gồm ngày này).</summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>Đến ngày (theo <c>Date</c> của phiếu, gồm ngày này).</summary>
    public DateOnly? DateTo { get; set; }
}
