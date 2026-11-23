using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA mức thuế phí (F-02-13, EDIT) — KHÔNG có <c>HotelId</c> (bất biến — R-02-13-1). Ba trường <see cref="Type"/> / <see cref="Percentage"/> / <see cref="Status"/> là kiểu «chưa chọn» (<c>?</c> + <c>[Required]</c>) và KHÔNG có giá trị mặc định
/// (lessons #13, probe <c>edit-command-bool-default</c>): client bỏ trường ⇒ lỗi, KHÔNG lặng lẽ đổi Loại / bật lại mức đang Ngừng sử dụng. FE LUÔN gửi đủ ba trường.
/// </summary>
public class EditTaxAndServiceChargeCommand
{
    /// <summary>Id mức cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id mức thuế phí không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Loại mức — bắt buộc, KHÔNG mặc định (R-02-13-2); mức mặc định của khách sạn ⇒ không đổi (R-02-13-10).</summary>
    [Required(ErrorMessage = "Loại không được để trống")]
    public ETaxServiceChargeType? Type { get; set; }

    /// <summary>Số phần trăm — bắt buộc; miền theo <see cref="Type"/> (R-02-13-3/4); mức mặc định của khách sạn ⇒ không đổi.</summary>
    [Required(ErrorMessage = "Mức (%) không được để trống")]
    public decimal? Percentage { get; set; }

    /// <summary>Trạng thái — bắt buộc, KHÔNG mặc định; mức mặc định của khách sạn ⇒ không tắt (R-02-13-10).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }
}
