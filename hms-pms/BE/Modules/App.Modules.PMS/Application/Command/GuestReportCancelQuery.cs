using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Tỷ lệ huỷ và NoShow (F-15-15, M2): Tính theo + Loại phòng (R-15-15-8).</summary>
public class GuestReportCancelQuery : GuestReportRangeQuery
{
    /// <summary>Tính theo: 0 Ngày nhận (mặc định), 1 Ngày đặt.</summary>
    public int BasisMode { get; set; }

    /// <summary>Loại phòng (rỗng = mọi loại; «3,1» — A-131).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];
}
