using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.NotificationSetting;

/// <summary>
/// GATE kiến trúc chuẩn của module tham số gửi thông báo (R67 — «mỗi action đúng MỘT quyền»; R-14-03-34, A-101): xem <c>Index</c>, Lưu <c>Edit</c>.
/// KHÔNG có action tạo / xoá / kiểm tra kết nối / danh sách / Excel: thêm action không khai ở bảng này ⇒ đỏ. TÁCH khỏi test hành vi.
/// </summary>
public sealed class NotificationSettingControllersPermissionTests
{
    [Fact]
    public void BangQuyen_NotificationSetting() => ControllerPermissionMap.AssertMatches(typeof(NotificationSettingController), new()
    {
        ["GetSetting"] = "Index",
        ["Edit"] = "Edit",
    });
}
