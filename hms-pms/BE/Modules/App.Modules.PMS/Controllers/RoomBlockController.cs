using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Khoá phòng (MOD-02 · F-02-06, module #12) — 8 endpoint (≤ 25, R35): đọc ×3 (Index) · K78 / K79 / K80 + khoá hàng loạt (quyền RIÊNG Create · Extend · Close · BatchCreate) · Xuất Excel. KHÔNG Sửa / Xoá khoá (R-02-06-6), KHÔNG Nhập Excel. Route <c>api/main/RoomBlock</c>.
/// Controller KHÔNG có menu riêng (mở từ menu ⋮ của dòng phòng ở màn Room) ⇒ đăng ký chức năng ẨN ở SSO. Action <c>CreateRoomBlock</c> thay tên chuẩn <c>Create</c> để có quyền RIÊNG <c>RoomBlock/Create</c> (bảng R67 ép <c>Create</c> ⇒ <c>Edit</c> — khuôn <c>Hotel/CreateHotel</c>).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class RoomBlockController : BaseController<RoomBlock, IRoomBlockService>
{
    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ khoá phòng; <paramref name="exportService"/> — dịch vụ xuất Excel của lõi. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ khoá phòng.</param>
    /// <param name="exportService">Dịch vụ xuất Excel.</param>
    public RoomBlockController(IRoomBlockService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách khoá của MỘT phòng (phân trang, lọc Loại / Trạng thái, mới nhất trước — R-02-06-28).</summary>
    /// <param name="model">RoomId · Type · State + phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang khoá.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<RoomBlockDTO>>> SearchPaged([FromQuery] RoomBlockSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip Tất cả · Đang hiệu lực · Đã đóng.</summary>
    /// <param name="model">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<ERoomBlockState>>>> Count([FromQuery] RoomBlockCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Ngày hệ thống của khách sạn (ô «Ngày bắt đầu» mặc định).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetSystemDate")]
    public async Task<APIResponse<RoomBlockSystemDateDTO>> GetSystemDate(CancellationToken ct)
        => await Service.GetSystemDate(ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>K78 — khoá phòng (quyền RIÊNG <c>RoomBlock/Create</c>).</summary>
    /// <param name="value">Lệnh khoá phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá vừa ghi + cảnh báo.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateRoomBlock")]
    public async Task<APIResponse<RoomBlockSaveResultDTO>> CreateRoomBlock([FromBody] CreateRoomBlockCommand value, CancellationToken ct)
        => await Service.CreateRoomBlock(value, ct);

    /// <summary>K79 — gia hạn khoá (quyền RIÊNG <c>RoomBlock/Extend</c>).</summary>
    /// <param name="value">Lệnh gia hạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá mới + cảnh báo.</returns>
    [AuthorizePermission("Extend")]
    [HttpPost("ExtendRoomBlock")]
    public async Task<APIResponse<RoomBlockSaveResultDTO>> ExtendRoomBlock([FromBody] ExtendRoomBlockCommand value, CancellationToken ct)
        => await Service.ExtendRoomBlock(value, ct);

    /// <summary>K80 — đóng khoá, nút «Mở khoá» (quyền RIÊNG <c>RoomBlock/Close</c>).</summary>
    /// <param name="value">Lệnh đóng khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá đã đóng.</returns>
    [AuthorizePermission("Close")]
    [HttpPost("CloseRoomBlock")]
    public async Task<APIResponse<RoomBlockDTO>> CloseRoomBlock([FromBody] CloseRoomBlockCommand value, CancellationToken ct)
        => await Service.CloseRoomBlock(value, ct);

    /// <summary>Khoá phòng HÀNG LOẠT (quyền RIÊNG <c>RoomBlock/BatchCreate</c> — Quản trị viên).</summary>
    /// <param name="req">Lô phòng + bộ giá trị khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    [AuthorizePermission("BatchCreate")]
    [HttpPost("BatchCreate")]
    public async Task<APIResponse<BatchActionResult>> BatchCreate([FromBody] RoomBlockBatchCreateRequest req, CancellationToken ct)
        => await Service.BatchCreateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách khoá của phòng đang mở (theo chip lọc; cột từ <c>Export/RoomBlock/export.json</c>).</summary>
    /// <param name="request">Chế độ «đã chọn» (Id) hoặc theo bộ lọc (Search, có RoomId).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<RoomBlockSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<RoomBlock, RoomBlockDTO, RoomBlockSearchPagedCommand>(
                request, Service, module: "RoomBlock", action: "export", ct: ct));
}
