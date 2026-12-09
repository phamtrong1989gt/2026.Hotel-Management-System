using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc báo cáo Công suất phòng (F-15-01, M1): khoảng ngày, ViewMode (0 Theo ngày, 1 Theo loại phòng), Loại phòng chọn nhiều (R-15-01-12, 25).</summary>
public class RevenueReportOccupancyQuery : RevenueReportRangeQuery
{
    /// <summary>Loại phòng (rỗng = mọi loại; mã khách sạn khác ⇒ NOT_FOUND cho cả yêu cầu).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];
}
