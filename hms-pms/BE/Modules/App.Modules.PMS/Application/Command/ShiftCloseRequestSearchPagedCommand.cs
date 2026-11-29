using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm kiếm phân trang yêu cầu đóng ca (GET SearchCloseRequests; M8; R-10-03-17 / 18 / 20): mặc định (giao diện) lọc Chờ duyệt, sắp <c>CreatedDate</c> tăng dần; <see cref="ShiftId"/> để mở từ vướng Đóng ngày NA-08.</summary>
public class ShiftCloseRequestSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc trạng thái (0 Chờ duyệt · 1 Đã duyệt · 2 Từ chối · 3 Đã rút); trống = tất cả.</summary>
    public byte? Status { get; set; }

    /// <summary>Lọc đúng yêu cầu của một ca.</summary>
    public int? ShiftId { get; set; }
}
