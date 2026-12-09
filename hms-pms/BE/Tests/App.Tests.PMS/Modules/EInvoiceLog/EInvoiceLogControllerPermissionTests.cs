using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.EInvoiceLog;

/// <summary>
/// Bảng quyền R67 / R74 của <c>EInvoiceLogController</c> (module #35; DEV CHỐT 3, A-147): Index (danh sách + đếm + ngữ cảnh) · Detail · LogIndex · ViewPayload (mặc định KHÔNG cấp — R-09-06-3) · Locks.
/// CHỈ ĐỌC: KHÔNG Create / Edit / Delete / Export / Import (R-09-06-2, DEV CHỐT 4) — bảng khớp ĐÚNG tập hành động nên thêm action ghi sẽ đỏ.
/// </summary>
public sealed class EInvoiceLogControllerPermissionTests
{
    [Fact]
    public void BangQuyen_EInvoiceLog() => ControllerPermissionMap.AssertMatches(typeof(EInvoiceLogController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetContext"] = "Index",
        ["GetById"] = "Detail",
        ["LogSearchPaged"] = "LogIndex",
        ["ViewPayload"] = "ViewPayload",
        ["SearchLocks"] = "Locks",
    });
}
