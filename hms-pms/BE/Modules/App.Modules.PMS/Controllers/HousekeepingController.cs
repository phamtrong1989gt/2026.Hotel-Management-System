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
/// API cập nhật trạng thái buồng phòng (MOD-05 · F-05-03, module #30 — K65; A-117) — route <c>api/main/Housekeeping</c>. Quyền theo <c>Controller/Action</c> ở SSO (A-09): đọc ⇒ <c>Index</c>;
/// mọi lệnh ghi (một phòng, đổi nhanh, lô, thử lại, tiếp tục — thao tác con của K65, A-18) ⇒ quyền RIÊNG <c>Update</c> (tệp luồng §3, R-05-03-38). Không Xuất / Nhập Excel; không Thêm / Xoá (R-05-03-3).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class HousekeepingController : BaseController<Room, IHousekeepingService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ buồng phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ buồng phòng.</param>
    public HousekeepingController(IHousekeepingService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ (Index)
    // ──────────────────────────────────────────

    /// <summary>Lưới phòng (tập hiển thị) — phân trang / lọc / sắp ở máy chủ.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<HousekeepingRoomDTO>>> SearchPaged([FromQuery] HousekeepingSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip Buồng phòng.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EHousekeepingStatus>>>> Count([FromQuery] HousekeepingCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp lại một phòng cho hộp M1.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id:int}")]
    public async Task<APIResponse<HousekeepingRoomDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Ngày hệ thống + CF-10 + CF-11 cho hộp lô.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<HousekeepingContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>«Chọn tất cả theo bộ lọc».</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SelectAll")]
    public async Task<APIResponse<HousekeepingSelectAllDTO>> SelectAll([FromQuery] HousekeepingSearchPagedCommand model, CancellationToken ct)
        => await Service.SelectAll(model, ct);

    /// <summary>Danh sách chọn Khu vực cho ô lọc cột.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khu vực.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchZones")]
    public async Task<APIResponse<List<HousekeepingOptionDTO>>> SearchZones([FromQuery] HousekeepingLookupCommand model, CancellationToken ct)
        => await Service.SearchZones(model, ct);

    /// <summary>Danh sách chọn Tầng cho ô lọc cột.</summary>
    /// <param name="model">Từ khoá + khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tầng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchFloors")]
    public async Task<APIResponse<List<HousekeepingOptionDTO>>> SearchFloors([FromQuery] HousekeepingLookupCommand model, CancellationToken ct)
        => await Service.SearchFloors(model, ct);

    /// <summary>Danh sách chọn Loại phòng cho ô lọc cột.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchRoomTypes")]
    public async Task<APIResponse<List<HousekeepingOptionDTO>>> SearchRoomTypes([FromQuery] HousekeepingLookupCommand model, CancellationToken ct)
        => await Service.SearchRoomTypes(model, ct);

    /// <summary>Bảng kết quả gộp của một ý định lô.</summary>
    /// <param name="model">Mã ý định gốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetBatch")]
    public async Task<APIResponse<HousekeepingBatchResultDTO>> GetBatch([FromQuery] HousekeepingBatchQueryCommand model, CancellationToken ct)
        => await Service.GetBatch(model, ct);

    // ──────────────────────────────────────────
    // ── WRITE (Update — K65)
    // ──────────────────────────────────────────

    /// <summary>K65 M1 — cập nhật một phòng.</summary>
    /// <param name="value">Lệnh cập nhật.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Update")]
    [HttpPost("Update")]
    public async Task<APIResponse<HousekeepingUpdateResultDTO>> Update([FromBody] HousekeepingUpdateCommand value, CancellationToken ct)
        => await Service.Update(value, ct);

    /// <summary>K65 M2 — đổi nhanh.</summary>
    /// <param name="value">Lệnh đổi nhanh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Update")]
    [HttpPost("QuickUpdate")]
    public async Task<APIResponse<HousekeepingUpdateResultDTO>> QuickUpdate([FromBody] HousekeepingQuickUpdateCommand value, CancellationToken ct)
        => await Service.QuickUpdate(value, ct);

    /// <summary>K65 M3 — đặt trạng thái cho nhiều phòng.</summary>
    /// <param name="value">Lệnh lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    [AuthorizePermission("Update")]
    [HttpPost("BatchUpdate")]
    public async Task<APIResponse<HousekeepingBatchResultDTO>> BatchUpdate([FromBody] HousekeepingBatchCommand value, CancellationToken ct)
        => await Service.BatchUpdate(value, ct);

    /// <summary>M3 — Thử lại dòng lỗi.</summary>
    /// <param name="value">Lệnh Thử lại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    [AuthorizePermission("Update")]
    [HttpPost("BatchRetry")]
    public async Task<APIResponse<HousekeepingBatchResultDTO>> BatchRetry([FromBody] HousekeepingBatchRetryCommand value, CancellationToken ct)
        => await Service.BatchRetry(value, ct);

    /// <summary>M4 — Tiếp tục lô Dừng do ERR-DAY.</summary>
    /// <param name="value">Lệnh Tiếp tục.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    [AuthorizePermission("Update")]
    [HttpPost("BatchResume")]
    public async Task<APIResponse<HousekeepingBatchResultDTO>> BatchResume([FromBody] HousekeepingBatchResumeCommand value, CancellationToken ct)
        => await Service.BatchResume(value, ct);
}
