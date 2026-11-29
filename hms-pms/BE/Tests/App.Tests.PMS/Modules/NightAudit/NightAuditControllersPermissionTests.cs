using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67 / R73) của <see cref="NightAuditController"/> (api.yaml; dev chốt 2026-11-26): đợt 1 chỉ MỘT endpoint đọc với quyền <c>Index</c>. Thêm endpoint (đóng ngày, mở lại, sửa ngày — HOÃN) mà quên khai hoặc khai sai mức → đỏ.
/// </summary>
public sealed class NightAuditControllersPermissionTests
{
    /// <summary>Đọ toàn bộ endpoint của <see cref="NightAuditController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh).</summary>
    [Fact]
    public void BangQuyen_NightAudit() => ControllerPermissionMap.AssertMatches(typeof(NightAuditController), new()
    {
        ["CurrentDate"] = "Index",
    });
}
