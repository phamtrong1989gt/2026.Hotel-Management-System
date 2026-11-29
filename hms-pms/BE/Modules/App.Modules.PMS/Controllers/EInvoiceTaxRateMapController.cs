using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Ánh xạ mức thuế (<see cref="EInvoiceTaxRateMap"/>; MOD-09 · F-09-05, controller thứ hai của module #33) — route <c>api/main/EInvoiceTaxRateMap</c>, 6 endpoint: đọc ×2 (Index) · Create · Edit · Delete · SeedDefault.
/// KHÔNG phân trang, KHÔNG xoá hàng loạt. <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class EInvoiceTaxRateMapController : BaseController<EInvoiceTaxRateMap, IEInvoiceTaxRateMapService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ ánh xạ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ ánh xạ.</param>
    public EInvoiceTaxRateMapController(IEInvoiceTaxRateMapService service) : base(service)
    {
    }

    /// <summary>Danh sách ánh xạ và khung mức chưa ánh xạ.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Toàn bộ màn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetOverview")]
    public async Task<APIResponse<EInvoiceTaxRateMapOverviewDTO>> GetOverview(CancellationToken ct)
        => await Service.GetOverviewAsync(ct);

    /// <summary>Một dòng ánh xạ.</summary>
    /// <param name="id">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<EInvoiceTaxRateMapDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Thêm ánh xạ.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateEInvoiceTaxRateMap")]
    public async Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> CreateEInvoiceTaxRateMap([FromBody] CreateEInvoiceTaxRateMapCommand value, CancellationToken ct)
        => await Service.CreateEInvoiceTaxRateMap(value, ct);

    /// <summary>Đổi loại thuế suất.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> Edit([FromBody] EditEInvoiceTaxRateMapCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá cứng một ánh xạ (sau hộp xác nhận ở giao diện).</summary>
    /// <param name="id">Id.</param>
    /// <param name="requestId">Mã ý định (R-09-05-19).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> Delete(int id, [FromQuery] string? requestId, CancellationToken ct)
        => await Service.Delete(id, requestId, ct);

    /// <summary>Thêm ba mức phổ biến còn thiếu — quyền riêng SeedDefault.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("SeedDefault")]
    [HttpPost("SeedDefault")]
    public async Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> SeedDefault([FromBody] SeedDefaultEInvoiceTaxRateMapCommand value, CancellationToken ct)
        => await Service.SeedDefault(value, ct);
}
