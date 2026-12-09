using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Ô Tìm phòng (GET SearchRooms — F-05-01 R-05-01-39, F-05-02 R-05-02-15): một phần mã phòng, tìm trong CẢ khách sạn (không chỉ phần đã nạp), phân trang DC-14.</summary>
public class RoomPlanSearchRoomQuery
{
    /// <summary>Một phần mã phòng (1–50 ký tự).</summary>
    public string? Keyword { get; set; }

    /// <summary>Loại phòng (rỗng = mọi loại) — bộ lọc Loại phòng áp cho tìm phòng.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];

    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Cỡ trang (≤ 50).</summary>
    public int PageSize { get; set; } = 20;
}
