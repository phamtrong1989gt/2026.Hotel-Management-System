using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Controller KIỂM TOÀN VẸN KHO (module #38 — MOD-12 F-12-05, M7; M8 dùng dòng đã tải), route <c>api/main/StockIntegrity</c>, 2 endpoint CHỈ ĐỌC, cùng quyền <c>StockIntegrity/Index</c>.
/// Tách từ <see cref="StockController"/> (A-200, decisions #34); đổi tên chuẩn: <c>SearchIntegrity</c> → <c>SearchPaged</c>. Dùng chung <see cref="IStockService"/> (không đổi hành vi, DTO, phạm vi khách sạn).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockIntegrityController : BaseController<StockMovement, IStockService>
{
    /// <summary>Khởi tạo controller.</summary>
    /// <param name="service">Dịch vụ kho.</param>
    public StockIntegrityController(IStockService service) : base(service)
    {
    }

    /// <summary>M7 — màn Kiểm toàn vẹn kho.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang vướng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockIntegrityIssueDTO>>> SearchPaged([FromQuery] StockIntegritySearchCommand model, CancellationToken ct)
        => await Service.SearchIntegrity(model, ct);

    /// <summary>Ngày hệ thống cho ô Ngày kiểm của M7 (cùng DTO với ngữ cảnh của Tồn kho: ngày hệ thống + kho).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);
}
