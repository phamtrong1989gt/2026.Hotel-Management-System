using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Hạn khai báo và thời hạn lưu (<see cref="StayDeclarationSetting"/>; MOD-07 · F-07-05, module #36) — route <c>api/main/DeclarationSetting</c>, 3 endpoint: đọc ×2 (Index) · Lưu (Edit).
/// KHÔNG danh sách, KHÔNG xoá, KHÔNG hàng loạt, KHÔNG Xuất / Nhập Excel (A-100). <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào — máy chủ suy từ vai trò (A-83, R-07-05-2).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class DeclarationSettingController : BaseController<StayDeclarationSetting, IDeclarationSettingService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ cấu hình khai báo. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ cấu hình khai báo.</param>
    public DeclarationSettingController(IDeclarationSettingService service) : base(service)
    {
    }

    /// <summary>Cấu hình hiện hành của khách sạn đang mở kèm giá trị mặc định (R-07-05-3 / 11).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cấu hình hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetSetting")]
    public async Task<APIResponse<DeclarationSettingDTO>> GetSetting(CancellationToken ct)
        => await Service.GetSettingAsync(ct);

    /// <summary>Ba số khách theo loại và quốc tịch nội tệ — chỉ đọc (R-07-05-16 / 17).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba số khách theo loại.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetGuestKindCounts")]
    public async Task<APIResponse<DeclarationSettingGuestKindCountsDTO>> GetGuestKindCounts(CancellationToken ct)
        => await Service.GetGuestKindCountsAsync(ct);

    /// <summary>Lưu bảy tham số (tạo hàng ở lần Lưu đầu), chống gửi trùng bằng <c>RequestId</c> (R-07-05-20 / 22).</summary>
    /// <param name="value">Lệnh Lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cấu hình sau khi ghi hoặc kết quả CŨ của cùng <c>RequestId</c>.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<DeclarationSettingSaveResultDTO>> Edit([FromBody] EditDeclarationSettingCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);
}
