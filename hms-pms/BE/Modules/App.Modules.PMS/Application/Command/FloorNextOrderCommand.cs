using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số của <c>GetNextOrder</c> (GET, query string — PRD 5.4, R-02-03-9): khu vực đang chọn trong hộp THÊM; Thứ tự điền sẵn tính THEO KHU VỰC đó. Không có tham số <c>HotelId</c> (khách sạn suy từ vai trò — A-83).
/// </summary>
public class FloorNextOrderCommand
{
    /// <summary>Khu vực đang chọn — BẮT BUỘC (chưa chọn khu vực thì giao diện không gọi); Id của khách sạn khác ⇒ 403, Id không còn ⇒ «Dữ liệu không tồn tại» (A-84 mục 3).</summary>
    [Required(ErrorMessage = "Khu vực không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khu vực không hợp lệ")]
    public int? ZoneId { get; set; }
}
