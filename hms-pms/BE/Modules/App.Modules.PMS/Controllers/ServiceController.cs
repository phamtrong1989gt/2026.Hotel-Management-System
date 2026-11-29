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
/// Dịch vụ (MOD-02 · F-02-10, module Service #15) — route <c>api/main/Service</c>, danh mục THEO KHÁCH SẠN: <c>HotelId</c> suy từ vai trò (A-83), KHÔNG tham số khách sạn ở action nào. 22 action; mỗi action ĐÚNG MỘT quyền (R67 / R73).
/// Quyền: <c>Index</c> (đọc: danh sách, chip, theo Id, đếm tham chiếu, các ô chọn) · <c>Edit</c> (thêm / sửa / bật tắt / nhập Excel) · <c>Delete</c> (xoá, xoá hàng loạt) · <c>Export</c> · <c>ChangePricing</c> (đổi giá, thuế, phí — hành động nhạy cảm, kể cả đổi thuế / phí hàng loạt).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class ServiceController : BaseController<Service, IServiceService>
{
    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ nghiệp vụ và bộ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ dịch vụ; <paramref name="exportService"/> — bộ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ nghiệp vụ.</param>
    /// <param name="exportService">Bộ xuất Excel của lõi.</param>
    public ServiceController(IServiceService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách dịch vụ của khách sạn đang làm việc (tìm ở tiêu đề cột, phân trang, sắp xếp).</summary>
    /// <param name="model">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="ServiceDTO"/>.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ServiceDTO>>> SearchPaged([FromQuery] ServiceSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả · Sử dụng · Ngừng sử dụng» kèm số đếm.</summary>
    /// <param name="model">Bộ lọc (bỏ qua cột chip).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm theo trạng thái.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] ServiceCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp một dịch vụ theo Id (mở hộp Sửa).</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi mới nhất.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ServiceDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Đếm tham chiếu của một dịch vụ theo từng bảng (xoá chặn, cảnh báo ngừng sử dụng, đang gán cấu hình).</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các bảng có tham chiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<ServiceReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Đếm tham chiếu theo lô cho hộp «Đặt Ngừng sử dụng» hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn (chỉ dùng SelectedIds).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng đang Sử dụng có số tham chiếu &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<ServiceBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    /// <summary>Ô chọn loại dịch vụ của khách sạn (kèm Nature / PaymentKind / RequireRoom).</summary>
    /// <param name="model">Từ khoá + cờ chỉ loại đang Sử dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 loại theo Mã tăng dần.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchServiceTypes")]
    public async Task<APIResponse<List<ServiceTypeOptionDTO>>> SearchServiceTypes([FromQuery] ServiceTypeLookupCommand model, CancellationToken ct)
        => await Service.SearchServiceTypes(model, ct);

    /// <summary>Ô chọn kho xuất — kho đang Sử dụng của khách sạn.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 kho theo Mã tăng dần.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchWarehouses")]
    public async Task<APIResponse<List<ServiceWarehouseOptionDTO>>> SearchWarehouses([FromQuery] ServiceWarehouseLookupCommand model, CancellationToken ct)
        => await Service.SearchWarehouses(model, ct);

    /// <summary>Đơn vị tính của khách sạn của vai trò cho ô chọn «Đơn vị tính» và ô lọc cột Đơn vị (R-02-10-8; A-97).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mọi đơn vị của khách sạn (kèm Status), Tên tăng dần.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchUnits")]
    public async Task<APIResponse<List<MinUnitDTO>>> SearchUnits(CancellationToken ct)
        => await Service.SearchUnits(ct);

    /// <summary>Mức thuế đang Sử dụng của khách sạn (chỉ giá trị) cho ô «Chọn từ danh mục».</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mức theo Percentage tăng dần.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchTaxLevels")]
    public async Task<APIResponse<List<ServiceRateLevelDTO>>> SearchTaxLevels([FromQuery] ServiceRateLookupCommand model, CancellationToken ct)
        => await Service.SearchTaxLevels(model, ct);

    /// <summary>Mức phí dịch vụ đang Sử dụng của khách sạn (chỉ giá trị) cho ô «Chọn từ danh mục».</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mức theo Percentage tăng dần.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchChargeLevels")]
    public async Task<APIResponse<List<ServiceRateLevelDTO>>> SearchChargeLevels([FromQuery] ServiceRateLookupCommand model, CancellationToken ct)
        => await Service.SearchChargeLevels(model, ct);

    /// <summary>Mức thuế / phí mặc định của khách sạn để điền sẵn khi thêm dịch vụ Revenue.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hai mức mặc định (null khi trống).</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetCreateDefaults")]
    public async Task<APIResponse<ServiceCreateDefaultsDTO>> GetCreateDefaults(CancellationToken ct)
        => await Service.GetCreateDefaults(ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm dịch vụ.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<ServiceDTO>> Create([FromBody] CreateServiceCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa dịch vụ (thuộc tính thường).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<ServiceDTO>> Edit([FromBody] EditServiceCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Đổi giá, thuế, phí của một dịch vụ Revenue — hành động nhạy cảm, quyền riêng.</summary>
    /// <param name="value">Bốn giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("ChangePricing")]
    [HttpPut("ChangePricing")]
    public async Task<APIResponse<ServiceDTO>> ChangePricing([FromBody] ChangeServicePricingCommand value, CancellationToken ct)
        => await Service.ChangePricing(value, ct);

    /// <summary>Xoá THẬT một dịch vụ.</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<ServiceDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH — quyền theo hành động đơn (R67)
    // ──────────────────────────────────────────

    /// <summary>Xoá THẬT hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn; <c>ConfirmIrreversible</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    /// <summary>Đổi thuế suất hàng loạt (MỘT giá trị cho mọi dòng chọn) — quyền ChangePricing.</summary>
    /// <param name="req">Lô dòng đã chọn + giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("ChangePricing")]
    [HttpPost("BatchSetTaxRate")]
    public async Task<APIResponse<BatchActionResult>> BatchSetTaxRate([FromBody] ServiceBatchRateRequest req, CancellationToken ct)
        => await Service.BatchSetTaxRateAsync(req, ct);

    /// <summary>Đổi phí dịch vụ hàng loạt (MỘT giá trị cho mọi dòng chọn) — quyền ChangePricing.</summary>
    /// <param name="req">Lô dòng đã chọn + giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("ChangePricing")]
    [HttpPost("BatchSetServiceCharge")]
    public async Task<APIResponse<BatchActionResult>> BatchSetServiceCharge([FromBody] ServiceBatchRateRequest req, CancellationToken ct)
        => await Service.BatchSetServiceChargeAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách dịch vụ (theo bộ lọc hoặc theo dòng đã chọn).</summary>
    /// <param name="request">Yêu cầu xuất (chế độ bộ lọc / SelectedIds).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp .xlsx hoặc lỗi 400.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<ServiceSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<Service, ServiceDTO, ServiceSearchPagedCommand>(
                request, Service, module: "Service", action: "export", ct: ct));

    /// <summary>Tải mẫu nhập Excel dịch vụ.</summary>
    /// <param name="excel">Bộ dựng tệp Excel của lõi.</param>
    /// <param name="import">Bộ nhập dịch vụ (keyed «Service»).</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("Service")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập Excel dịch vụ (chạy thử hoặc ghi thật).</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm, không ghi.</param>
    /// <param name="import">Bộ nhập dịch vụ (keyed «Service»).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả theo từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("Service")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
