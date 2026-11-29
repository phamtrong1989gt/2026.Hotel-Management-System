using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Tham số gửi thông báo của khách sạn (<see cref="NotificationHotelSetting"/>; MOD-14 · F-14-03, module #44) — route <c>api/main/NotificationSetting</c>, 2 endpoint: xem (Index) · Lưu (Edit).
/// KHÔNG danh sách, KHÔNG xoá, KHÔNG hàng loạt, KHÔNG Xuất / Nhập Excel, KHÔNG cấu hình nhà cung cấp (A-101). <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào — máy chủ suy từ vai trò (A-83, R-14-03-1).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class NotificationSettingController : BaseController<NotificationHotelSetting, INotificationSettingService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ tham số gửi thông báo. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ tham số gửi thông báo.</param>
    public NotificationSettingController(INotificationSettingService service) : base(service)
    {
    }

    /// <summary>Tham số hiện hành của khách sạn đang mở kèm giá trị mặc định (R-14-03-21).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetSetting")]
    public async Task<APIResponse<NotificationSettingDTO>> GetSetting(CancellationToken ct)
        => await Service.GetSettingAsync(ct);

    /// <summary>Lưu chín tham số (tạo hàng ở lần Lưu đầu); cảnh báo chưa xác nhận thì trả cảnh báo và không ghi (R-14-03-21…32, 34).</summary>
    /// <param name="value">Lệnh Lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số sau khi ghi, lỗi, hoặc yêu cầu xác nhận.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<NotificationSettingSaveResultDTO>> Edit([FromBody] EditNotificationSettingCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);
}
