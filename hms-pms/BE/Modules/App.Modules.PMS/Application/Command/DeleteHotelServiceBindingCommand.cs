using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số BỎ GÁN một mã cấu hình (query string của <c>DELETE DeleteBinding/{bindingCode}</c>): <see cref="HotelServiceBindingBoardCommand.HotelId"/> (LỰA CHỌN — A-88) + <see cref="ExpectedServiceId"/> — dịch vụ người dùng ĐANG THẤY ở dòng đó.
/// Lệch với dịch vụ đang gán (người khác vừa Đổi) ⇒ ERR-STATE «đã được người khác thay đổi», KHÔNG xoá (dev chốt theo đề xuất reviewer 2026-12-03, A-142; HotelServiceBinding decisions #5).
/// </summary>
public class DeleteHotelServiceBindingCommand : HotelServiceBindingBoardCommand
{
    /// <summary>Dịch vụ đang gán mà giao diện thấy lúc bấm «Bỏ gán» (<c>HotelServiceBindingDTO.ServiceId</c> của dòng). <c>int?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (bỏ gán phải biết mình xoá cái gì).</summary>
    [Required(ErrorMessage = "Thiếu dịch vụ đang gán của dòng — hãy tải lại rồi làm lại")]
    public int? ExpectedServiceId { get; set; }
}
