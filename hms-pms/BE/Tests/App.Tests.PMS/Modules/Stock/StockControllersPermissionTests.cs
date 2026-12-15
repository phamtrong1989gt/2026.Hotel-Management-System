using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// Bảng quyền của BỐN controller đọc của module Kho (R67; A-118 DEV CHỐT 4, tách theo A-200 / decisions #34 — mỗi màn Kho là MỘT controller = MỘT mục menu trái): mỗi action ĐÚNG MỘT quyền, không Edit / Delete / Export.
/// <see cref="StockController"/> (M1) · <see cref="StockMovementController"/> (M2, M3) · <see cref="StockReconciliationController"/> (M5, M6) · <see cref="StockIntegrityController"/> (M7). Quyền <c>Stock/Receive</c> BỎ cùng API cũ (A-197, R-12-03-25): nhập kho nay ở <c>StockReceipt</c> (bảng quyền riêng ở <c>StockReceiptControllersPermissionTests</c>).
/// </summary>
public sealed class StockControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Stock() => ControllerPermissionMap.AssertMatches(typeof(StockController), new()
    {
        ["SearchInventory"] = "Index",
        ["CountInventory"] = "Index",           // hàng chip Tình trạng — cùng người xem lưới
        ["GetFormContext"] = "Index",           // ngày hệ thống + danh sách kho của ô lọc Kho / Ngày tra
    });

    [Fact]
    public void BangQuyen_StockMovement() => ControllerPermissionMap.AssertMatches(typeof(StockMovementController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                    // hàng chip Nghiệp vụ
        ["GetFilterOptions"] = "Index",         // danh sách nạp sẵn của ô lọc Sản phẩm / Người ghi
        ["GetFormContext"] = "Index",           // danh sách kho của ô lọc Kho
        ["GetById"] = "Detail",                 // hộp xem một dòng sổ — quyền RIÊNG
    });

    [Fact]
    public void BangQuyen_StockReconciliation() => ControllerPermissionMap.AssertMatches(typeof(StockReconciliationController), new()
    {
        ["SearchPaged"] = "Index",
        ["GetFilterOptions"] = "Index",         // ô lọc Sản phẩm
        ["GetFormContext"] = "Index",           // danh sách kho của ô lọc Kho
        ["GetById"] = "Detail",                 // hộp chi tiết dòng kho tự sinh — quyền RIÊNG
    });

    [Fact]
    public void BangQuyen_StockIntegrity() => ControllerPermissionMap.AssertMatches(typeof(StockIntegrityController), new()
    {
        ["SearchPaged"] = "Index",
        ["GetFormContext"] = "Index",           // ngày hệ thống của ô Ngày kiểm
    });
}
