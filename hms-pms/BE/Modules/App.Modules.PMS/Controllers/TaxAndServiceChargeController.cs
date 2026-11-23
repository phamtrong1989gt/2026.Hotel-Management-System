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
/// REST controller của mức thuế phí (<see cref="TaxAndServiceCharge"/>) — route <c>api/main/TaxAndServiceCharge</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/tax-and-service-charge</c>); tên controller = tên module = tên entity <c>TaxAndServiceCharge</c>.
/// THEO KHÁCH SẠN (H1): mọi endpoint chỉ xử lý khách sạn của vai trò đang dùng (A-83) — KHÔNG có tham số <c>HotelId</c>; bản ghi khách sạn khác ⇒ 403 (<c>HOTEL_ACCESS_DENIED</c>), đơn vị chưa gán khách sạn ⇒ 400 (<c>HOTEL_NOT_ASSIGNED</c>) do <c>HotelScopeViolationFilter</c> toàn cục.
/// 12 endpoint: SearchPaged · Count · GetById · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate · Export · ImportTemplate · Import. KHÔNG CountReferences (số tham chiếu luôn 0 — R-02-13-8).
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate / ImportTemplate / Import → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; Export → <c>Export</c>;
/// <c>HashRole = MD5("taxandservicecharge/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class TaxAndServiceChargeController : BaseController<TaxAndServiceCharge, ITaxAndServiceChargeService>
{
    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ mức thuế phí (giữ trong <c>Service</c> của lớp nền) và dịch vụ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ mức thuế phí; <paramref name="exportService"/> — dịch vụ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ mức thuế phí.</param>
    /// <param name="exportService">Dịch vụ xuất Excel theo cấu hình (<c>Export/TaxAndServiceCharge/export.json</c>).</param>
    public TaxAndServiceChargeController(ITaxAndServiceChargeService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang mức thuế phí của khách sạn đang làm việc (mặc định 50 dòng, tối đa 100, Loại rồi Mức tăng dần).</summary>
    /// <param name="model">Bộ lọc Loại / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang mức thuế phí.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<TaxAndServiceChargeDTO>>> SearchPaged([FromQuery] TaxAndServiceChargeSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Loại).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] TaxAndServiceChargeCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp mức mới nhất theo Id (trước khi mở hộp sửa); mức của khách sạn khác ⇒ 403, không trả dữ liệu.</summary>
    /// <param name="id">Id mức.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<TaxAndServiceChargeDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm mức thuế phí vào khách sạn đang làm việc (<c>HotelId</c> do máy chủ gán từ vai trò, không nhận từ client).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<TaxAndServiceChargeDTO>> Create([FromBody] CreateTaxAndServiceChargeCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa mức thuế phí (mức đang là mặc định của khách sạn không đổi Loại / Mức, không tắt được).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<TaxAndServiceChargeDTO>> Edit([FromBody] EditTaxAndServiceChargeCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật mức thuế phí (số tham chiếu luôn 0); mức đang là mặc định của khách sạn bị chặn.</summary>
    /// <param name="id">Id mức.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<TaxAndServiceChargeDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-02-13-8/10) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); dòng là mức mặc định của khách sạn bị loại (DEFAULT_LEVEL_LOCKED), dòng hợp lệ vẫn xoá.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> (non-atomic, bỏ qua dòng đã Sử dụng); quyền Edit như bản đơn (R67).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> (non-atomic, bỏ qua dòng đã Ngừng; dòng là mức mặc định của khách sạn bị chặn DEFAULT_LEVEL_LOCKED); quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (PRD 5.10–5.12)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách mức thuế phí — 2 chế độ: bộ lọc đang áp (toàn bộ kết quả khớp) | <c>SelectedIds</c> («Xuất đã chọn»); CHỈ mức của khách sạn đang làm việc. Cột từ <c>Export/TaxAndServiceCharge/export.json</c>.</summary>
    /// <param name="request">Thân xuất chuẩn <see cref="ExportRequest{T}"/> với bộ lọc <see cref="TaxAndServiceChargeSearchPagedCommand"/>.</param>
    /// <param name="ct">Mã thông báo huỷ — dừng giữa các trang khi người dùng đóng trang.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<TaxAndServiceChargeSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<TaxAndServiceCharge, TaxAndServiceChargeDTO, TaxAndServiceChargeSearchPagedCommand>(
                request, Service, module: "TaxAndServiceCharge", action: "export", ct: ct));

    /// <summary>Tệp mẫu .xlsx (ghi chú + tiêu đề + dòng ví dụ) sinh từ <c>ImportSpec</c> — hai cột Loại · Mức (%). Quyền Edit (nhập = thêm dòng).</summary>
    /// <param name="excel">Dịch vụ Excel nhập của lõi.</param>
    /// <param name="import">Bộ nhập keyed <c>"TaxAndServiceCharge"</c>.</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("TaxAndServiceCharge")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập từ tệp .xlsx (multipart <c>file</c>); <c>dryRun=true</c> chỉ kiểm tra toàn tệp, không ghi; <c>dryRun=false</c> ghi từng dòng hợp lệ qua Create (HotelId = khách sạn của vai trò), bỏ qua dòng lỗi. Quyền Edit.</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="import">Bộ nhập keyed <c>"TaxAndServiceCharge"</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập theo số dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("TaxAndServiceCharge")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
