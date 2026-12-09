using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh GÁN / ĐỔI dịch vụ cho một mã cấu hình (R-02-12-2…9). <see cref="HotelId"/> là LỰA CHỌN (A-88), KHÔNG phải giá trị tin cậy: máy chủ kiểm thuộc tập khách sạn được phép (hiện = khách sạn của vai trò), khác ⇒ 403;
/// bản ghi luôn mang <c>HotelId</c> của ngữ cảnh khách sạn. Hai ô còn lại nullable + <c>[Required]</c> (thiếu ⇒ REQUIRED, không mặc định).
/// </summary>
public class SaveHotelServiceBindingCommand
{
    /// <summary>Khách sạn đã chọn ở ô lọc (tuỳ chọn; trống = khách sạn của vai trò).</summary>
    public int? HotelId { get; set; }

    /// <summary>Mã cấu hình — một trong bảy mã cố định (R-02-12-2).</summary>
    [Required(ErrorMessage = "Mã cấu hình không được để trống")]
    [MaxLength(20, ErrorMessage = "Mã cấu hình tối đa 20 ký tự")]
    public string? BindingCode { get; set; }

    /// <summary>Dịch vụ được gán (R-02-12-4…8).</summary>
    [Required(ErrorMessage = "Dịch vụ không được để trống")]
    public int? ServiceId { get; set; }

    /// <summary>
    /// Dịch vụ người dùng ĐANG THẤY ở dòng lúc mở hộp Gán / Đổi (<c>HotelServiceBindingDTO.ServiceId</c>; <c>null</c> = dòng đang «Chưa gán»). Máy chủ so với dịch vụ đang gán TRONG giao dịch ghi:
    /// lệch (người khác vừa Gán / Đổi / Bỏ gán) ⇒ ERR-STATE «đã được người khác thay đổi», KHÔNG ghi — giao diện nạp lại bảng (dev chốt theo đề xuất reviewer 2026-12-03, A-142; decisions #5).
    /// KHÔNG <c>[Required]</c> vì <c>null</c> mang nghĩa; client bỏ trường ⇒ coi như «đang trống» ⇒ dòng đã gán bị từ chối (an toàn, không đè).
    /// </summary>
    public int? ExpectedServiceId { get; set; }
}
