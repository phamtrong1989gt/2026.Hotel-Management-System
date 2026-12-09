using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc lưới dòng của một phiếu (GET SearchLines — M3 / M5; R-12-04-44, R-12-06-10; R88).</summary>
public class StockCountLineSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Phiếu (bắt buộc).</summary>
    public int? StockCountId { get; set; }

    /// <summary>Tìm Mã / Tên sản phẩm (không phân biệt hoa / thường).</summary>
    public string? Key { get; set; }

    /// <summary>Kết quả của dòng (nhiều; rỗng = mọi kết quả) — binder dấu phẩy (A-131).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EStockCountLineResult>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EStockCountLineResult> Result { get; set; } = [];
}
