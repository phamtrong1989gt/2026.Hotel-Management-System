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
        ["GetOrderSummaries"] = "Index",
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
        ["SplitPayment"] = "MoveTransaction",           // «Chia cho các phòng»: tiền không vào / ra, dùng chung quyền chuyển
        ["ReceiptView"] = "ReceiptView",                // F-08-07 xem phiếu
        ["ReceiptPrint"] = "ReceiptPrint",              // F-08-07 ghi nhận lần in (một dòng nhật ký)
        ["CheckoutCondition"] = "CheckoutCondition",    // F-08-09 khối Điều kiện trả phòng
        ["PostPaymentOnBehalf"] = "PostPaymentOnBehalf",
        ["PostPaymentAllBills"] = "PostPaymentAllBills",
        // ── ĐỢT 3 (A-136): tệp partial FolioController.Ops.cs ──
        ["AmountPreview"] = "Index",                  // xem trước tiền MỘT dòng (chỉ đọc) — khối tóm tắt tiền của hộp chọn dịch vụ (dev 2026-12-03)
        ["RoomChargePreview"] = "PostRoomCharge",       // K14 xem trước (chỉ đọc) dùng chung quyền K14
        ["PostRoomCharge"] = "PostRoomCharge",          // K14
        ["PostServiceByRoom"] = "PostService",          // M7 — thao tác con của K13 (R-08-02-31)
        ["Adjust"] = "Adjust",                          // K19, nhạy cảm (default: deny)
        ["ReceiptPdf"] = "ReceiptPrint",                // phiếu ra PDF: ghi lần in; quyền xem phiếu đòi THÊM (test dưới)
    });

    [Fact]
    public void ReceiptPdf_DoiThemQuyenXemPhieu()
        => typeof(FolioController).GetMethod(nameof(FolioController.ReceiptPdf))!
            .GetCustomAttributes(typeof(RequireAlsoPermissionAttribute), false)
            .Cast<RequireAlsoPermissionAttribute>().Should().ContainSingle().Which.Action.Should().Be("ReceiptView", "tệp trả về nội dung phiếu nên phải qua cả quyền xem");
}
