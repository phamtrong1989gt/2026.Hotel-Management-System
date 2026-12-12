using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// GATE kiến trúc chuẩn của module Đặt phòng (R67 — «mỗi action đúng MỘT quyền»; F-06-01/02/03/05/09): Index · Detail · Export · Create (K01) · AssignRoom (K04) · CheckIn (K05) · ManageGuest (F-06-09).
/// ĐỢT 2 (A-113): thêm 16 action. ĐỢT 3 (A-127): thêm 4 action hoàn tác. Thêm action không khai ở bảng này ⇒ đỏ; KHÔNG có Delete / Import / hàng loạt.
/// </summary>
public sealed class ReservationControllerPermissionTests
{
    [Fact]
    public void BangQuyen_Reservation() => ControllerPermissionMap.AssertMatches(typeof(ReservationController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                   // dev 2026-12-03: hàng chip LỐI TẮT của danh sách — quyền như SearchPaged
        ["Export"] = "Export",                 // dev 2026-12-03 (decisions #94.2 mục E): xuất Excel danh sách đơn theo bộ lọc
        ["GetById"] = "Detail",
        ["GetOverdueHoldCount"] = "Index",
        ["SearchRooms"] = "Detail",
        ["GetRoom"] = "Detail",              // A-146: một phòng-đơn theo Id — quyền như SearchRooms
        ["GetRoomCounts"] = "Detail",
        ["GetRoomPrices"] = "Detail",
        ["GetRoomGuests"] = "Detail",
        ["GetHighlightedGuests"] = "Detail",
        ["ExportRooms"] = "Export",
        ["GetFormContext"] = "Index",
        ["SearchPartners"] = "Index",
        ["SearchPartnerGroups"] = "Index",    // A-146: ô chọn nhóm nguồn khách — quyền như SearchPartners
        ["SearchCustomers"] = "Index",
        ["GetAvailability"] = "Index",
        ["GetPriceQuote"] = "Index",
        ["CreateReservation"] = "Create",       // K01 — quyền RIÊNG (action chuẩn Create bị R67 ép về Edit)
        ["GetEmptyRooms"] = "Detail",
        ["AssignRoom"] = "AssignRoom",          // K04
        ["GetCheckInPrecheck"] = "Detail",
        ["CheckIn"] = "CheckIn",                // K05
        ["AddGuest"] = "ManageGuest",           // F-06-09
        ["AddNewGuest"] = "ManageGuest",
        ["UpdateGuestTime"] = "ManageGuest",
        ["RemoveGuest"] = "ManageGuest",
        ["ToggleNoIdDocument"] = "ManageGuest",
        // ĐỢT 2 (A-113) — tên quyền theo tệp luồng §3 (K03 AddRoom · K06 ChangeRoom · K07 CheckOut · K08 Cancel · K09 NoShow) + thao tác con / nhạy cảm của F-06-04, F-06-08
        ["Edit"] = "Edit",
        ["ConfirmHold"] = "Edit",                // R-06-04-24: kế thừa quyền Edit
        ["AddRoom"] = "AddRoom",
        ["EditRoom"] = "EditRoom",
        ["ChangePriceGroup"] = "ChangePriceGroup",
        ["ChangePartner"] = "ChangePartner",
        ["ChangeRoomType"] = "ChangeRoomType",
        ["GetMoveRooms"] = "Detail",
        ["GetRoomMoves"] = "Detail",
        ["ChangeRoom"] = "ChangeRoom",
        ["GetCheckOutPrecheck"] = "Detail",
        ["CheckOut"] = "CheckOut",
        ["GetCancelPrecheck"] = "Detail",
        ["Cancel"] = "Cancel",
        ["NoShow"] = "NoShow",
        ["ChargeCancelFee"] = "ChargeCancelFee",
        // ĐỢT 3 (A-127) — tệp luồng §3 K10 UndoCheckIn · K11 UndoCheckOut · K12 UndoCancel; hộp hoàn tác đọc bằng Detail
        ["GetUndoPrecheck"] = "Detail",
        ["UndoCheckIn"] = "UndoCheckIn",
        ["UndoCheckOut"] = "UndoCheckOut",
        ["UndoCancel"] = "UndoCancel",
        // ĐỢT 4 (A-137) — F-06-11 / 12 / 13; Tiếp tục kế thừa quyền Chạy lô (CR-13); xem kết quả MỘT lô bằng quyền tab nhật ký; tệp mẫu / tải lên / xem trước một quyền
        ["BatchPreview"] = "BatchPreview",
        ["BatchRun"] = "BatchRun",
        ["BatchRetry"] = "BatchRetry",
        ["BatchResume"] = "BatchRun",
        ["BatchLog"] = "BatchLog",
        ["GetBatch"] = "BatchLog",
        ["SuggestRooms"] = "SuggestRooms",
        ["ImportGuestsTemplate"] = "ImportGuestsPreview",
        ["ImportGuestsUpload"] = "ImportGuestsPreview",
        ["ImportGuestsPreview"] = "ImportGuestsPreview",
        ["ImportGuestsApply"] = "ImportGuestsApply",
        // Hộp chi tiết đơn thiết kế lại 2026-12-03 (UI-06-01-13 / -14): đọc theo Detail; sửa giá theo đêm quyền riêng EditRoomPrice (xem trước cùng quyền)
        ["GetPriceGrid"] = "Detail",
        ["PreviewRoomPrices"] = "EditRoomPrice",
        ["EditRoomPrices"] = "EditRoomPrice",
        ["GetMoneySummary"] = "Detail",
        ["GetTransactions"] = "Detail",
        ["GetHistory"] = "Detail",
        // Hộp vệ tinh nhóm B (dev chốt 2026-12-03): xem trước thao tác nhạy cảm đọc bằng Detail; ô chọn khách có số giấy tờ đầy đủ chỉ quyền ManageGuest (D90)
        ["PreviewChange"] = "Detail",
        ["SearchGuestCustomers"] = "ManageGuest",
        // decisions #133: cùng tra cứu, từ khoá trong thân POST (số giấy tờ không lên URL) — phải cùng quyền với đường GET
        ["SearchGuestCustomersByBody"] = "ManageGuest",
    });
}
