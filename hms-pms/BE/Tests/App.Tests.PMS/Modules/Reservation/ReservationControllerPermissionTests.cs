using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// GATE kiến trúc chuẩn của module Đặt phòng (R67 — «mỗi action đúng MỘT quyền»; F-06-01/02/03/05/09): Index · Detail · Export · Create (K01) · AssignRoom (K04) · CheckIn (K05) · ManageGuest (F-06-09).
/// Thêm action không khai ở bảng này ⇒ đỏ; KHÔNG có Edit / Delete / Import / hàng loạt ở đợt 1.
/// </summary>
public sealed class ReservationControllerPermissionTests
{
    [Fact]
    public void BangQuyen_Reservation() => ControllerPermissionMap.AssertMatches(typeof(ReservationController), new()
    {
        ["SearchPaged"] = "Index",
        ["GetById"] = "Detail",
        ["GetOverdueHoldCount"] = "Index",
        ["SearchRooms"] = "Detail",
        ["GetRoomCounts"] = "Detail",
        ["GetRoomPrices"] = "Detail",
        ["GetRoomGuests"] = "Detail",
        ["GetHighlightedGuests"] = "Detail",
        ["ExportRooms"] = "Export",
        ["GetFormContext"] = "Index",
        ["SearchPartners"] = "Index",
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
    });
}
