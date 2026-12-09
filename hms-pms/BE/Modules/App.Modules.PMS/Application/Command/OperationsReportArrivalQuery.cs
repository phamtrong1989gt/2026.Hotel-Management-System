using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Khách đến và đi (F-15-06 — R-15-06-6…12, 23).</summary>
public class OperationsReportArrivalQuery : OperationsReportPagedQuery
{
    /// <summary>Ngày (trống = D; mọi ngày, kể cả tương lai — R-15-06-6).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Thẻ: 0 Khách đến · 1 Khách đi.</summary>
    public int Tab { get; set; }

    /// <summary>Trạng thái phòng-đơn (trống = mặc định của thẻ — R-15-06-12).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? Statuses { get; set; }

    /// <summary>Loại phòng (trống = mọi loại).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? RoomTypeIds { get; set; }

    /// <summary>Tìm kiếm: trống hoặc 2–100 ký tự (R-15-06-7, 9).</summary>
    public string? Keyword { get; set; }

    /// <summary>Gom theo đơn (R-15-06-23).</summary>
    public bool GroupByReservation { get; set; }
}
