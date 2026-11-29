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

    /// <summary>Mốc <c>UpdatedDate</c> lúc mở hộp (trống nếu hồ sơ chưa từng sửa); lệch ⇒ ERR-STATE, không ghi (R-03-03-32).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>true = người dùng đã chọn «Vẫn lưu» ở hộp cảnh báo trùng (R-03-03-31).</summary>
    public bool? ConfirmWarnings { get; set; }
}
