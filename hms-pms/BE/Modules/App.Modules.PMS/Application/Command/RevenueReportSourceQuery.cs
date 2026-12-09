using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Doanh thu và số đêm theo nguồn khách (F-15-13, M9): ViewMode 0 nhóm nguồn khách / 1 đối tác, hai ô lọc kết hợp «và» (R-15-13-8).</summary>
public class RevenueReportSourceQuery : RevenueReportRangeQuery
{
    /// <summary>Nhóm nguồn khách (rỗng = mọi nhóm).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerGroupIds { get; set; } = [];

    /// <summary>Mục «Chưa xếp nhóm» (đơn không có nhóm) như một giá trị lọc.</summary>
    public bool IncludeUngrouped { get; set; }

    /// <summary>Đối tác (rỗng = mọi đối tác).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerIds { get; set; } = [];
}
