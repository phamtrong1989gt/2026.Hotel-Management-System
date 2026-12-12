using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// GATE kiến trúc chuẩn của module Buồng phòng (R67 — «mỗi action đúng MỘT quyền»; A-117 mục 5): đọc ⇒ Index; mọi lệnh ghi (K65 và thao tác con) ⇒ quyền RIÊNG Update (tệp luồng §3, R-05-03-38).
/// KHÔNG Create / Edit / Delete / Export / Import — thêm action không khai ở bảng này ⇒ đỏ.
/// </summary>
public sealed class HousekeepingControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Housekeeping() => ControllerPermissionMap.AssertMatches(typeof(HousekeepingController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Index",
        ["GetContext"] = "Index",
        ["SelectAll"] = "Index",
        ["GetBatch"] = "Index",
        ["SearchZones"] = "Index",
        ["SearchFloors"] = "Index",
        ["SearchRoomTypes"] = "Index",
        ["Update"] = "Update",
        ["QuickUpdate"] = "Update",
        ["BatchUpdate"] = "Update",
        ["BatchRetry"] = "Update",
        ["BatchResume"] = "Update",
    });
}
