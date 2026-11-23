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
/// REST controller của nhóm đối tác (<see cref="PartnerGroup"/>) — route <c>api/main/PartnerGroup</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/partner-group</c>); tên controller = tên module = tên entity <c>PartnerGroup</c>.
/// THEO KHÁCH SẠN (H1): mọi endpoint GHI chỉ xử lý khách sạn của vai trò đang dùng (A-83) — lệnh Thêm / Sửa có thể mang <c>HotelId</c> chỉ để đối chiếu (khác ⇒ 403, A-88); bản ghi khách sạn khác ⇒ 403 (<c>HOTEL_ACCESS_DENIED</c>), đơn vị chưa gán khách sạn ⇒ 400
/// (<c>HOTEL_NOT_ASSIGNED</c>) do <c>HotelScopeViolationFilter</c> toàn cục. ĐỌC CHÉO khách sạn CHỈ-ĐỌC chỉ ở <c>SearchPaged</c> / <c>Count</c> / <c>Export</c> (chế độ bộ lọc) qua tham số <c>HotelId</c> (R-03-01-2).
/// 15 endpoint: SearchPaged · Count · GetById · SearchHotels · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate · Export · ImportTemplate · Import.
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm / danh sách khách sạn → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate / ImportTemplate / Import → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; Export → <c>Export</c>;
/// <c>HashRole = MD5("partnergroup/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class PartnerGroupController : BaseController<PartnerGroup, IPartnerGroupService>
{
    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ nhóm đối tác (giữ trong <c>Service</c> của lớp nền) và dịch vụ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ nhóm đối tác; <paramref name="exportService"/> — dịch vụ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ nhóm đối tác.</param>
    /// <param name="exportService">Dịch vụ xuất Excel theo cấu hình (<c>Export/PartnerGroup/export.json</c>).</param>
    public PartnerGroupController(IPartnerGroupService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang nhóm đối tác của khách sạn đang làm việc (mặc định 50 dòng, tối đa 100, Id giảm dần); <c>HotelId</c> khác ⇒ đọc chéo CHỈ-ĐỌC.</summary>
    /// <param name="model">Bộ lọc Khách sạn / Mã / Tên / Nhóm OTA / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang nhóm đối tác.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<PartnerGroupDTO>>> SearchPaged([FromQuery] PartnerGroupSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Khách sạn / Mã / Tên / Nhóm OTA).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] PartnerGroupCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp nhóm mới nhất theo Id (trước khi mở hộp sửa); nhóm của khách sạn khác ⇒ 403, không trả dữ liệu.</summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<PartnerGroupDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Danh sách khách sạn cho ô lọc Khách sạn (VW-07): mọi khách sạn đang Sử dụng + khách sạn của vai trò (<c>IsCurrent</c>); tối đa 10 mục khớp từ khoá.</summary>
    /// <param name="key">Từ khoá Mã / Tên (trống = 10 mục đầu).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các khách sạn chọn được.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchHotels")]
    public async Task<APIResponse<List<PartnerGroupHotelOptionDTO>>> SearchHotels([FromQuery] string? key, CancellationToken ct)
        => await Service.SearchHotels(key, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một nhóm theo từng bảng (Partner, Reservation, TicketPriceForDay, TicketPriceForHour, TicketPriceEALCheckIn) — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (G3).
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm — api.yaml, chờ coder chốt Index hay Edit).
    /// </summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng) chỉ gồm bảng có tổng &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<PartnerGroupReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp đếm-trước của «Xoá hàng loạt» — giao diện gọi TRƯỚC hộp xoá của lõi; rỗng ⇒ đi thẳng bước xoá.
    /// Quyền <c>Index</c> (đọc nông — api.yaml, chờ coder chốt Index hay Edit). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng có tổng tham chiếu &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<PartnerGroupBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm nhóm đối tác vào khách sạn của vai trò (<c>HotelId</c> do máy chủ gán; lệnh mang <c>HotelId</c> khác ⇒ 403).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<PartnerGroupDTO>> Create([FromBody] CreatePartnerGroupCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa nhóm đối tác (Mã sửa được; Ngừng sử dụng không bị chặn; cờ Nhóm OTA sửa mọi lúc).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<PartnerGroupDTO>> Edit([FromBody] EditPartnerGroupCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật nhóm đối tác khi không còn đối tác / đơn / bảng giá tham chiếu.</summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<PartnerGroupDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-03-01-12/13) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); dòng còn tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá.</summary>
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

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> (non-atomic, bỏ qua dòng đã Ngừng; KHÔNG chặn, KHÔNG cảnh báo đếm — R-03-01-12); quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (PRD 5.13–5.15)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách nhóm đối tác — 2 chế độ: bộ lọc đang áp (toàn bộ kết quả khớp, kể cả đang xem khách sạn khác — chỉ đọc) | <c>SelectedIds</c> («Xuất đã chọn», chỉ khách sạn của vai trò). Cột từ <c>Export/PartnerGroup/export.json</c>.</summary>
    /// <param name="request">Thân xuất chuẩn <see cref="ExportRequest{T}"/> với bộ lọc <see cref="PartnerGroupSearchPagedCommand"/>.</param>
    /// <param name="ct">Mã thông báo huỷ — dừng giữa các trang khi người dùng đóng trang.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<PartnerGroupSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<PartnerGroup, PartnerGroupDTO, PartnerGroupSearchPagedCommand>(
                request, Service, module: "PartnerGroup", action: "export", ct: ct));

    /// <summary>Tệp mẫu .xlsx (ghi chú + tiêu đề + dòng ví dụ) sinh từ <c>ImportSpec</c> — bốn cột Mã · Tên · Nhóm OTA · Trạng thái. Quyền Edit (nhập = thêm dòng).</summary>
    /// <param name="excel">Dịch vụ Excel nhập của lõi.</param>
    /// <param name="import">Bộ nhập keyed <c>"PartnerGroup"</c>.</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("PartnerGroup")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập từ tệp .xlsx (multipart <c>file</c>); <c>dryRun=true</c> chỉ kiểm tra toàn tệp, không ghi; <c>dryRun=false</c> ghi từng dòng hợp lệ qua Create (HotelId = khách sạn của vai trò), bỏ qua dòng lỗi. Quyền Edit.</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="import">Bộ nhập keyed <c>"PartnerGroup"</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập theo số dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("PartnerGroup")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
