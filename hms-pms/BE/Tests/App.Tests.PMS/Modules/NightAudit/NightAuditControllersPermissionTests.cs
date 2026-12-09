using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67 / R73) của <see cref="NightAuditController"/> (api.yaml): đợt 1 <c>CurrentDate</c> ⇒ <c>Index</c>; đợt 2 (A-114) nhật ký ⇒ <c>Index</c> / <c>Detail</c>, Đóng ngày (K23) và Mở lại ngày (K24) ⇒ quyền RIÊNG
/// <c>CloseDay</c> / <c>ReopenDay</c> theo tệp luồng §3; màn xem trước dùng CHUNG quyền của lệnh (decisions #19). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ.
/// </summary>
public sealed class NightAuditControllersPermissionTests
{
    /// <summary>Đọ toàn bộ endpoint của <see cref="NightAuditController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh).</summary>
    [Fact]
    public void BangQuyen_NightAudit() => ControllerPermissionMap.AssertMatches(typeof(NightAuditController), new()
    {
        ["CurrentDate"] = "Index",
        ["SearchPaged"] = "Index",
        ["CountByAction"] = "Index",
        ["GetById"] = "Detail",
        ["PreviewClose"] = "CloseDay",
        ["CloseIssues"] = "CloseDay",
        ["CloseDay"] = "CloseDay",
        ["PreviewReopen"] = "ReopenDay",
        ["ReopenIssues"] = "ReopenDay",
        ["ReopenDay"] = "ReopenDay",
        ["PreviewSetDate"] = "SetDate",
        ["SetDateIssues"] = "SetDate",
        ["SetDate"] = "SetDate",
        ["ScanInfo"] = "ScanIndex",
        ["ScanResult"] = "ScanIndex",
        ["ScanIssues"] = "ScanIndex",
        ["Scan"] = "ScanRun",
        ["ScanDay"] = "ScanRun",
        ["ScanExport"] = "ScanExport",
    });
}
