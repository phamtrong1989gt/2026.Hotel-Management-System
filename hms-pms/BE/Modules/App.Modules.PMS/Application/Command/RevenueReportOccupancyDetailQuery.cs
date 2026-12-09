using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Hộp chi tiết Phòng bán của một ngày (F-15-01 M2; R-15-01-28…30).</summary>
public class RevenueReportOccupancyDetailQuery : RevenueReportPagedQuery
{
    /// <summary>Ngày X của dòng đã bấm (≤ D).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Loại phòng của bộ lọc lần Xem (rỗng = mọi loại).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];
}
