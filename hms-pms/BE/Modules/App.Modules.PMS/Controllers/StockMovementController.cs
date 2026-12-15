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
/// Controller SỔ BIẾN ĐỘNG KHO (module #38 — MOD-12 F-12-02, M2 + M3), route <c>api/main/StockMovement</c>, 5 endpoint CHỈ ĐỌC: <c>StockMovement/Index</c> (danh sách, đếm chip, ô lọc nạp sẵn, danh sách kho) · <c>StockMovement/Detail</c> (xem một dòng).
/// Tách từ <see cref="StockController"/> (A-200, decisions #34) để mục menu «Sổ biến động» có controller riêng; dùng chung <see cref="IStockService"/> (không đổi hành vi, DTO, phạm vi khách sạn).
/// Sổ chỉ ghi thêm: KHÔNG Edit / Delete / Export / Import / Batch (R-12-02-1).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockMovementController : BaseController<StockMovement, IStockService>
{
    /// <summary>Khởi tạo controller.</summary>
    /// <param name="service">Dịch vụ kho.</param>
    public StockMovementController(IStockService service) : base(service)
    {
    }

    /// <summary>M2 — sổ biến động (F-12-02).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng sổ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockMovementDTO>>> SearchPaged([FromQuery] StockMovementSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip Nghiệp vụ của M2.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EStockOperationGroup>>>> Count([FromQuery] StockMovementSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>M3 — xem một dòng sổ.</summary>
    /// <param name="id">Id dòng sổ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<StockMovementDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Danh sách nạp sẵn của ô lọc M2 (Sản phẩm, Người ghi).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mục ô lọc.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFilterOptions")]
    public async Task<APIResponse<StockTransferFilterOptionsDTO>> GetFilterOptions(CancellationToken ct)
        => await Service.GetFilterOptions(ct);

    /// <summary>Danh sách kho cho ô lọc Kho của M2 (cùng DTO với ngữ cảnh của Tồn kho: ngày hệ thống + kho).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);
}
