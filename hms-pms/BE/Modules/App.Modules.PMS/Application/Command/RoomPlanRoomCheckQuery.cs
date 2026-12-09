using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Kiểm ô / phòng trước khi mở hộp tạo đơn và mỗi lần đổi giờ hoặc loại thuê (GET CheckRooms — F-05-04 R-05-04-4, 7, 15). Chỉ đọc, không giữ chỗ.</summary>
public class RoomPlanRoomCheckQuery
{
    /// <summary>Phòng theo thứ tự chọn (1–100; phòng thứ CF-10 + 1 trở đi ⇒ ROOM_LIMIT).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomIds { get; set; } = [];

    /// <summary>Ngày giờ nhận.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả.</summary>
    public DateTime? CheckOutTime { get; set; }
}
