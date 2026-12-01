using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Bảng quyền của <c>FolioController</c> (R67; A-110 mục 8): đọc ⇒ <c>Index</c> / <c>Detail</c>; ghi ⇒ quyền RIÊNG theo tệp luồng §3 (SavePageInfo · ClearPageInfo · PostService · AdjustPartial · PostCompensation · PostDiscount · PostPayment · CancelTransaction); lưu cấu hình F-08-10 ⇒ <c>Edit</c> (Create và Edit chung Edit — bài học #28).</summary>
public sealed class FolioControllerPermissionTests
{
    [Fact]
    public void BangQuyen_Folio() => ControllerPermissionMap.AssertMatches(typeof(FolioController), new()
    {
        ["GetFolio"] = "Index",
        ["SearchTransactions"] = "Index",
        ["SearchBills"] = "Index",
        ["GetPostContext"] = "Index",
        ["GetPageInfo"] = "Index",
        ["GetSetting"] = "Index",
        ["GetTransaction"] = "Detail",                  // M2 chi tiết giao dịch
        ["SavePageInfo"] = "SavePageInfo",
        ["ClearPageInfo"] = "ClearPageInfo",
        ["PostService"] = "PostService",                // K13
        ["AdjustPartial"] = "AdjustPartial",
        ["PostCompensation"] = "PostCompensation",
        ["PostDiscount"] = "PostDiscount",
        ["PostPayment"] = "PostPayment",                // K15
        ["CancelTransaction"] = "CancelTransaction",    // K16
        ["SaveSetting"] = "Edit",                       // F-08-10 (R67)
        // ── ĐỢT 2 (A-111): quyền RIÊNG, nhạy cảm khai default: deny ở script SSO ──
        ["MoveTransaction"] = "MoveTransaction",        // K17 (chuyển trang / chuyển Folio: MỘT quyền)
        ["ReceiptView"] = "ReceiptView",                // F-08-07 xem phiếu
        ["ReceiptPrint"] = "ReceiptPrint",              // F-08-07 ghi nhận lần in (một dòng nhật ký)
        ["CheckoutCondition"] = "CheckoutCondition",    // F-08-09 khối Điều kiện trả phòng
        ["PostPaymentOnBehalf"] = "PostPaymentOnBehalf",
        ["PostPaymentAllBills"] = "PostPaymentAllBills",
        ["ReplaceTransaction"] = "ReplaceTransaction",  // K18
    });
}
