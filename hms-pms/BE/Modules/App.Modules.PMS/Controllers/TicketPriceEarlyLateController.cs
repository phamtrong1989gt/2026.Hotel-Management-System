using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API phụ phí đến sớm và về muộn (MOD-04 · F-04-03). Quyền theo <c>Controller/Action</c> (A-09): xem = Index; lưu bảng = Edit (lưu mà BỎ mốc đòi thêm Delete); xoá bảng = Delete.
/// Không có tham số khách sạn: khách sạn lấy từ vai trò (A-83). Tra phụ phí cho module khác là dịch vụ nội bộ, không có API.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class TicketPriceEarlyLateController : BaseController<TicketPriceEALCheckIn, ITicketPriceEALCheckInService>
{
    /// <summary>Hàm làm gì: khởi tạo controller với dịch vụ của màn.</summary>
    /// <param name="service">Dịch vụ bảng phụ phí.</param>
    public TicketPriceEarlyLateController(ITicketPriceEALCheckInService service) : base(service)
    {
    }

    /// <summary>Toàn bộ dữ liệu của màn cho một nhóm đối tác: nhóm, loại phòng, bảng phụ phí kèm mốc, giờ chuẩn.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetBoard")]
    public async Task<APIResponse<TicketPriceEALBoardDTO>> GetBoard([FromQuery] GetTicketPriceEALBoardCommand model, CancellationToken ct)
        => await Service.GetBoardAsync(model, ct);

    /// <summary>Tạo hoặc sửa một bảng phụ phí cùng mọi mốc.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("SaveTable")]
    public async Task<APIResponse<TicketPriceEALTableDTO>> SaveTable([FromBody] SaveTicketPriceEALTableCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.SaveTableAsync(value, PermissionFilter.Holds(HttpContext, users, "TicketPriceEarlyLate", "Delete"), ct);

    /// <summary>Xoá một bảng phụ phí cùng mọi mốc.</summary>
    [AuthorizePermission("Delete")]
    [HttpPost("DeleteTable")]
    public async Task<APIResponse<TicketPriceEALTableDTO>> DeleteTable([FromBody] DeleteTicketPriceEALTableCommand value, CancellationToken ct)
        => await Service.DeleteTableAsync(value, ct);
}
