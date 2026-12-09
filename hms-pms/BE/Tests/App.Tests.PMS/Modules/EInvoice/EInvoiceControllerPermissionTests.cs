using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Bảng quyền R67 / R74 của <c>EInvoiceController</c> (module #34; DEV CHỐT 7, A-144 — tên theo tệp luồng §3): đọc Index / Detail / Export; K37 CreateDraft (+ thao tác con A-18) · K38 DeleteDraft · K39 Sign ·
/// K40 Issue (+ thử lại, đối soát, ký và phát hành [AI-PROPOSED]) · K41 CancelSigned · K42 CancelIssued. KHÔNG Create / Edit / Delete chuẩn, KHÔNG Import.
/// </summary>
public sealed class EInvoiceControllerPermissionTests
{
    [Fact]
    public void BangQuyen_EInvoice() => ControllerPermissionMap.AssertMatches(typeof(EInvoiceController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetContext"] = "Index",
        ["SearchBills"] = "Index",
        ["GetById"] = "Detail",
        ["Export"] = "Export",
        ["PrepareDraft"] = "CreateDraft",
        ["SearchBuyers"] = "CreateDraft",
        ["CreateDraft"] = "CreateDraft",          // K37
        ["EditDraft"] = "CreateDraft",            // thao tác con K37 (A-18)
        ["Validate"] = "CreateDraft",
        ["LoadIdCard"] = "CreateDraft",
        ["PreviewDraft"] = "CreateDraft",
        ["DeleteDraft"] = "DeleteDraft",          // K38
        ["Sign"] = "Sign",                        // K39
        ["SignIssue"] = "Issue",                  // [AI-PROPOSED] decisions #13
        ["Issue"] = "Issue",                      // K40 + Thử lại
        ["Reconcile"] = "Issue",                  // thao tác con K40
        ["CancelSigned"] = "CancelSigned",        // K41
        ["CreateAdjustment"] = "CreateDraft",     // K37 nháp điều chỉnh
        ["CreateReplacement"] = "CreateDraft",    // K37 nháp thay thế
        ["EditAdjustment"] = "CreateDraft",
        ["CancelIssued"] = "CancelIssued",        // K42
    });
}
