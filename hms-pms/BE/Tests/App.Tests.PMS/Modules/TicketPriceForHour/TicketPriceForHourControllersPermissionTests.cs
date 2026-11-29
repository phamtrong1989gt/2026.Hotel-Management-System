using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Bảng quyền R67 của <c>TicketPriceForHourController</c> (api.yaml; A-09): đọc = Index, thêm / sửa / ngừng / lưu tham số = Edit, xoá = Delete.</summary>
public sealed class TicketPriceForHourControllersPermissionTests
{
    /// <summary>Mỗi action đúng MỘT quyền và không thiếu / thừa action.</summary>
    [Fact]
    public void BangQuyen_TicketPriceForHour() => ControllerPermissionMap.AssertMatches(typeof(TicketPriceForHourController), new()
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
        ["GetSetting"] = "Index",
        ["SaveSetting"] = "Edit",
        ["TicketPriceForHourItemSearchPaged"] = "Index",
        ["TicketPriceForHourItemGetById"] = "Index",
        ["TicketPriceForHourItemCreate"] = "Edit",
        ["TicketPriceForHourItemEdit"] = "Edit",
        ["TicketPriceForHourItemDelete"] = "Delete",
    });
}
