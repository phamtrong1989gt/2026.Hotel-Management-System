using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đổi phòng cho phòng-đơn Checkin (POST ChangeRoom; K06, F-06-06 R-06-06-3…32). KHÔNG mang <c>ExpectedDate</c> (R-06-06-32). Khoá phòng cũ (CMD-05) chưa có ở đợt 2.</summary>
public class ChangeRoomCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phòng mới.</summary>
    [Required(ErrorMessage = "Bạn chưa chọn phòng mới")]
    public int? RoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Phòng đã đọc lúc mở hộp.</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Thuê ngày + khác loại: BẮT BUỘC — 0 giữ giá đã bán (lựa chọn mặc định của hộp, FE luôn gửi) · 1 tính lại theo loại mới; thiếu ⇒ lỗi ô «Chọn cách tính giá» (lessons #13, A-146). Cùng loại / thuê giờ: bỏ qua.</summary>
    [Range(0, 1, ErrorMessage = "Cách tính giá chỉ nhận 0 hoặc 1")]
    public int? PriceMode { get; set; }

    /// <summary>Lý do đổi phòng (bắt buộc, ≤ 500).</summary>
    public string? Reason { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
