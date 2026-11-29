using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Điều kiện tìm của danh sách sản phẩm (M1, R-02-11-24) — tìm ở tiêu đề cột Mã · Tên · Đơn vị (chọn nhiều) và lọc Trạng thái. Không có <c>HotelId</c> (repository có phạm vi tự lọc — A-83).
/// </summary>
public class ProductSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Mã chứa chuỗi.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên chứa chuỗi.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đơn vị tính (chọn nhiều, query string dạng «1,2,3»).</summary>
    [SearchIgnore]
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> UnitIds { get; set; } = [];

    /// <summary>Sử dụng / Ngừng sử dụng; trống = tất cả.</summary>
    public bool? Status { get; set; }
}
