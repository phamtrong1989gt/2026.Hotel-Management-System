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
/// API giá theo giờ (MOD-04 · F-04-02). Quyền theo <c>Controller/Action</c> (A-09): xem = Index; lưu bảng = Edit (lưu mà BỎ mốc đòi thêm Delete); xoá bảng = Delete. Không có tham số khách sạn: khách sạn lấy từ vai trò (A-83).
/// Tham số giá giờ ở <c>TicketPriceForHourController.Setting.cs</c>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class TicketPriceForHourController : BaseController<TicketPriceForHour, ITicketPriceForHourService>
{
    private readonly ITicketPriceHourSettingService _settingService;

    /// <summary>Hàm làm gì: khởi tạo controller với dịch vụ bảng giá và tham số.</summary>
    /// <param name="service">Dịch vụ bảng giá.</param>
    /// <param name="settingService">Dịch vụ tham số giá giờ.</param>
    public TicketPriceForHourController(ITicketPriceForHourService service, ITicketPriceHourSettingService settingService) : base(service)
    {
        _settingService = settingService;
    }

    /// <summary>Toàn bộ dữ liệu của màn cho một nhóm đối tác: nhóm, loại phòng, bảng giá kèm mốc, tham số.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetBoard")]
    public async Task<APIResponse<TicketPriceForHourBoardDTO>> GetBoard([FromQuery] GetTicketPriceForHourBoardCommand model, CancellationToken ct)
        => await Service.GetBoardAsync(model, ct);

    /// <summary>Tạo hoặc sửa một bảng giá cùng mọi mốc.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("SaveTable")]
    public async Task<APIResponse<TicketPriceForHourTableDTO>> SaveTable([FromBody] SaveTicketPriceForHourTableCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.SaveTableAsync(value, PermissionFilter.Holds(HttpContext, users, "TicketPriceForHour", "Delete"), ct);

    /// <summary>Xoá một bảng giá cùng mọi mốc.</summary>
    [AuthorizePermission("Delete")]
    [HttpPost("DeleteTable")]
    public async Task<APIResponse<TicketPriceForHourTableDTO>> DeleteTable([FromBody] DeleteTicketPriceForHourTableCommand value, CancellationToken ct)
        => await Service.DeleteTableAsync(value, ct);
}
