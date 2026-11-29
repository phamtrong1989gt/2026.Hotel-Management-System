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
/// REST controller của đối tác (<see cref="Partner"/>) — route <c>api/main/Partner</c> (khoá logic <c>Main</c>, FE <c>features/main/partner</c>).
/// THEO KHÁCH SẠN (H1): endpoint GHI chỉ xử lý khách sạn của vai trò (A-83) — lệnh Thêm / Sửa có thể mang <c>HotelId</c> chỉ để đối chiếu (khác ⇒ 403); bản ghi khách sạn khác ⇒ 403; đơn vị chưa gán khách sạn ⇒ 400. ĐỌC CHÉO CHỈ-ĐỌC: <c>SearchPaged</c> / <c>Count</c> / <c>GetDefaultStatus</c> qua <c>HotelId</c> (R-03-02-2); Xuất KHÔNG đọc chéo (R-03-02-33).
/// 18 endpoint; quyền = TÊN HÀNH ĐỘNG (R67): đọc → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate / ImportTemplate / Import → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; Export → <c>Export</c>. Không endpoint tra cứu mã số thuế (R-03-02-36).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class PartnerController : BaseController<Partner, IPartnerService>
{
    private readonly IExportService _exportService;

    /// <summary>Hàm làm gì: khởi tạo controller. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ đối tác.</param>
    /// <param name="exportService">Dịch vụ xuất Excel (<c>Export/Partner/export.json</c>).</param>
    public PartnerController(IPartnerService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách đối tác (50 dòng, tối đa 100, Id giảm dần); <c>HotelId</c> khác ⇒ đọc chéo CHỈ-ĐỌC.</summary>
    /// <param name="model">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang đối tác.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<PartnerDTO>>> SearchPaged([FromQuery] PartnerSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái kèm số đếm.</summary>
    /// <param name="model">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] PartnerCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp đối tác mới nhất theo Id; khách sạn khác ⇒ 403.</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<PartnerDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Khách sạn cho ô lọc Khách sạn (VW-07).</summary>
    /// <param name="key">Từ khoá Mã / Tên.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các khách sạn chọn được.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchHotels")]
    public async Task<APIResponse<List<PartnerHotelOptionDTO>>> SearchHotels([FromQuery] string? key, CancellationToken ct)
        => await Service.SearchHotels(key, ct);

    /// <summary>Nhóm nguồn khách đang Sử dụng cho ô chọn của hộp đối tác (R-03-02-3).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các nhóm chọn được.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchGroups")]
    public async Task<APIResponse<List<PartnerSourceGroupOptionDTO>>> SearchGroups([FromQuery] PartnerLookupCommand model, CancellationToken ct)
        => await Service.SearchGroups(model, ct);

    /// <summary>Khách sạn đang xem đã có đối tác mặc định chưa (R-03-02-27).</summary>
    /// <param name="hotelId">Khách sạn đang xem.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cờ có / chưa.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetDefaultStatus")]
    public async Task<APIResponse<PartnerDefaultStatusDTO>> GetDefaultStatus([FromQuery] int? hotelId, CancellationToken ct)
        => await Service.GetDefaultStatus(hotelId, ct);

    /// <summary>Đối tác trùng mềm cho hộp cảnh báo M4 (R-03-02-8…10).</summary>
    /// <param name="value">Ba giá trị đang nhập + Id khi sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các đối tác trùng.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("FindDuplicates")]
    public async Task<APIResponse<List<PartnerDuplicateDTO>>> FindDuplicates([FromBody] FindPartnerDuplicatesCommand value, CancellationToken ct)
        => await Service.FindDuplicates(value, ct);

    /// <summary>Đếm tham chiếu một đối tác (hộp xoá M3).</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Bảng, số).</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<PartnerReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Đếm tham chiếu theo lô cho hộp đếm-trước của «Xoá hàng loạt».</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng có tham chiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<PartnerBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm đối tác vào khách sạn của vai trò.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, lỗi, hoặc cảnh báo trùng mềm.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<PartnerDTO>> Create([FromBody] CreatePartnerCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa đối tác.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, lỗi, hoặc cảnh báo trùng mềm.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<PartnerDTO>> Edit([FromBody] EditPartnerCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật đối tác không mặc định, không còn tham chiếu.</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<PartnerDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-03-02-35)
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt (cần <c>ConfirmIrreversible</c>); mặc định / còn tham chiếu bị loại.</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt.</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt (đối tác mặc định bị loại).</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (R-03-02-33/34)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel (theo bộ lọc hoặc đã chọn) — CHỈ khách sạn của vai trò; bộ lọc mang khách sạn khác ⇒ 403.</summary>
    /// <param name="request">Thân xuất chuẩn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<PartnerSearchPagedCommand> request, CancellationToken ct = default)
    {
        await Service.EnsureExportHotelAsync(request.Search?.HotelId, ct);
        return ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<Partner, PartnerDTO, PartnerSearchPagedCommand>(
                request, Service, module: "Partner", action: "export", ct: ct));
    }

    /// <summary>Tệp mẫu nhập .xlsx.</summary>
    /// <param name="excel">Dịch vụ Excel nhập của lõi.</param>
    /// <param name="import">Bộ nhập keyed <c>"Partner"</c>.</param>
    /// <returns>Tệp mẫu.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("Partner")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập từ tệp .xlsx; <c>dryRun=true</c> chỉ kiểm tra; ghi từng dòng hợp lệ qua Create, cảnh báo mềm nối vào lời nhắn dòng.</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="import">Bộ nhập keyed <c>"Partner"</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả theo số dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("Partner")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
