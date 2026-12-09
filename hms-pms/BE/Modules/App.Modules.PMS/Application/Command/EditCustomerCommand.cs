using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa khách (PUT Edit) — thay TOÀN PHẦN mười hai ô nhập (<see cref="CustomerInputCommand"/>): ô tuỳ chọn gửi trống là xoá giá trị. Không sửa <c>HotelId</c> / cờ ẩn danh / gộp / <c>IdDocRevision</c>.
/// </summary>
public class EditCustomerCommand : CustomerInputCommand
{
    /// <summary>Id khách.</summary>
    [Range(1, int.MaxValue, ErrorMessage = CustomerRules.RequiredMessage)]
    public int Id { get; set; }

    /// <summary>Khách sạn giao diện đang XEM — chỉ để đối chiếu (403 khi khác).</summary>
    public int? HotelId { get; set; }

    /// <summary>
    /// Mốc của hồ sơ lúc mở hộp (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c> — <see cref="CatalogEditStamp"/>); lệch ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), không ghi (R-03-03-32).
    /// <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối, không mặc định (Dev chốt theo đề xuất reviewer 2026-12-03, A-142).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>true = người dùng đã chọn «Vẫn lưu» ở hộp cảnh báo trùng (R-03-03-31).</summary>
    public bool? ConfirmWarnings { get; set; }
}
