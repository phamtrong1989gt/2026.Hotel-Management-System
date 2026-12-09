using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh sửa tiêu đề giá giờ: chỉ Tên và công tắc Hoạt động được ghi (R-04-02-8…11).</summary>
public class EditTicketPriceForHourCommand
{
    private string _name = string.Empty;

    /// <summary>Id tiêu đề.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id tiêu đề không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Tên tiêu đề — cắt khoảng trắng đầu / cuối trước khi kiểm (R-04-02-5).</summary>
    [Required(ErrorMessage = "Bạn chưa nhập tên")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name { get => _name; set => _name = (value ?? string.Empty).Trim(); }

    /// <summary>Công tắc Hoạt động — bắt buộc gửi (thiếu không được hiểu là tắt).</summary>
    [Required(ErrorMessage = "Trạng thái hoạt động không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>Chỉ để đối chiếu: khác giá trị đã lưu thì từ chối, không bao giờ ghi (R-04-02-8).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Chỉ để đối chiếu: khác giá trị đã lưu thì từ chối, không bao giờ ghi (R-04-02-8).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>
    /// Mốc của tiêu đề giá giờ lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại
    /// (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; <see cref="CatalogEditStamp"/>).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
