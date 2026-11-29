using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>Phần mốc giờ của <see cref="TicketPriceForHourController"/> (R-04-02-14…23, 26).</summary>
public partial class TicketPriceForHourController
{
    /// <summary>Các mốc của một tiêu đề.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("TicketPriceForHourItem/SearchPaged")]
    public async Task<APIResponse<List<TicketPriceForHourItemDTO>>> TicketPriceForHourItemSearchPaged([FromQuery] TicketPriceForHourItemSearchPagedCommand command, CancellationToken ct)
        => await _itemService.SearchPagedAsync(command, ct);

    /// <summary>Một mốc.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("TicketPriceForHourItem/GetById/{id}")]
    public async Task<APIResponse<TicketPriceForHourItemDTO>> TicketPriceForHourItemGetById(int id, CancellationToken ct)
        => await _itemService.GetById(id, ct);

    /// <summary>Thêm mốc.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("TicketPriceForHourItem/Create")]
    public async Task<APIResponse<TicketPriceForHourItemDTO>> TicketPriceForHourItemCreate([FromBody] CreateTicketPriceForHourItemCommand value, CancellationToken ct)
        => await _itemService.Create(value, ct);

    /// <summary>Sửa mốc.</summary>
    [AuthorizePermission("Edit")]
    [HttpPut("TicketPriceForHourItem/Edit")]
    public async Task<APIResponse<TicketPriceForHourItemDTO>> TicketPriceForHourItemEdit([FromBody] EditTicketPriceForHourItemCommand value, CancellationToken ct)
        => await _itemService.Edit(value, ct);

    /// <summary>Xoá mốc.</summary>
    [AuthorizePermission("Delete")]
    [HttpDelete("TicketPriceForHourItem/Delete/{id}")]
    public async Task<APIResponse<TicketPriceForHourItemDTO>> TicketPriceForHourItemDelete(int id, CancellationToken ct)
        => await _itemService.Delete(id, ct);
}
