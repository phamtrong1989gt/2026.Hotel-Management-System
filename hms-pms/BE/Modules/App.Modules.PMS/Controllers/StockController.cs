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
/// Controller KHO (module #38 — MOD-12 F-12-01, F-12-02, F-12-03, F-12-05), route <c>api/main/Stock</c>. Quyền (A-118 DEV CHỐT 4): <c>Stock/Index</c> (danh sách, ô chọn, ngữ cảnh, đếm chip) · <c>Stock/Detail</c> (xem một dòng) · <c>Stock/Receive</c> (K57).
/// KHÔNG Edit / Delete / Export / Import / Batch (sổ chỉ ghi thêm — R-12-02-1, R-12-05-20). K59 không có endpoint (bên nhận <see cref="StockFolioSink"/>).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockController : BaseController<StockMovement, IStockService>
{
    /// <summary>Khởi tạo controller.</summary>
    /// <param name="service">Dịch vụ kho.</param>
    public StockController(IStockService service) : base(service)
    {
    }

    /// <summary>M1 — danh sách tồn kho (F-12-01).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng tồn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchInventory")]
    public async Task<APIResponse<List<StockInventoryDTO>>> SearchInventory([FromQuery] StockInventorySearchCommand model, CancellationToken ct)
        => await Service.SearchInventory(model, ct);

    /// <summary>Hàng chip Tình trạng của M1.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountInventory")]
    public async Task<APIResponse<List<StatusCountDTO<EStockLevel>>>> CountInventory([FromQuery] StockInventorySearchCommand model, CancellationToken ct)
        => await Service.CountInventory(model, ct);

    /// <summary>M2 — sổ biến động (F-12-02).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng sổ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockMovementDTO>>> SearchPaged([FromQuery] StockMovementSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip Loại của M2.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EStockMovementType>>>> Count([FromQuery] StockMovementSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>M3 — xem một dòng sổ.</summary>
    /// <param name="id">Id dòng sổ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<StockMovementDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Ô chọn sản phẩm của hộp Nhập kho.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách mục.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchProducts")]
    public async Task<APIResponse<List<StockProductOptionDTO>>> SearchProducts([FromQuery] StockProductLookupCommand model, CancellationToken ct)
        => await Service.SearchProducts(model, ct);

    /// <summary>Ô lọc sản phẩm của M2 / M5.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách mục.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchFilterProducts")]
    public async Task<APIResponse<List<StockProductOptionDTO>>> SearchFilterProducts([FromQuery] StockProductLookupCommand model, CancellationToken ct)
        => await Service.SearchFilterProducts(model, ct);

    /// <summary>Ngày hệ thống + danh sách kho.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);

    /// <summary>Dải tồn của hộp Nhập kho.</summary>
    /// <param name="model">Sản phẩm + kho.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tồn hiện tại.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetStock")]
    public async Task<APIResponse<StockReceiveStockDTO>> GetStock([FromQuery] StockReceiveStockQuery model, CancellationToken ct)
        => await Service.GetStock(model, ct);

    /// <summary>K57 Nhập kho (F-12-03) — quyền RIÊNG <c>Receive</c>.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Receive")]
    [HttpPost("Receive")]
    public async Task<APIResponse<StockReceiveResultDTO>> Receive([FromBody] ReceiveStockCommand value, CancellationToken ct)
        => await Service.Receive(value, ct);

    /// <summary>M5 — đối soát dòng kho tự sinh (F-12-05).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng tự sinh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchReconciliation")]
    public async Task<APIResponse<List<StockReconciliationDTO>>> SearchReconciliation([FromQuery] StockReconciliationSearchCommand model, CancellationToken ct)
        => await Service.SearchReconciliation(model, ct);

    /// <summary>M6 — chi tiết dòng kho tự sinh.</summary>
    /// <param name="id">Id dòng kho.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetReconciliationById/{id}")]
    public async Task<APIResponse<StockReconciliationDTO>> GetReconciliationById(int id, CancellationToken ct)
        => await Service.GetReconciliationById(id, ct);

    /// <summary>M7 — tab Kiểm toàn vẹn kho.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang vướng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchIntegrity")]
    public async Task<APIResponse<List<StockIntegrityIssueDTO>>> SearchIntegrity([FromQuery] StockIntegritySearchCommand model, CancellationToken ct)
        => await Service.SearchIntegrity(model, ct);
}
