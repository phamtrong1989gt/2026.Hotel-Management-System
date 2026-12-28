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
/// Hồ sơ khách (MOD-03 · F-03-03, F-03-04) — dữ liệu cá nhân, THEO KHÁCH SẠN. Quyền theo <c>api.yaml</c>: Index = đọc (kể cả đọc chéo chỉ đọc) · Create (K68) · Edit (sửa, đồng ý, nhập) · Delete (K70) · Export (quyền riêng) ·
/// «Tạo đối tác từ khách» dùng quyền thêm đối tác <c>Partner/Edit</c>. Đợt 2 (ẩn danh hoá / gộp / sao chép — A-121): <c>CustomerController.Erasure.cs</c>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class CustomerController : BaseController<Customer, ICustomerService>
{
    private readonly IExportService _exportService;
    private readonly ICustomerExportSource _exportSource;

    /// <summary>Hàm làm gì: khởi tạo controller khách. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ khách.</param>
    /// <param name="exportService">Khung xuất Excel của lõi.</param>
    /// <param name="exportSource">Nguồn dòng xuất (cấm cột cá nhân nhạy cảm).</param>
    public CustomerController(ICustomerService service, IExportService exportService, ICustomerExportSource exportSource) : base(service)
    {
        _exportService = exportService;
        _exportSource = exportSource;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách khách phân trang (khách sạn khác ⇒ chỉ đọc). POST: ô lọc mang họ tên / điện thoại / số giấy tờ, không để chúng nằm trên địa chỉ (nhật ký máy chủ web ghi cả chuỗi truy vấn — A-243). Có bộ lọc nâng cao ⇒ AdvancedSearchPaged.</summary>
    [AuthorizePermission("Index")]
    [HttpPost("SearchPaged")]
    public async Task<APIResponse<List<CustomerDTO>>> SearchPaged([FromBody] CustomerSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Số khách theo hạng khách cho hàng chip (cùng bộ lọc với SearchPaged nên cũng POST).</summary>
    [AuthorizePermission("Index")]
    [HttpPost("Count")]
    public async Task<APIResponse<List<CustomerGuestClassCountDTO>>> Count([FromBody] CustomerCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Danh sách khách khi đang dùng «Bộ lọc nâng cao»: lõi chỉ nhận bộ lọc đó ở lệnh GET. Không nhận ô có thể mang số giấy tờ (A-243).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("AdvancedSearchPaged")]
    public async Task<APIResponse<List<CustomerDTO>>> AdvancedSearchPaged([FromQuery] CustomerSearchPagedCommand model, CancellationToken ct)
        => CustomerListFilter.AdvancedQueryError(model) is { } error
            ? APIResponseWith<List<CustomerDTO>>.WithMessage(false, error, nameof(CustomerSearchPagedCommand.CardKeyword))
            : await Service.SearchPagedAsync(model, ct);

    /// <summary>Số khách theo hạng khi đang dùng «Bộ lọc nâng cao» (cùng luật với AdvancedSearchPaged).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("AdvancedCount")]
    public async Task<APIResponse<List<CustomerGuestClassCountDTO>>> AdvancedCount([FromQuery] CustomerCountCommand model, CancellationToken ct)
        => CustomerListFilter.AdvancedQueryError(model) is { } error
            ? APIResponseWith<List<CustomerGuestClassCountDTO>>.WithMessage(false, error, nameof(CustomerSearchPagedCommand.CardKeyword))
            : await Service.Count(model, ct);

    /// <summary>Một hồ sơ (kèm khách sạn đang xem khi chỉ đọc).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<CustomerDTO>> GetById(int id, [FromQuery] int? hotelId, CancellationToken ct)
        => await Service.GetById(id, hotelId, ct);

    /// <summary>Ô lọc Khách sạn.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchHotels")]
    public async Task<APIResponse<List<CustomerHotelOptionDTO>>> SearchHotels([FromQuery] string? key, [FromServices] ICustomerCopyService copy, CancellationToken ct)
    {
        var result = await Service.SearchHotels(key, ct);
        if (result.Status && result.Data is { Count: > 0 } rows)
        {
            var sources = await copy.CopySourceHotelIdsAsync(ct);   // A-129 mục 3: cờ khách sạn nguồn được phép của «Sao chép»
            foreach (var row in rows)
                row.CanCopyFrom = sources.Contains(row.Id);
        }
        return result;
    }

    /// <summary>Ô chọn Nhân viên chăm sóc.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchCareStaff")]
    public async Task<APIResponse<List<CustomerCareStaffOptionDTO>>> SearchCareStaff([FromQuery] string? key, CancellationToken ct)
        => await Service.SearchCareStaff(key, ct);

    /// <summary>Ô chọn / ô lọc Hạng khách: danh mục của khách sạn của vai trò hoặc khách sạn đang xem (chỉ đọc).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchGuestClasses")]
    public async Task<APIResponse<List<MinGuestClassDTO>>> SearchGuestClasses([FromQuery] int? hotelId, CancellationToken ct)
        => await Service.SearchGuestClasses(hotelId, ct);

    /// <summary>Khách trùng cho hộp cảnh báo (POST: giấy tờ / điện thoại không nằm trên URL).</summary>
    [AuthorizePermission("Index")]
    [HttpPost("FindDuplicates")]
    public async Task<APIResponse<List<CustomerDuplicateDTO>>> FindDuplicates([FromBody] FindCustomerDuplicatesCommand value, CancellationToken ct)
        => await Service.FindDuplicates(value, ct);

    /// <summary>Đếm tham chiếu trước khi xoá.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<CustomerReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Hộp Đồng ý nhận thông báo.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetConsents/{customerId}")]
    public async Task<APIResponse<CustomerConsentSheetDTO>> GetConsents(int customerId, CancellationToken ct)
        => await Service.GetConsents(customerId, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm khách (key K68 — quyền Create).</summary>
    [AuthorizePermission("Create")]
    [HttpPost("CreateCustomer")]
    public async Task<APIResponse<CustomerDTO>> CreateCustomer([FromBody] CreateCustomerCommand value, CancellationToken ct)
        => await Service.CreateCustomer(value, ct);

    /// <summary>Sửa khách.</summary>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<CustomerDTO>> Edit([FromBody] EditCustomerCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá khách (key K70).</summary>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<CustomerDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    /// <summary>Tạo đối tác từ khách — kế thừa quyền thêm đối tác (R-03-03-55).</summary>
    [AuthorizePermission("Edit", "Partner")]
    [HttpPost("CreatePartner")]
    public async Task<APIResponse<PartnerDTO>> CreatePartner([FromBody] CreatePartnerFromCustomerCommand value, CancellationToken ct)
        => await Service.CreatePartner(value, ct);

    /// <summary>Lưu hộp Đồng ý nhận thông báo.</summary>
    [AuthorizePermission("Edit")]
    [HttpPut("SaveConsents")]
    public async Task<APIResponse<CustomerConsentSheetDTO>> SaveConsents([FromBody] SaveCustomerConsentsCommand value, CancellationToken ct)
        => await Service.SaveConsents(value, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (R-03-03-62/63/64)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel (quyền riêng): chỉ khách sạn đang mở, bỏ khách ẩn danh hoá, không số giấy tờ / ngày sinh, ghi nhật ký.</summary>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<CustomerSearchPagedCommand> request, CancellationToken ct = default)
    {
        await _exportSource.PrepareAsync(request, ct);
        var file = await _exportService.ExportAsync<Customer, CustomerExportRowDTO, CustomerSearchPagedCommand>(
            request, _exportSource, module: "Customer", action: "export", ct: ct);
        if (file.Status)
            await _exportSource.LogAsync(request, ct);
        return ExportResultHelper.ToFileOrBadRequest(file);
    }

    /// <summary>Tải mẫu nhập.</summary>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("Customer")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập khách (chỉ thêm).</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("Customer")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
