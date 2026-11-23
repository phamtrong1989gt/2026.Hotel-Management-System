using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// GATE kiến trúc chuẩn của module Khoá phòng (R67 — «mỗi action đúng MỘT quyền»; A-91): bảng quyền của <c>RoomBlockController</c> — Index ×3 · Create (K78) · Extend (K79) · Close (K80) · BatchCreate (Quản trị viên) · Export = 8 endpoint (R35 ≤ 25).
/// KHÔNG có action Sửa / Xoá / Nhập (R-02-06-6; A-91 mục 4): thêm action không khai ở bảng này ⇒ đỏ.
/// </summary>
public sealed class RoomBlockControllersPermissionTests
{
    [Fact]
    public void BangQuyen_RoomBlock() => ControllerPermissionMap.AssertMatches(typeof(RoomBlockController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông
        ["GetSystemDate"] = "Index",          // ngày hệ thống cho ô «Ngày bắt đầu» mặc định
        ["CreateRoomBlock"] = "Create",       // K78 — quyền RIÊNG (tên action khác bảng R67: Create ⇒ Edit)
        ["ExtendRoomBlock"] = "Extend",       // K79
        ["CloseRoomBlock"] = "Close",         // K80 — nút «Mở khoá»
        ["BatchCreate"] = "BatchCreate",      // khoá hàng loạt — Quản trị viên, tách khỏi Create của Quản lý khách sạn
        ["Export"] = "Export",                // R67 — quyền RIÊNG, KHÔNG dùng Index
    });
}
