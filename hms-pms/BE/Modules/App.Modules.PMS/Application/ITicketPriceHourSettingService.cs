using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ tham số giá giờ của khách sạn đang mở (F-04-02, R-04-02-30…33): đọc và lưu MỘT dòng, không có xoá.</summary>
public interface ITicketPriceHourSettingService
{
    /// <summary>Hàm làm gì: đọc tham số hiện hành, chưa có dòng thì trả mặc định (R-04-02-30). Tham số: <paramref name="ct"/>. Trả về: tham số. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số giá giờ.</returns>
    Task<APIResponse<TicketPriceHourSettingDTO>> GetAsync(CancellationToken ct = default);

    /// <summary>Hàm làm gì: tạo hoặc cập nhật tham số rồi trả cảnh báo mềm (R-04-02-30…33). Tham số: <paramref name="command"/>. Trả về: giá trị mới kèm cảnh báo, hoặc lỗi. Tác dụng phụ: ghi CSDL, nhật ký, EV-22 khi có đổi.</summary>
    /// <param name="command">Hai tham số.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số đã lưu.</returns>
    Task<APIResponse<TicketPriceHourSettingDTO>> SaveAsync(SaveTicketPriceHourSettingCommand command, CancellationToken ct = default);
}
