using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số danh sách dịch vụ (SearchPaged / Export / Count): tìm ở TIÊU ĐỀ CỘT (UI-02-10-8) — Loại dịch vụ (chọn MỘT) · Mã · Tên · Đơn vị (chọn nhiều) · Trạng thái. Tên thuộc tính khớp tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện.
/// Cỡ trang mặc định 50, tối đa 100, thứ tự mặc định <c>Code</c> tăng dần (R-02-10-40).
/// </summary>
public class ServiceSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc theo loại dịch vụ (chọn MỘT).</summary>
    public int? ServiceTypeId { get; set; }

    /// <summary>Lọc theo Mã (chứa).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Lọc theo Tên (chứa).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc theo Đơn vị tính — chọn NHIỀU (danh sách Id, phân tách bằng dấu phẩy ở query string). Điều kiện do dịch vụ dựng (cột <c>Service.UnitId</c> cho phép NULL) nên KHÔNG để <c>SearchBuilder</c> tự suy.</summary>
    [SearchIgnore]
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> UnitIds { get; set; } = [];

    /// <summary>Lọc theo trạng thái Sử dụng / Ngừng sử dụng (cột chip).</summary>
    public bool? Status { get; set; }
}
