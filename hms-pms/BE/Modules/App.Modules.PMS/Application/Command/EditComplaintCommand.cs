using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh «Sửa khiếu nại» (POST Edit; F-13-01 R-13-01-7…13, 17…19). Gửi ĐỦ năm trường sửa được (bài học #13 / #20); <c>Status</c>, <c>AssignedUserId</c>, cột giao dịch KHÔNG sửa ở đây (R-13-01-17).
/// </summary>
public class EditComplaintCommand : ComplaintStateCommand
{
    /// <summary>Đơn (đổi được chỉ khi hai cột giao dịch trống — R-13-01-18).</summary>
    public int? ReservationId { get; set; }

    /// <summary>Phòng-đơn liên quan (tuỳ chọn).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Loại khiếu nại (đổi sang loại khác thì loại mới phải đang Sử dụng).</summary>
    public int? ComplaintCategoryId { get; set; }

    /// <summary>Mức độ (bắt buộc).</summary>
    [Required(ErrorMessage = "Mức độ không hợp lệ")]
    public EComplaintSeverity? Severity { get; set; }

    /// <summary>Mô tả 1–2000 ký tự sau khi cắt.</summary>
    public string? Description { get; set; }
}
