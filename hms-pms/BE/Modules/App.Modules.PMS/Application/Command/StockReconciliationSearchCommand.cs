using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số màn đối soát dòng kho tự sinh M5 (F-12-05 R-12-05-23): Sản phẩm · Kho (nhiều) · Loại (0 Import · 1 Export) · Từ / Đến ngày theo <c>Date</c>.
/// </summary>
public class StockReconciliationSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Các kho (chuỗi Id nối phẩy).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? WarehouseId { get; set; }

    /// <summary>Loại: 0 Import · 1 Export; trống = tất cả.</summary>
    public int? Type { get; set; }

    /// <summary>Từ ngày.</summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateOnly? DateTo { get; set; }
}
