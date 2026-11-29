using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Danh sách mốc của MỘT tiêu đề, MỘT loại (mỗi tab một bảng — R-04-03-27, R88): sắp Giờ tăng dần, cỡ trang mặc định 50 (lớn hơn tối đa 25 mốc mỗi loại).</summary>
public class TicketPriceEALCheckInItemSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tiêu đề cha — bắt buộc, phải thuộc khách sạn đang mở (R-04-03-21).</summary>
    [Required(ErrorMessage = "Tiêu đề phụ phí không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tiêu đề phụ phí không hợp lệ")]
    public int? TicketPriceEALCheckInId { get; set; }

    /// <summary>Loại mốc của bảng đang xem — bắt buộc (R-04-03-14/27).</summary>
    [Required(ErrorMessage = "Loại mốc không được để trống")]
    [EnumDataType(typeof(ETicketPriceEALCheckInItemType), ErrorMessage = "Loại mốc không hợp lệ")]
    public ETicketPriceEALCheckInItemType? Type { get; set; }
}
