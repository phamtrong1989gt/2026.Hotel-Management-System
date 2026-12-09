using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh K51 «Ghi khiếu nại» (POST CreateComplaint; F-13-01 R-13-01-3…16). KHÔNG có <c>HotelId</c> / <c>Status</c> / <c>RoomId</c> / <c>DateSystem</c> (máy chủ gán). <see cref="Severity"/> nullable + <c>[Required]</c> (bài học #13).
/// Các ô khác nullable, KHÔNG <c>[Required]</c> để dịch vụ trả đúng câu dưới ô.
/// </summary>
public class CreateComplaintCommand
{
    /// <summary>Đơn đặt phòng của khách sạn đang mở (bắt buộc — R-13-01-4).</summary>
    public int? ReservationId { get; set; }

    /// <summary>Phòng-đơn liên quan (tuỳ chọn; phải thuộc đơn — R-13-01-10).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Loại khiếu nại đang Sử dụng (bắt buộc — R-13-01-7).</summary>
    public int? ComplaintCategoryId { get; set; }

    /// <summary>Mức độ 0 Thấp · 1 Trung bình · 2 Cao (bắt buộc, không mặc định — R-13-01-9).</summary>
    [Required(ErrorMessage = "Mức độ không hợp lệ")]
    public EComplaintSeverity? Severity { get; set; }

    /// <summary>Mô tả 1–2000 ký tự sau khi cắt (R-13-01-11).</summary>
    public string? Description { get; set; }

    /// <summary>Cờ «Vẫn ghi» sau cảnh báo trùng (R-13-01-15) — chỉ là đầu vào, không lưu.</summary>
    public bool? ConfirmDuplicate { get; set; }

    /// <summary>Mã ý định do giao diện sinh MỘT lần (DC-08, R-13-01-20).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
