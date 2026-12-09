using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Lý do một phòng nằm ở nhóm «Phòng ngoài tập cho thuê còn đơn mở» của Sơ đồ phòng (MOD-05 · R-05-01-37, R-05-02-32): phòng không thuộc tập hiển thị nhưng còn phòng-đơn Booked hoặc Checkin. Chỉ để xem và mở đơn.
/// </summary>
public enum ERoomPlanOutOfSetReason : byte
{
    /// <summary>Phòng đã ngừng sử dụng, cần xếp lại.</summary>
    [Display(Name = "Phòng đã ngừng sử dụng, cần xếp lại")]
    Inactive = 0,

    /// <summary>Phòng thuộc khu vực không cho thuê (Kitchen, SPA, Other), cần xếp lại.</summary>
    [Display(Name = "Phòng thuộc khu vực không cho thuê, cần xếp lại")]
    NonHotelZone = 1,
}
