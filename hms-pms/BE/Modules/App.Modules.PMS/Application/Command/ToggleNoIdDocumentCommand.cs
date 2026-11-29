using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh bật / tắt «Không có giấy tờ» của một dòng khách (POST ToggleNoIdDocument; M06-F09-TOGGLE_NO_ID, R-06-09-23/24). <see cref="NoIdDocument"/> KHÔNG khai mặc định (client bỏ trường ⇒ bị từ chối, bài học #13).</summary>
public class ToggleNoIdDocumentCommand
{
    /// <summary>Dòng khách trong phòng.</summary>
    public int ReservationRoomCustomerId { get; set; }

    /// <summary>Giá trị mới.</summary>
    [Required(ErrorMessage = "Chưa nêu giá trị Không có giấy tờ")]
    public bool? NoIdDocument { get; set; }

    /// <summary>Lý do (tuỳ chọn, ≤ 500; chỉ vào nhật ký).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? Reason { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc (Booked = 1 hoặc Checkin = 3).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
