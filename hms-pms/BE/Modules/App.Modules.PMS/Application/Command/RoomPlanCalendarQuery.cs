using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc hàng công suất + khối Chưa gán phòng của Lịch phòng (GET GetCalendar — F-05-01 R-05-01-18, 21…24): chỉ phụ thuộc bộ lọc Loại phòng.</summary>
public class RoomPlanCalendarQuery
{
    /// <summary>Ngày đầu (D − 366 … D + 366; trống = D − 5).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Khoảng xem 7 / 15 / 31 ngày (trống = 31).</summary>
    public int? Days { get; set; }

    /// <summary>Loại phòng (rỗng = mọi loại đang Sử dụng).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];
}
