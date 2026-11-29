using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh THÊM tiêu đề phụ phí đến sớm / về muộn (F-04-03). KHÔNG mang <c>HotelId</c> (máy chủ gán từ vai trò) và KHÔNG mang <c>IsActive</c>: tiêu đề mới luôn tắt, giá trị client gửi bị bỏ (R-04-03-9).
/// </summary>
public class CreateTicketPriceEALCheckInCommand
{
    private string _name = string.Empty;

    /// <summary>Loại phòng của khách sạn đang mở — bắt buộc khi thêm, không đổi sau đó (R-04-03-2/7/8).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn loại phòng")]
    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng không hợp lệ")]
    public int? RoomTypeId { get; set; }

    /// <summary>Nhóm nguồn khách của khách sạn đang mở — bắt buộc khi thêm, không đổi sau đó (R-04-03-2/7/8).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn nhóm nguồn khách")]
    [Range(1, int.MaxValue, ErrorMessage = "Nhóm nguồn khách không hợp lệ")]
    public int? PartnerGroupId { get; set; }

    /// <summary>Tên tiêu đề — cắt khoảng trắng đầu / cuối khi gán, bắt buộc, ≤ 200 (R-04-03-5).</summary>
    [Required(ErrorMessage = "Bạn chưa nhập tên")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name { get => _name; set => _name = (value ?? string.Empty).Trim(); }
}
