using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh lưu CẢ MỘT bảng phụ phí trong một giao dịch: tên, «Đang áp dụng» và TOÀN BỘ mốc của cả hai phần «Đến sớm», «Về muộn» (mốc đang có mà vắng trong lệnh = bị xoá).
/// Không có <c>HotelId</c>: khách sạn lấy từ vai trò (A-83).
/// </summary>
public class SaveTicketPriceEALTableCommand
{
    private string _name = string.Empty;

    /// <summary>Id bảng đang sửa; trống hoặc 0 = tạo mới.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Id bảng phụ phí không hợp lệ")]
    public int? Id { get; set; }

    /// <summary>Loại phòng — bắt buộc khi tạo; khi sửa chỉ để đối chiếu (R-04-03-8).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Nhóm đối tác — bắt buộc khi tạo; khi sửa chỉ để đối chiếu (R-04-03-8).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Tên bảng (cắt khoảng trắng). Tạo mới để trống ⇒ máy chủ đặt «{loại phòng} · {nhóm}»; sửa thì bắt buộc (R-04-03-5/6).</summary>
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string? Name { get => _name; set => _name = (value ?? string.Empty).Trim(); }

    /// <summary>Đang áp dụng (R-04-03-9/10/11).</summary>
    [Required(ErrorMessage = "Trạng thái áp dụng không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>Toàn bộ mốc của bảng sau khi lưu (mỗi loại tối đa 25 — giờ 0..24 không trùng).</summary>
    [Required(ErrorMessage = "Thiếu danh sách mốc giờ")]
    [MaxLength(50, ErrorMessage = "Mỗi phần có tối đa 25 mốc giờ")]
    public List<TicketPriceEALTierCommand>? Items { get; set; }

    /// <summary>Mốc khoá lạc quan của bảng lúc mở — bắt buộc khi sửa (A-141, R-04-03-48).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }
}
