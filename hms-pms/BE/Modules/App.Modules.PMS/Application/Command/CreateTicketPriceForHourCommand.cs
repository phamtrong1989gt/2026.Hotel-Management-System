using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh thêm tiêu đề giá giờ (R-04-02-5…9). Không mang <c>IsActive</c>: máy chủ luôn ghi false.</summary>
public class CreateTicketPriceForHourCommand
{
    private string _name = string.Empty;

    /// <summary>Loại phòng của khách sạn đang mở (R-04-02-2/7).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn loại phòng")]
    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng không hợp lệ")]
    public int? RoomTypeId { get; set; }

    /// <summary>Nhóm nguồn khách của khách sạn đang mở (R-04-02-2/7).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn nhóm nguồn khách")]
    [Range(1, int.MaxValue, ErrorMessage = "Nhóm nguồn khách không hợp lệ")]
    public int? PartnerGroupId { get; set; }

    /// <summary>Tên tiêu đề — cắt khoảng trắng đầu / cuối trước khi kiểm (R-04-02-5).</summary>
    [Required(ErrorMessage = "Bạn chưa nhập tên")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name { get => _name; set => _name = (value ?? string.Empty).Trim(); }
}
