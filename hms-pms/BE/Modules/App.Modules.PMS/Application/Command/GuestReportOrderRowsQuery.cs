using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lật trang Báo cáo theo đơn (R-15-19-29): mã đơn của trang cần xem (1…100, theo thứ tự danh sách) + mốc đọc của lần Xem.</summary>
public class GuestReportOrderRowsQuery
{
    /// <summary>Mã đơn của trang (1…100).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ReservationIds { get; set; } = [];

    /// <summary>Mốc đọc của lần Xem (bắt buộc).</summary>
    public int? ReadMark { get; set; }
}
