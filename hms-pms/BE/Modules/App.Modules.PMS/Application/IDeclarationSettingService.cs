using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Nghiệp vụ cấu hình khai báo lưu trú của khách sạn đang mở (MOD-07 · F-07-05, module #36): xem, Lưu, ba số khách theo loại. Khách sạn LUÔN suy từ vai trò (A-83).
/// </summary>
public interface IDeclarationSettingService : IService<StayDeclarationSetting>
{
    /// <summary>
    /// Hàm làm gì: cấu hình hiện hành của khách sạn đang mở; chưa có hàng ⇒ giá trị mặc định (R-07-05-3). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: cấu hình, hoặc «Dữ liệu không tồn tại» khi khách sạn không còn. Tác dụng phụ: chỉ đọc (không tạo hàng).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cấu hình hiện hành.</returns>
    Task<APIResponse<DeclarationSettingDTO>> GetSettingAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: Lưu bảy tham số (tạo hàng ở lần Lưu đầu) kèm nhật ký, chống gửi trùng bằng <c>RequestId</c> (R-07-05-3, 18…21). Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/> — token huỷ.
    /// Trả về: cấu hình sau khi ghi; kết quả CŨ khi cùng <c>RequestId</c> đã Thành công; hoặc lỗi dưới đúng ô. Tác dụng phụ: một giao dịch ghi hàng cấu hình + nhật ký + <c>CommandRequest</c>.
    /// </summary>
    /// <param name="model">Lệnh Lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Lưu.</returns>
    Task<APIResponse<DeclarationSettingSaveResultDTO>> Edit(EditDeclarationSettingCommand model, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: ba số khách theo loại và quốc tịch nội tệ của khách sạn đang mở (R-07-05-12 / 16 / 17). Tham số: <paramref name="ct"/> — token huỷ. Trả về: ba số + quốc tịch. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba số khách theo loại.</returns>
    Task<APIResponse<DeclarationSettingGuestKindCountsDTO>> GetGuestKindCountsAsync(CancellationToken ct = default);
}
