using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Nghiệp vụ tham số gửi thông báo của khách sạn đang mở (MOD-14 · F-14-03, module #44): xem và Lưu. Khách sạn LUÔN suy từ vai trò (A-83).
/// </summary>
public interface INotificationSettingService : IService<NotificationHotelSetting>
{
    /// <summary>
    /// Hàm làm gì: tham số hiện hành của khách sạn đang mở; chưa có hàng ⇒ giá trị mặc định (R-14-03-21). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: tham số, hoặc «Dữ liệu không tồn tại» khi khách sạn không còn. Tác dụng phụ: chỉ đọc (không tạo hàng).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số hiện hành.</returns>
    Task<APIResponse<NotificationSettingDTO>> GetSettingAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: Lưu chín tham số (tạo hàng ở lần Lưu đầu) kèm nhật ký, sau khi qua khoảng giá trị, kiểm chéo chặn và các cảnh báo phải xác nhận (R-14-03-21…32). Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/> — token huỷ.
    /// Trả về: tham số sau khi ghi; lỗi dưới đúng ô; lỗi kiểm chéo; hoặc <c>CONFIRM_REQUIRED</c> kèm cảnh báo (không ghi). Tác dụng phụ: một giao dịch ghi hàng tham số + nhật ký.
    /// </summary>
    /// <param name="model">Lệnh Lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Lưu.</returns>
    Task<APIResponse<NotificationSettingSaveResultDTO>> Edit(EditNotificationSettingCommand model, CancellationToken ct = default);
}
