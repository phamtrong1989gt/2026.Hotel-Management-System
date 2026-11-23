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
/// API phòng (MOD-02 · F-02-05; Quản trị viên) — route <c>api/main/Room</c>. 22 endpoint (≤ 25 — R35; phần Phòng thông nhau / Ghi chú nâng cao gắn phòng tách sang <c>RoomConnectionController</c> / <c>RoomAdvancedNoteController</c> — A-90 mục 1).
/// Quyền (mỗi action đúng MỘT quyền — R67/R73): <c>Index</c> (đọc: danh sách, chip, theo Id, Thứ tự điền sẵn, các ô chọn, đếm tham chiếu) · <c>Edit</c> (thêm / sửa / xem trước cổng GATE-08 / tạo theo dải / ba thao tác hàng loạt / nhập Excel) · <c>Delete</c> · <c>Export</c>.
/// KHÔNG xoá hàng loạt / bật lại hàng loạt (R-02-05-43) và KHÔNG khoá phòng hàng loạt (R-02-05-40 → module #12). Controller chỉ gọi dịch vụ — không chứa nghiệp vụ.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class RoomController : BaseController<Room, IRoomService>
{
    private readonly IExportService _exportService;

    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ phòng; <paramref name="exportService"/> — bộ xuất Excel của lõi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ phòng.</param>
    /// <param name="exportService">Bộ xuất Excel.</param>
    public RoomController(IRoomService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách phòng phân trang / lọc / sắp (R-02-05-19).</summary>
    /// <param name="model">Bộ lọc, trang, sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<RoomDTO>>> SearchPaged([FromQuery] RoomSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Đếm theo Trạng thái cho hàng chip.</summary>
    /// <param name="model">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] RoomCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp phòng mới nhất theo Id (kèm số tham chiếu DC-12).</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<RoomDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Thứ tự điền sẵn của một tầng (lớn nhất + 1).</summary>
    /// <param name="model">Tầng cần tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự gợi ý.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetNextOrder")]
    public async Task<APIResponse<RoomNextOrderDTO>> GetNextOrder([FromQuery] RoomNextOrderCommand model, CancellationToken ct)
        => await Service.GetNextOrder(model, ct);

    /// <summary>Ô chọn Khu vực (loại Hotel, đang Sử dụng).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khu vực rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchZones")]
    public async Task<APIResponse<List<RoomZoneOptionDTO>>> SearchZones([FromQuery] RoomLookupCommand model, CancellationToken ct)
        => await Service.SearchZones(model, ct);

    /// <summary>Ô chọn Tầng phụ thuộc Khu vực.</summary>
    /// <param name="model">Khu vực + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tầng rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchFloors")]
    public async Task<APIResponse<List<RoomFloorOptionDTO>>> SearchFloors([FromQuery] RoomFloorLookupCommand model, CancellationToken ct)
        => await Service.SearchFloors(model, ct);

    /// <summary>Ô chọn Loại phòng (đang Sử dụng).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại phòng rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchRoomTypes")]
    public async Task<APIResponse<List<RoomTypeLookupDTO>>> SearchRoomTypes([FromQuery] RoomLookupCommand model, CancellationToken ct)
        => await Service.SearchRoomTypes(model, ct);

    /// <summary>Ô chọn Ghi chú nâng cao cho hộp hàng loạt «Gán ghi chú».</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ghi chú rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchAdvancedNotes")]
    public async Task<APIResponse<List<RoomNoteOptionDTO>>> SearchAdvancedNotes([FromQuery] RoomLookupCommand model, CancellationToken ct)
        => await Service.SearchAdvancedNotes(model, ct);

    /// <summary>Đếm tham chiếu DC-12 của một phòng.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng «bảng — số dòng».</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<RoomReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Đếm tham chiếu của nhiều phòng đã chọn (hộp B24 «Ngừng sử dụng hàng loạt»).</summary>
    /// <param name="req">Lô phòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng đang Sử dụng còn tham chiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<RoomBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Xem trước kết quả cổng GATE-08 cho một tập phòng — KHÔNG ghi.</summary>
    /// <param name="value">Tập phòng + loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hợp lệ / Cảnh báo / Chặn từng phòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("CheckGate")]
    public async Task<APIResponse<List<RoomGateItemDTO>>> CheckGate([FromBody] RoomGateCheckCommand value, CancellationToken ct)
        => await Service.CheckGate(value, ct);

    /// <summary>Thêm phòng.</summary>
    /// <param name="value">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<RoomDTO>> Create([FromBody] CreateRoomCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa phòng.</summary>
    /// <param name="value">Lệnh sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<RoomDTO>> Edit([FromBody] EditRoomCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật phòng khi không còn tham chiếu.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng vừa xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<RoomDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    /// <summary>Tạo theo dải — Xem trước (không ghi).</summary>
    /// <param name="value">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng Hợp lệ / Bỏ qua / Chặn.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("PreviewRange")]
    public async Task<APIResponse<RoomRangeResultDTO>> PreviewRange([FromBody] RoomRangeCommand value, CancellationToken ct)
        => await Service.PreviewRange(value, ct);

    /// <summary>Tạo theo dải — ghi từng phòng một giao dịch.</summary>
    /// <param name="value">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả từng mã.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("CreateRange")]
    public async Task<APIResponse<RoomRangeResultDTO>> CreateRange([FromBody] RoomRangeCommand value, CancellationToken ct)
        => await Service.CreateRange(value, ct);

    /// <summary>Hàng loạt: Đổi loại phòng.</summary>
    /// <param name="req">Lô phòng + loại phòng mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchChangeRoomType")]
    public async Task<APIResponse<BatchActionResult>> BatchChangeRoomType([FromBody] RoomBatchChangeTypeRequest req, CancellationToken ct)
        => await Service.BatchChangeRoomTypeAsync(req, ct);

    /// <summary>Hàng loạt: Gán ghi chú nâng cao.</summary>
    /// <param name="req">Lô phòng + ghi chú.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchAssignNote")]
    public async Task<APIResponse<BatchActionResult>> BatchAssignNote([FromBody] RoomBatchAssignNoteRequest req, CancellationToken ct)
        => await Service.BatchAssignNoteAsync(req, ct);

    /// <summary>Hàng loạt: Ngừng sử dụng.</summary>
    /// <param name="req">Lô phòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách phòng (theo bộ lọc hoặc «Xuất đã chọn»).</summary>
    /// <param name="request">Yêu cầu xuất (chế độ bộ lọc / SelectedIds).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp .xlsx hoặc lỗi 400.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<RoomSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<Room, RoomDTO, RoomSearchPagedCommand>(
                request, Service, module: "Room", action: "export", ct: ct));

    /// <summary>Tải mẫu nhập Excel phòng.</summary>
    /// <param name="excel">Bộ dựng tệp Excel của lõi.</param>
    /// <param name="import">Bộ nhập phòng (keyed «Room»).</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("Room")] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập Excel phòng (chạy thử hoặc ghi thật).</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm, không ghi.</param>
    /// <param name="import">Bộ nhập phòng (keyed «Room»).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả theo từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("Room")] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
