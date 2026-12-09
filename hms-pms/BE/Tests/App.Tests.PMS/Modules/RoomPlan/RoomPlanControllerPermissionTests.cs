using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// GATE kiến trúc chuẩn của Sơ đồ phòng (R67 — «mỗi action đúng MỘT quyền»; A-119 DEV CHỐT 5): đọc ⇒ Index; hộp tạo đơn (K02 và thao tác con) ⇒ quyền RIÊNG CreateReservation (tệp luồng §3).
/// KHÔNG Create / Edit / Delete / Export / Import — thêm action không khai ở bảng này ⇒ đỏ.
/// </summary>
public sealed class RoomPlanControllerPermissionTests
{
    [Fact]
    public void BangQuyen_RoomPlan() => ControllerPermissionMap.AssertMatches(typeof(RoomPlanController), new()
    {
        ["GetContext"] = "Index",
        ["GetSummary"] = "Index",
        ["GetRooms"] = "Index",
        ["GetCalendar"] = "Index",
        ["SearchRooms"] = "Index",
        ["GetRoomDetail"] = "Index",
        ["GetCreateContext"] = "CreateReservation",
        ["SearchPartners"] = "CreateReservation",
        ["CheckRooms"] = "CreateReservation",
        ["CreateReservation"] = "CreateReservation",
    });
}
