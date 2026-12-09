using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API module Sản phẩm (F-02-11, R-02-11-1…28) — route <c>api/main/Product</c>. Không tham số <c>HotelId</c> ở bất kỳ action nào: khách sạn suy từ vai trò (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class ProductController : BaseController<Product, IProductService>
{
    private readonly IExportService _exportService;

    /// <summary>Hàm làm gì: nhận dịch vụ sản phẩm và bộ xuất Excel của lõi.</summary>
    /// <param name="service">Dịch vụ module.</param>
    /// <param name="exportService">Xuất Excel.</param>
    public ProductController(IProductService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách sản phẩm phân trang, tìm, lọc, sắp (R-02-11-24).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ProductDTO>>> SearchPaged([FromQuery] ProductSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Đếm cho hàng chip trạng thái.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] ProductCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Bản ghi mới nhất theo Id (trước khi mở hộp sửa / đổi giá).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ProductDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Số tham chiếu theo bảng của một sản phẩm (DC-12 — R-02-11-6 / 19 / 20).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<ProductReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Số tham chiếu của các dòng đã chọn (hộp ngừng sử dụng hàng loạt).</summary>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<ProductBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    /// <summary>Dịch vụ chọn được cho «Dịch vụ liên kết» (R-02-11-12).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchServices")]
    public async Task<APIResponse<List<ProductServiceOptionDTO>>> SearchServices([FromQuery] ProductServiceLookupCommand model, CancellationToken ct)
        => await Service.SearchServices(model, ct);

    /// <summary>Đơn vị tính của khách sạn của vai trò cho ô chọn «Đơn vị tính» và ô lọc cột Đơn vị (R-02-11-5; A-97).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchUnits")]
    public async Task<APIResponse<List<MinUnitDTO>>> SearchUnits(CancellationToken ct)
        => await Service.SearchUnits(ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm sản phẩm.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<ProductDTO>> Create([FromBody] CreateProductCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa sản phẩm (không đổi giá / giá nhập / cờ kho — R-02-11-16).</summary>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<ProductDTO>> Edit([FromBody] EditProductCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Đổi giá bán, giá nhập và cờ kho — quyền riêng (R-02-11-28). Tắt cờ kho khi còn tồn khác 0 ở bất kỳ kho nào bị từ chối (R-02-11-30).</summary>
    [AuthorizePermission("EditPricing")]
    [HttpPut("EditPricing")]
    public async Task<APIResponse<ProductDTO>> EditPricing([FromBody] EditProductPricingCommand value, CancellationToken ct)
        => await Service.EditPricing(value, ct);

    /// <summary>Xoá thật khi không còn tham chiếu (R-02-11-19).</summary>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<ProductDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH — quyền theo hành động đơn (R67)
    // ──────────────────────────────────────────

    /// <summary>Xoá hàng loạt.</summary>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel theo bộ lọc hoặc các dòng đã chọn (R-02-11-25).</summary>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<ProductSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<Product, ProductDTO, ProductSearchPagedCommand>(
                request, Service, module: "Product", action: "export", ct: ct));

    /// <summary>Tệp mẫu nhập Excel.</summary>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("Product")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Kiểm tra (dryRun) hoặc nhập tệp (R-02-11-26).</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("Product")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
