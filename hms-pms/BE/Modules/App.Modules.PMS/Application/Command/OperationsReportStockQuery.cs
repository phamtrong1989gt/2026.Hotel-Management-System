using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Báo cáo tồn kho (F-15-09 — R-15-09-6…9).</summary>
public class OperationsReportStockQuery : OperationsReportPagedQuery
{
    /// <summary>Từ ngày (bắt buộc).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (bắt buộc, ≤ D, ≤ 366 ngày).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Kho (≤ 100; trống = mọi kho, mỗi sản phẩm một dòng).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? WarehouseIds { get; set; }

    /// <summary>Tìm kiếm: trống hoặc 2–100 ký tự (mã / tên sản phẩm).</summary>
    public string? Keyword { get; set; }

    /// <summary>Chỉ hiện sản phẩm có cảnh báo (R-15-09-8).</summary>
    public bool OnlyWarning { get; set; }
}
