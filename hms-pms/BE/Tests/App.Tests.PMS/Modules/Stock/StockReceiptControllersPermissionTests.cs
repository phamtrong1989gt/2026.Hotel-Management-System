using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// GATE kiến trúc chuẩn của <see cref="StockReceiptController"/> (R67 — «mỗi action đúng MỘT quyền»; R-12-03-25, A-197): Index ×4 · Detail · Create (K57) · Cancel (K81).
/// KHÔNG có action sửa / xoá / Excel (R-12-03-18): thêm action không khai ở bảng này ⇒ đỏ. TÁCH khỏi test hành vi.
/// </summary>
public sealed class StockReceiptControllersPermissionTests
{
    [Fact]
    public void BangQuyen_StockReceipt() => ControllerPermissionMap.AssertMatches(typeof(StockReceiptController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                    // số phiếu theo trạng thái — cùng người xem danh sách
        ["GetFilterOptions"] = "Index",         // danh sách nạp sẵn của ô lọc kho / sản phẩm / người
        ["GetFormContext"] = "Index",           // ngày hệ thống + kho + sản phẩm của hộp «Nhập kho»
        ["GetById"] = "Detail",                 // xem một phiếu — quyền RIÊNG
        ["Create"] = "Create",                  // K57 — quyền RIÊNG
        ["Cancel"] = "Cancel",                  // K81 — quyền RIÊNG
    });
}
