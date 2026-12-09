using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA tiêu đề phụ phí đến sớm / về muộn (F-04-03): chỉ đổi Tên và công tắc Hoạt động. <see cref="RoomTypeId"/> / <see cref="PartnerGroupId"/> tuỳ chọn, CHỈ để máy chủ đối chiếu — khác giá trị đã lưu thì bị từ chối (R-04-03-8).
/// </summary>
public class EditTicketPriceEALCheckInCommand
{
    private string _name = string.Empty;

    /// <summary>Id tiêu đề cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id tiêu đề không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Tên tiêu đề — cắt khoảng trắng đầu / cuối khi gán, bắt buộc, ≤ 200 (R-04-03-5).</summary>
    [Required(ErrorMessage = "Bạn chưa nhập tên")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name { get => _name; set => _name = (value ?? string.Empty).Trim(); }

    /// <summary>Công tắc Hoạt động — BẮT BUỘC gửi (không mặc định: bỏ trường sẽ lặng lẽ tắt tiêu đề đang bật) (R-04-03-10/11).</summary>
    [Required(ErrorMessage = "Trạng thái hoạt động không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>Loại phòng đang hiện trên hộp (tuỳ chọn) — khác giá trị đã lưu ⇒ từ chối (R-04-03-8).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Nhóm nguồn khách đang hiện trên hộp (tuỳ chọn) — khác giá trị đã lưu ⇒ từ chối (R-04-03-8).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>
    /// Mốc của tiêu đề phụ phí lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại
    /// (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; <see cref="CatalogEditStamp"/>).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
