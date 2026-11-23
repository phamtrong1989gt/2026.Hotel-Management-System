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
/// REST controller của loại phòng (<see cref="RoomType"/>) — route <c>api/main/RoomType</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/room-type</c>); tên controller = tên module = tên entity <c>RoomType</c>.
/// THEO KHÁCH SẠN (H1): mọi endpoint chỉ xử lý khách sạn của vai trò đang dùng (A-83) — KHÔNG có tham số <c>HotelId</c>; bản ghi khách sạn khác ⇒ 403 (<c>HOTEL_ACCESS_DENIED</c>), đơn vị chưa gán khách sạn ⇒ 400 (<c>HOTEL_NOT_ASSIGNED</c>) do <c>HotelScopeViolationFilter</c> toàn cục.
/// 15 endpoint: SearchPaged · Count · GetById · GetNextOrder · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate · Export · ImportTemplate · Import.
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm / điền sẵn Thứ tự → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate / ImportTemplate / Import → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; Export → <c>Export</c>;
/// <c>HashRole = MD5("roomtype/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class RoomTypeController : BaseController<RoomType, IRoomTypeService>
{
    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ loại phòng (giữ trong <c>Service</c> của lớp nền) và dịch vụ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ loại phòng; <paramref name="exportService"/> — dịch vụ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ loại phòng.</param>
    /// <param name="exportService">Dịch vụ xuất Excel theo cấu hình (<c>Export/RoomType/export.json</c>).</param>
    public RoomTypeController(IRoomTypeService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang loại phòng của khách sạn đang làm việc (mặc định 50 dòng, tối đa 100, Thứ tự rồi Mã tăng dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Sức chứa / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang loại phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<RoomTypeDTO>>> SearchPaged([FromQuery] RoomTypeSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên / Sức chứa).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] RoomTypeCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp loại phòng mới nhất theo Id (trước khi mở hộp sửa); loại phòng của khách sạn khác ⇒ 403, không trả dữ liệu.</summary>
    /// <param name="id">Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<RoomTypeDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Thứ tự ĐIỀN SẴN khi mở hộp THÊM (R-02-04-9): Thứ tự lớn nhất của mọi loại phòng cùng khách sạn (kể cả Ngừng sử dụng) + 1; chưa có ⇒ 1; lớn nhất đã là 9999 ⇒ 9999. Chỉ ĐỌC, không tự tăng khi lưu. Quyền <c>Index</c> (đọc nông — api.yaml [AI-PROPOSED]).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetNextOrder")]
    public async Task<APIResponse<RoomTypeNextOrderDTO>> GetNextOrder(CancellationToken ct)
        => await Service.GetNextOrder(ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một loại phòng theo từng bảng (Room · ReservationRoom · RoomMoveHistory · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn · NightAuditAvailability; kèm số phòng đang Sử dụng ở phần tử Room) —
    /// giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4) / g-note CHILD_ACTIVE. Quyền <c>Index</c> (đọc nông, chỉ số đếm — api.yaml; điều phối chốt Index).
    /// </summary>
    /// <param name="id">Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<RoomTypeReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-04-12) — giao diện gọi TRƯỚC <c>BatchDeactivate</c>; rỗng ⇒ ngừng thẳng không cần hộp.
    /// Quyền <c>Index</c> (đọc nông — api.yaml; điều phối chốt Index). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đang Sử dụng có tổng tham chiếu &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<RoomTypeBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm loại phòng vào khách sạn đang làm việc (<c>HotelId</c> do máy chủ gán từ vai trò, không nhận từ client).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<RoomTypeDTO>> Create([FromBody] CreateRoomTypeCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa loại phòng (chặn Ngừng sử dụng khi còn phòng đang Sử dụng).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<RoomTypeDTO>> Edit([FromBody] EditRoomTypeCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật loại phòng khi không còn tham chiếu ở 8 cột của 7 bảng.</summary>
    /// <param name="id">Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<RoomTypeDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-02-04-11/12/13) — quyền theo hành động đơn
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

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> (non-atomic, bỏ qua dòng đã Ngừng; dòng còn phòng đang Sử dụng bị chặn CHILD_ACTIVE); bước cảnh báo M6 là của giao diện; quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (PRD 5.12–5.14)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách loại phòng — 2 chế độ: bộ lọc đang áp (toàn bộ kết quả khớp, qua <c>SearchPagedAsync</c>) | <c>SelectedIds</c> («Xuất đã chọn», <c>ExportService</c> đọc bằng <c>GetByIdsAsync</c> có phạm vi ⇒ 403 khi chứa Id khách sạn khác); CHỈ loại phòng của khách sạn đang làm việc. Cột từ <c>Export/RoomType/export.json</c>.</summary>
    /// <param name="request">Thân xuất chuẩn <see cref="ExportRequest{T}"/> với bộ lọc <see cref="RoomTypeSearchPagedCommand"/>.</param>
    /// <param name="ct">Mã thông báo huỷ — dừng giữa các trang khi người dùng đóng trang.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<RoomTypeSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<RoomType, RoomTypeDTO, RoomTypeSearchPagedCommand>(
                request, Service, module: "RoomType", action: "export", ct: ct));

    /// <summary>Tệp mẫu .xlsx (ghi chú + tiêu đề + dòng ví dụ) sinh từ <c>ImportSpec</c> — năm cột Mã · Tên · Sức chứa · Thứ tự · Trạng thái. Quyền Edit (nhập = thêm dòng).</summary>
    /// <param name="excel">Dịch vụ Excel nhập của lõi.</param>
    /// <param name="import">Bộ nhập keyed <c>"RoomType"</c>.</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("RoomType")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập từ tệp .xlsx (multipart <c>file</c>); <c>dryRun=true</c> chỉ kiểm tra toàn tệp, không ghi; <c>dryRun=false</c> ghi từng dòng hợp lệ qua Create (HotelId = khách sạn của vai trò), bỏ qua dòng lỗi. Quyền Edit.</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="import">Bộ nhập keyed <c>"RoomType"</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập theo số dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("RoomType")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
