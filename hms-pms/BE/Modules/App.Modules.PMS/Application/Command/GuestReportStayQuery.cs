using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Số đêm lưu trú trung bình và số khách (F-15-16, M3): Loại phòng (R-15-16-18).</summary>
public class GuestReportStayQuery : GuestReportRangeQuery
{
    /// <summary>Loại phòng (rỗng = mọi loại; «3,1» — A-131).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];
}
