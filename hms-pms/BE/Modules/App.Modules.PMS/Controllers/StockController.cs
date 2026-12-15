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
/// Controller TỒN KHO (module #38 — MOD-12 F-12-01, M1), route <c>api/main/Stock</c>, 3 endpoint CHỈ ĐỌC, cùng quyền <c>Stock/Index</c> (A-118 DEV CHỐT 4; A-200).
/// Các màn khác của module Kho là controller riêng (lõi dựng menu MỘT controller = MỘT mục): <see cref="StockMovementController"/> (Sổ biến động), <see cref="StockReconciliationController"/> (Đối soát kho), <see cref="StockIntegrityController"/> (Kiểm toàn vẹn kho); cả bốn dùng chung <see cref="IStockService"/>.
/// Nhập kho theo PHIẾU (K57 / K81) ở <see cref="StockReceiptController"/>; API nhập một sản phẩm <c>Stock/Receive</c> và <c>Stock/GetStock</c> đã BỎ (A-197).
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

    /// <summary>Ngày hệ thống + danh sách kho cho ô lọc Kho / Ngày tra của M1.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);
}
