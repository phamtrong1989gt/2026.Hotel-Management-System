using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số sổ biến động kho M2 (F-12-02 R-12-02-11) và đếm chip Nghiệp vụ: Sản phẩm (một) · Kho (nhiều, trống = mọi kho) · Nhóm nghiệp vụ (nhiều) · Người ghi (một, 0 = Hệ thống) · Loại (nhiều) · Nguồn (0 Thủ công · 1 Tự sinh) · Từ / Đến ngày theo <c>Date</c> (gồm hai đầu, một đầu được bỏ trống).
/// Loại và Nguồn không còn ô lọc trên lưới nhưng vẫn nhận để đường dẫn đang dùng không gãy.
/// Lọc tự dựng ở dịch vụ (không qua SearchBuilder) để kiểm Id ≤ 0 và khoảng ngày trước khi đọc.
/// </summary>
public class StockMovementSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Các kho (chuỗi Id nối phẩy).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? WarehouseId { get; set; }

    /// <summary>Các loại (0 Import · 1 Export · 2 Adjustment; chuỗi số nối phẩy).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? Type { get; set; }

    /// <summary>Nguồn: 0 Thủ công (không mã dòng chi tiết) · 1 Tự sinh; trống = tất cả.</summary>
    public int? Source { get; set; }

    /// <summary>Các nhóm Nghiệp vụ (<c>EStockOperationGroup</c>; chuỗi số nối phẩy).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? OperationGroup { get; set; }

    /// <summary>Người ghi (0 = Hệ thống); trống = tất cả.</summary>
    public int? CreatedUser { get; set; }

    /// <summary>Từ ngày (theo <c>Date</c>).</summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>Đến ngày (theo <c>Date</c>).</summary>
    public DateOnly? DateTo { get; set; }
}
