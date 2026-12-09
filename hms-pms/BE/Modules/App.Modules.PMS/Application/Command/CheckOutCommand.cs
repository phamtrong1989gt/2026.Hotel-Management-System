using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Check-out một phòng-đơn (POST CheckOut; K07, F-06-07 R-06-07-5…30). Rời sớm / Ra trong ngày nhận phòng cần quyền ShortenStay + <see cref="EarlyDepartureReason"/>; giờ rời thực sửa TUỲ Ý trong giới hạn (mã EditActualCheckOut bỏ theo dev 2026-12-04 — decisions #101 / #102), lý do <see cref="ActualCheckOutChangeReason"/> tuỳ chọn.</summary>
public class CheckOutCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Phòng đã đọc lúc mở hộp.</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Giờ rời thực người dùng xác nhận (UTC+7); trống ⇒ NGÀY HỆ THỐNG + giờ hiện tại lúc ghi (ĐỔI 2026-12-04 theo dev, decisions #102 mục 4). Giới hạn: không sau giờ nghiệp vụ hiện tại, không trước ngày hệ thống, không trước giờ nhận thực tế (<see cref="ReservationActualTimeRules"/>) — sai ⇒ lỗi ô <c>ActualCheckOutTime</c>; KHÔNG cần mã EditActualCheckOut (R-06-07-7 ĐỔI).</summary>
    public DateTime? ActualCheckOutTime { get; set; }

    /// <summary>Lý do khi giờ rời thực khác giờ mặc định của hộp (≤ 500).</summary>
    public string? ActualCheckOutChangeReason { get; set; }

    /// <summary>Ra trong ngày nhận phòng (0 đêm) — chỉ thuê ngày và ngày hệ thống = ngày nhận (R-06-07-26). Mặc định tắt.</summary>
    public bool SameDayCheckout { get; set; }

    /// <summary>Lý do rút ngày trả (rời sớm / 0 đêm; bắt buộc trong hai trường hợp đó, ≤ 500).</summary>
    public string? EarlyDepartureReason { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
