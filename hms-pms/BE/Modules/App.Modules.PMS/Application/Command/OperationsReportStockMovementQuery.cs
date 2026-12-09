using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Hộp biến động kho của sản phẩm M8 (R-15-09-21).</summary>
public class OperationsReportStockMovementQuery : OperationsReportPagedQuery
{
    /// <summary>Sản phẩm (khách sạn khác ⇒ NOT_FOUND).</summary>
    public int ProductId { get; set; }

    /// <summary>Từ ngày của bảng chính.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày của bảng chính.</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Kho đã chọn ở bảng chính.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? WarehouseIds { get; set; }
}
