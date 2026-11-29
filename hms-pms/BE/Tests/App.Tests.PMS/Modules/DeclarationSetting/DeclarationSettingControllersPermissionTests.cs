using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>
/// GATE kiến trúc chuẩn của module cấu hình khai báo lưu trú (R67 — «mỗi action đúng MỘT quyền»; A-100 / R-07-05-22): xem tách khỏi sửa — hai lệnh đọc <c>Index</c>, lệnh Lưu <c>Edit</c>.
/// KHÔNG có action xoá / danh sách / Excel (DEV CHỐT 1): thêm action không khai ở bảng này ⇒ đỏ. TÁCH khỏi test hành vi.
/// </summary>
public sealed class DeclarationSettingControllersPermissionTests
{
    [Fact]
    public void BangQuyen_DeclarationSetting() => ControllerPermissionMap.AssertMatches(typeof(DeclarationSettingController), new()
    {
        ["GetSetting"] = "Index",
        ["GetGuestKindCounts"] = "Index",
        ["Edit"] = "Edit",
    });
}
