using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.RoomChange;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh xem trước kết quả GATE-08 (POST CheckGate; R-02-05-11, R-02-05-36): chạy cổng MỘT lần cho cả tập phòng, KHÔNG ghi gì. FE dùng trước khi xác nhận Sửa (đổi loại / tắt Trạng thái) và trước hàng loạt Đổi loại / Ngừng sử dụng.
/// </summary>
public class RoomGateCheckCommand
{
    /// <summary>Các phòng cần kiểm (1–100, cùng khách sạn; Id khách sạn khác ⇒ 403 cả lệnh).</summary>
    [Required(ErrorMessage = "Cần chọn ít nhất một phòng")]
    public List<int> RoomIds { get; set; } = [];

    /// <summary>Loại thay đổi — bắt buộc.</summary>
    [Required(ErrorMessage = "Loại thay đổi không được để trống")]
    [EnumDataType(typeof(ERoomChangeKind), ErrorMessage = "Loại thay đổi không hợp lệ")]
    public ERoomChangeKind? Kind { get; set; }
}
