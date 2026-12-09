using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh hoàn tác MỘT phòng-đơn (ĐỢT 3, A-127): POST UndoCheckIn (K10, F-06-10) · UndoCheckOut (K11, F-06-14) · UndoCancel (K12, F-06-15 — cả Cancel và NoShow).
/// Không chạy theo lô (INV-27). Máy chủ tra <see cref="RequestId"/> TRƯỚC mọi so sánh (R-06-10-11, R-06-14-20, R-06-15-20).
/// </summary>
public class UndoReservationRoomCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc lúc mở hộp (3 Checkin · 4 Checkout · 2 Cancel · 0 NoShow); lệch ⇒ <c>ERR-STATE</c>.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Phòng giao diện đã đọc (bắt buộc khớp ở hoàn tác Check-in / Check-out — R-06-10-9, R-06-14-8; hoàn tác Huỷ / NoShow không so).</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>, không lưu theo RequestId).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Lý do hoàn tác — BẮT BUỘC sau khi cắt khoảng trắng, tối đa 500 ký tự; chỉ ghi nhật ký và sự kiện, không cột riêng (R-06-10-6, R-06-14-4, R-06-15-4).</summary>
    public string? Reason { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại / tải lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
