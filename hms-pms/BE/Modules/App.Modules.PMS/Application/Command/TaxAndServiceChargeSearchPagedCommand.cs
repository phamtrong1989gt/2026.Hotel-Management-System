using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Bộ lọc + phân trang + sắp xếp của lưới Mức thuế phí (F-02-13, VIEW; R-02-13-15). KHÔNG ô tìm theo mã / tên (bảng không có <c>Code</c>, <c>Name</c> — R-02-13-5): chỉ lọc Loại và Trạng thái.
/// Tên thuộc tính = tên cột (khớp khoá lọc <c>type</c> / <c>status</c> của lưới).
/// </summary>
public class TaxAndServiceChargeSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc theo Loại (Thuế / Phí dịch vụ) — danh sách; rỗng = Tất cả.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<ETaxServiceChargeType>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<ETaxServiceChargeType> Type { get; set; } = [];

    /// <summary>Lọc theo trạng thái: true = Sử dụng, false = Ngừng sử dụng, null = Tất cả (cột của hàng chip).</summary>
    public bool? Status { get; set; }
}
