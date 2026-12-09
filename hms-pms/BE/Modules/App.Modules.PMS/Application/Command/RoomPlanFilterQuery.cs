using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Bộ lọc chung của Sơ đồ phòng (GET GetSummary — F-05-01 R-05-01-24, 25, 27; F-05-02 R-05-02-14, 17, 29): Loại phòng / Khu vực / Tầng chọn nhiều (rỗng = tất cả) + Mã đặt phòng (chỉ thu hẹp lưới, KHÔNG đổi ô đếm).
/// <c>HotelId</c> KHÔNG có ở đây — suy từ vai trò (A-83).
/// </summary>
public class RoomPlanFilterQuery
{
    /// <summary>Loại phòng (rỗng = mọi loại — R-05-01-27).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];

    /// <summary>Khu vực (rỗng = tất cả — R-05-02-14; Lịch phòng không dùng).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ZoneIds { get; set; } = [];

    /// <summary>Tầng (rỗng = tất cả — R-05-02-14; Lịch phòng không dùng).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> FloorIds { get; set; } = [];

    /// <summary>Một phần <c>BookingReference</c> (2–20 ký tự, không phân biệt hoa thường; dưới 2 ký tự = chưa lọc — R-05-02-29).</summary>
    public string? BookingReference { get; set; }
}
