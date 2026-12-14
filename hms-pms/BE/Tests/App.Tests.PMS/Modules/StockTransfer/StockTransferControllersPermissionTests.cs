using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// GATE kiến trúc chuẩn của module Chuyển kho (R67 — «mỗi action đúng MỘT quyền»; R-12-07-31): Index ×5 · Detail ×2 · Create. KHÔNG có action sửa / xoá / hàng loạt / Excel (R-12-07-20, DEV CHỐT 1):
/// thêm action không khai ở bảng này ⇒ đỏ. TÁCH khỏi test hành vi.
/// </summary>
public sealed class StockTransferControllersPermissionTests
{
    [Fact]
    public void BangQuyen_StockTransfer() => ControllerPermissionMap.AssertMatches(typeof(StockTransferController), new()
    {
        ["SearchPaged"] = "Index",
        ["GetById"] = "Detail",                 // xem một phiếu — quyền RIÊNG (R-12-07-31)
        ["GetMovements"] = "Detail",            // hai dòng sổ kho của phiếu (hộp xem)
        ["SearchProducts"] = "Index",           // ô chọn sản phẩm (đọc nông)
        ["GetFilterOptions"] = "Index",         // danh sách nạp sẵn của ô lọc Sản phẩm / Người tạo — cùng người xem được danh sách
        ["GetFormContext"] = "Index",           // ngày hệ thống + danh sách kho
        ["GetStock"] = "Index",                 // tồn hai kho của hộp
        ["CreateStockTransfer"] = "Create",     // K58 — quyền RIÊNG (tên action khác bảng R67: Create ⇒ Edit)
    });
}
