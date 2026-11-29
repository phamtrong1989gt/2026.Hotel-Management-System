using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// Khoá QUY HOẠCH QUYỀN (R67) của <see cref="TicketPriceEarlyLateController"/> (api.yaml, PRD §7): đọc = Index · thêm / sửa / ngừng hàng loạt / mốc thêm, sửa = Edit · xoá, xoá hàng loạt, xoá mốc = Delete. Không Export / Import / BatchActivate (dev chốt 2026-11-27).
/// </summary>
public sealed class TicketPriceEarlyLateControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_TicketPriceEarlyLate() => ControllerPermissionMap.AssertMatches(typeof(TicketPriceEarlyLateController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Index",
        ["SearchRoomTypes"] = "Index",
        ["SearchActiveRoomTypes"] = "Index",
        ["SearchPartnerGroups"] = "Index",
        ["SearchActivePartnerGroups"] = "Index",
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",
        ["BatchDeactivate"] = "Edit",
        ["TicketPriceEALCheckInItemSearchPaged"] = "Index",
        ["TicketPriceEALCheckInItemGetById"] = "Index",
        ["TicketPriceEALCheckInItemCreate"] = "Edit",
        ["TicketPriceEALCheckInItemEdit"] = "Edit",
        ["TicketPriceEALCheckInItemDelete"] = "Delete",
    });
}
