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
/// REST controller của loại dịch vụ (<see cref="ServiceType"/>) — route <c>api/main/ServiceType</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/service-type</c>); tên controller = tên module = tên entity <c>ServiceType</c>. THEO KHÁCH SẠN (H1, A-84):
/// mọi endpoint chỉ thấy / ghi loại dịch vụ của khách sạn đang làm việc (suy từ vai trò — A-83, client KHÔNG gửi <c>HotelId</c>); bản ghi khách sạn khác ⇒ 403 qua <c>HotelScopeViolationFilter</c> (hàm theo Id) hoặc không thấy (hàm theo điều kiện / lô).
/// 14 endpoint: SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate · Export · ImportTemplate · Import.
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate / ImportTemplate / Import → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; Export → <c>Export</c>;
/// <c>HashRole = MD5("servicetype/&lt;action&gt;")</c> đăng ký ở SSO (script <c>sso-068</c>).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class ServiceTypeController : BaseController<ServiceType, IServiceTypeService>
{
    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ loại dịch vụ (giữ trong <c>Service</c> của lớp nền) và dịch vụ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ loại dịch vụ; <paramref name="exportService"/> — dịch vụ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ loại dịch vụ.</param>
    /// <param name="exportService">Dịch vụ xuất Excel theo cấu hình (<c>Export/ServiceType/export.json</c>).</param>
    public ServiceTypeController(IServiceTypeService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang loại dịch vụ của khách sạn đang làm việc (mặc định 50 dòng, tối đa 100, Mã tăng dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Bản chất / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang loại dịch vụ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ServiceTypeDTO>>> SearchPaged([FromQuery] ServiceTypeSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Ngừng sử dụng kèm số đếm (theo bộ lọc Mã / Tên / Bản chất).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] ServiceTypeCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp loại dịch vụ mới nhất theo Id (trước khi mở hộp sửa); thuộc khách sạn khác ⇒ 403.</summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ServiceTypeDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một loại dịch vụ theo từng bảng (Service) kèm số đang Sử dụng — giao diện gọi ngay khi mở hộp Sửa (khoá ba ô), TRƯỚC hộp xoá (M3) và khi Lưu với Trạng thái bật → tắt (M4).
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm [AI-PROPOSED]; điều phối đã chốt Index — như #3).
    /// </summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng, số đang Sử dụng) chỉ gồm bảng có Count &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<ServiceTypeReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-09-17) — giao diện gọi TRƯỚC <c>BatchDeactivate</c>; rỗng ⇒ ngừng thẳng không cần hộp. Quyền <c>Index</c> (đọc nông; điều phối đã chốt Index — như #3). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đang Sử dụng có số đếm &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<ServiceTypeBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm loại dịch vụ vào khách sạn đang làm việc (<c>HotelId</c> do máy chủ đặt).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<ServiceTypeDTO>> Create([FromBody] CreateServiceTypeCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa loại dịch vụ — ba thuộc tính khoá (Bản chất · Gắn phòng · Loại thanh toán) bị chặn khi đã có dịch vụ; Ngừng sử dụng bị chặn khi còn dịch vụ đang Sử dụng.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<ServiceTypeDTO>> Edit([FromBody] EditServiceTypeCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật loại dịch vụ khi không còn dịch vụ tham chiếu.</summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<ServiceTypeDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-02-09-16/18/19) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); dòng còn dịch vụ tham chiếu bị loại (IN_USE), dòng không thấy / khách sạn khác ⇒ NOT_FOUND, dòng hợp lệ vẫn xoá.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> (non-atomic, bỏ qua dòng đã Sử dụng, không điều kiện cha); quyền Edit như bản đơn (R67).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> (non-atomic, bỏ qua dòng đã Ngừng; dòng còn dịch vụ đang Sử dụng bị chặn HAS_ACTIVE_CHILD); bước cảnh báo M6 là của giao diện; quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (R-02-09-22, prep-prompt)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách loại dịch vụ của khách sạn đang làm việc — 2 chế độ: bộ lọc đang áp (toàn bộ kết quả khớp) | <c>SelectedIds</c> («Xuất đã chọn»). Cột từ <c>Export/ServiceType/export.json</c>.</summary>
    /// <param name="request">Thân xuất chuẩn <see cref="ExportRequest{T}"/> với bộ lọc <see cref="ServiceTypeSearchPagedCommand"/>.</param>
    /// <param name="ct">Mã thông báo huỷ — dừng giữa các trang khi người dùng đóng trang.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<ServiceTypeSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<ServiceType, ServiceTypeDTO, ServiceTypeSearchPagedCommand>(
                request, Service, module: "ServiceType", action: "export", ct: ct));

    /// <summary>Tệp mẫu .xlsx (ghi chú + tiêu đề + dòng ví dụ) sinh từ <c>ImportSpec</c> — sáu cột Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái. Quyền Edit (nhập = thêm dòng).</summary>
    /// <param name="excel">Dịch vụ Excel nhập của lõi.</param>
    /// <param name="import">Bộ nhập keyed <c>"ServiceType"</c>.</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("ServiceType")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập từ tệp .xlsx (multipart <c>file</c>) vào khách sạn đang làm việc; <c>dryRun=true</c> chỉ kiểm tra toàn tệp, không ghi; <c>dryRun=false</c> ghi từng dòng hợp lệ qua Create, bỏ qua dòng lỗi. Quyền Edit.</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="import">Bộ nhập keyed <c>"ServiceType"</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập theo số dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("ServiceType")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
