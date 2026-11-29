using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Bảng quyền của hai controller (R67 / R73): MỖI action ĐÚNG MỘT quyền, đúng như <c>api.yaml</c>. Không gate tổng quát nào kiểm MỨC quyền nên bảng này là cổng duy nhất — đổi quyền một action ⇒ đỏ.
/// </summary>
public sealed class ServiceControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Service() => ControllerPermissionMap.AssertMatches(typeof(ServiceController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm
        ["CountReferencesBatch"] = "Index",
        ["SearchServiceTypes"] = "Index",     // ô chọn — đọc nông
        ["SearchWarehouses"] = "Index",
        ["SearchUnits"] = "Index",
        ["SearchTaxLevels"] = "Index",
        ["SearchChargeLevels"] = "Index",
        ["GetCreateDefaults"] = "Index",
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["ChangePricing"] = "ChangePricing",  // quyền RIÊNG của hành động nhạy cảm (R-02-10-16)
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete
        ["BatchActivate"] = "Edit",           // bật / tắt = Edit như bản đơn
        ["BatchDeactivate"] = "Edit",
        ["BatchSetTaxRate"] = "ChangePricing",        // đổi thuế hàng loạt dùng quyền của hành động đơn «Đổi giá, thuế, phí»
        ["BatchSetServiceCharge"] = "ChangePricing",
        ["Export"] = "Export",                // R67: quyền riêng
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (khung không có quyền Import riêng — DEVIATION D4)
        ["Import"] = "Edit",
    });

    [Fact]
    public void BangQuyen_HotelServiceBinding() => ControllerPermissionMap.AssertMatches(typeof(HotelServiceBindingController), new()
    {
        ["GetBindings"] = "Index",
        ["SearchHotels"] = "Index",
        ["SearchEligibleServices"] = "Index",
        ["SaveBinding"] = "Edit",             // Gán + Đổi
        ["DeleteBinding"] = "Delete",         // Bỏ gán
    });
}
