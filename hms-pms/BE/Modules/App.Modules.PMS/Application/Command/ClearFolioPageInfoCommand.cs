using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh xoá thông tin khách của MỌI bill của một đơn (POST ClearPageInfo; XF-24, R-08-01-27, TX-27): lý do bắt buộc. Không mang <c>RequestId</c> (xoá lặp an toàn — lệnh sau thấy đơn không còn dòng và bị chặn) [AI-PROPOSED theo mục «Còn mở» của F-08-01].</summary>
public class ClearFolioPageInfoCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Lý do (1..500 ký tự sau khi cắt khoảng trắng).</summary>
    public string? Reason { get; set; }
}
