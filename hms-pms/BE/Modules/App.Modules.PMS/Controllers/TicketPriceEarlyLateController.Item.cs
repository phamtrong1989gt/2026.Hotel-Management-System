using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Phần MỐC giờ lệch của <see cref="TicketPriceEarlyLateController"/> (con 1-N, API riêng — R88): đường <c>TicketPriceEALCheckInItem/{action}</c>, cùng quyền với tiêu đề (Index / Edit / Delete). Mọi hàm nối qua tiêu đề cha của khách sạn đang mở (R-04-03-21).
/// </summary>
public partial class TicketPriceEarlyLateController
{
    /// <summary>Danh sách mốc của một tiêu đề, một loại.</summary>
    /// <param name="command">Tiêu đề, loại, phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang mốc.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("TicketPriceEALCheckInItem/SearchPaged")]
    public async Task<APIResponse<List<TicketPriceEALCheckInItemDTO>>> TicketPriceEALCheckInItemSearchPaged([FromQuery] TicketPriceEALCheckInItemSearchPagedCommand command, CancellationToken ct)
        => await _itemService.SearchPagedAsync(command, ct);

    /// <summary>Một mốc theo Id.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("TicketPriceEALCheckInItem/GetById/{id}")]
    public async Task<APIResponse<TicketPriceEALCheckInItemDTO>> TicketPriceEALCheckInItemGetById(int id, CancellationToken ct)
        => await _itemService.GetById(id, ct);

    /// <summary>Thêm mốc.</summary>
    /// <param name="value">Dữ liệu mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("TicketPriceEALCheckInItem/Create")]
    public async Task<APIResponse<TicketPriceEALCheckInItemDTO>> TicketPriceEALCheckInItemCreate([FromBody] CreateTicketPriceEALCheckInItemCommand value, CancellationToken ct)
        => await _itemService.Create(value, ct);

    /// <summary>Sửa mốc.</summary>
    /// <param name="value">Dữ liệu mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("TicketPriceEALCheckInItem/Edit")]
    public async Task<APIResponse<TicketPriceEALCheckInItemDTO>> TicketPriceEALCheckInItemEdit([FromBody] EditTicketPriceEALCheckInItemCommand value, CancellationToken ct)
        => await _itemService.Edit(value, ct);

    /// <summary>Xoá mốc.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc vừa xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("TicketPriceEALCheckInItem/Delete/{id}")]
    public async Task<APIResponse<TicketPriceEALCheckInItemDTO>> TicketPriceEALCheckInItemDelete(int id, CancellationToken ct)
        => await _itemService.Delete(id, ct);
}
