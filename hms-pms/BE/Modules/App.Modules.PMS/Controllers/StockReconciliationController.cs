using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Controller ĐỐI SOÁT KHO (module #38 — MOD-12 F-12-05, M5 + M6), route <c>api/main/StockReconciliation</c>, 4 endpoint CHỈ ĐỌC: <c>StockReconciliation/Index</c> (danh sách dòng kho tự sinh, ô lọc nạp sẵn, danh sách kho) · <c>StockReconciliation/Detail</c> (chi tiết một dòng kèm giao dịch nguồn).
/// Tách từ <see cref="StockController"/> (A-200, decisions #34); đổi tên chuẩn: <c>SearchReconciliation</c> → <c>SearchPaged</c>, <c>GetReconciliationById</c> → <c>GetById</c>. Dùng chung <see cref="IStockService"/> (không đổi hành vi, DTO, phạm vi khách sạn).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockReconciliationController : BaseController<StockMovement, IStockService>
{
    /// <summary>Khởi tạo controller.</summary>
    /// <param name="service">Dịch vụ kho.</param>
    public StockReconciliationController(IStockService service) : base(service)
    {
    }

    /// <summary>M5 — đối soát dòng kho tự sinh (F-12-05).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng tự sinh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockReconciliationDTO>>> SearchPaged([FromQuery] StockReconciliationSearchCommand model, CancellationToken ct)
        => await Service.SearchReconciliation(model, ct);

    /// <summary>M6 — chi tiết dòng kho tự sinh.</summary>
    /// <param name="id">Id dòng kho.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<StockReconciliationDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetReconciliationById(id, ct);

    /// <summary>Danh sách nạp sẵn của ô lọc Sản phẩm của M5.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mục ô lọc.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFilterOptions")]
    public async Task<APIResponse<StockTransferFilterOptionsDTO>> GetFilterOptions(CancellationToken ct)
        => await Service.GetFilterOptions(ct);

    /// <summary>Danh sách kho cho ô lọc Kho của M5 (cùng DTO với ngữ cảnh của Tồn kho: ngày hệ thống + kho).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);
}
