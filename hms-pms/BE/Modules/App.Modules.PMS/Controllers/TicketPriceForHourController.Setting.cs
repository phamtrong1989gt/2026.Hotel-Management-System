using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>Phần tham số giá giờ của <see cref="TicketPriceForHourController"/> (R-04-02-30…33; mã truy vết M04-F02-SETTING_EDIT kế thừa quyền Edit — R-04-02-43).</summary>
public partial class TicketPriceForHourController
{
    /// <summary>Tham số giá giờ của khách sạn đang mở.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetSetting")]
    public async Task<APIResponse<TicketPriceHourSettingDTO>> GetSetting(CancellationToken ct)
        => await _settingService.GetAsync(ct);

    /// <summary>Lưu tham số giá giờ, trả cảnh báo mềm.</summary>
    [AuthorizePermission("Edit")]
    [HttpPut("SaveSetting")]
    public async Task<APIResponse<TicketPriceHourSettingDTO>> SaveSetting([FromBody] SaveTicketPriceHourSettingCommand value, CancellationToken ct)
        => await _settingService.SaveAsync(value, ct);
}
