using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Ô lọc Đối tác của M9 (R-15-13-8, 13): tìm theo mã / tên, lọc theo nhóm.</summary>
public class RevenueReportPartnerQuery : RevenueReportPagedQuery
{
    /// <summary>Chuỗi tìm (mã hoặc tên).</summary>
    public string? Keyword { get; set; }

    /// <summary>Chỉ đối tác của các nhóm này (rỗng = mọi nhóm).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerGroupIds { get; set; } = [];
}
