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
/// REST controller của tầng (<see cref="Floor"/>) — route <c>api/main/Floor</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/floor</c>); tên controller = tên module = tên entity <c>Floor</c>.
/// THEO KHÁCH SẠN (H1): mọi endpoint chỉ xử lý khách sạn của vai trò đang dùng (A-83) — KHÔNG có tham số <c>HotelId</c>; bản ghi khách sạn khác ⇒ 403 (<c>HOTEL_ACCESS_DENIED</c>), đơn vị chưa gán khách sạn ⇒ 400 (<c>HOTEL_NOT_ASSIGNED</c>) do <c>HotelScopeViolationFilter</c> toàn cục.
/// 14 endpoint: SearchPaged · Count · GetById · GetNextOrder · SearchZones · SearchActiveZones · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate. KHÔNG Export / ImportTemplate / Import (dev chốt 2026-11-22).
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm / điền sẵn Thứ tự / nạp khu vực → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>;
/// <c>HashRole = MD5("floor/&lt;action&gt;")</c> đăng ký ở SSO. <c>SearchZones</c> / <c>SearchActiveZones</c> đặt Ở ĐÂY (điều phối chốt 2026-11-22: KHÔNG sửa <c>ZoneController</c>).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class FloorController : BaseController<Floor, IFloorService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ tầng (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ tầng.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ tầng.</param>
    public FloorController(IFloorService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang tầng của khách sạn đang làm việc (mặc định 50 dòng, tối đa 100, Thứ tự rồi Mã tăng dần).</summary>
    /// <param name="model">Bộ lọc Khu vực / Mã / Tên / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang tầng (kèm tên khu vực).</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<FloorDTO>>> SearchPaged([FromQuery] FloorSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Khu vực / Mã / Tên).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] FloorCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp tầng mới nhất theo Id (trước khi mở hộp sửa); tầng của khách sạn khác ⇒ 403, không trả dữ liệu.</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi (kèm tên khu vực), hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<FloorDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Thứ tự ĐIỀN SẴN khi mở hộp THÊM / đổi khu vực trong hộp thêm (R-02-03-9): Thứ tự lớn nhất của mọi tầng CÙNG KHU VỰC (kể cả Ngừng sử dụng) + 1; chưa có ⇒ 1; lớn nhất đã là 9999 ⇒ 9999. Chỉ ĐỌC, không tự tăng khi lưu.
    /// Khu vực của khách sạn khác ⇒ 403. Quyền <c>Index</c> (đọc nông — api.yaml [AI-PROPOSED]).
    /// </summary>
    /// <param name="model">Khu vực đang chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetNextOrder")]
    public async Task<APIResponse<FloorNextOrderDTO>> GetNextOrder([FromQuery] FloorNextOrderCommand model, CancellationToken ct)
        => await Service.GetNextOrder(model, ct);

    /// <summary>Ô LỌC Khu vực ở tiêu đề cột: khu vực của khách sạn đang mở, MỌI trạng thái, mã / tên chứa từ khoá, tối đa 20 mục. Quyền <c>Index</c> (đọc nông — api.yaml [AI-PROPOSED]).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn (Id, Mã, Tên, nhãn).</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchZones")]
    public async Task<APIResponse<List<FloorZoneOptionDTO>>> SearchZones([FromQuery] FloorZoneLookupCommand model, CancellationToken ct)
        => await Service.SearchZones(model, ct);

    /// <summary>Ô CHỌN Khu vực của hộp THÊM: như <c>SearchZones</c> nhưng CHỈ khu vực đang Sử dụng (R-02-03-11); máy chủ vẫn kiểm lại ở Create. Quyền <c>Index</c> (đọc nông — api.yaml [AI-PROPOSED]).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn (Id, Mã, Tên, nhãn) của khu vực đang Sử dụng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchActiveZones")]
    public async Task<APIResponse<List<FloorZoneOptionDTO>>> SearchActiveZones([FromQuery] FloorZoneLookupCommand model, CancellationToken ct)
        => await Service.SearchActiveZones(model, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một tầng (<c>Room.FloorId</c>; kèm số phòng đang Sử dụng) — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4) / g-note CHILD_ACTIVE.
    /// Tầng của khách sạn khác ⇒ 403, không đếm. Quyền <c>Index</c> (đọc nông, chỉ số đếm — api.yaml; điều phối chốt Index).
    /// </summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<FloorReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-03-13) — giao diện gọi TRƯỚC <c>BatchDeactivate</c>; rỗng ⇒ ngừng thẳng không cần hộp.
    /// Quyền <c>Index</c> (đọc nông — api.yaml; điều phối chốt Index). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đang Sử dụng có tổng tham chiếu &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<FloorBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm tầng vào một khu vực đang Sử dụng của khách sạn đang làm việc (<c>HotelId</c> do máy chủ gán từ vai trò, không nhận từ client).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<FloorDTO>> Create([FromBody] CreateFloorCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa tầng — khu vực KHÔNG đổi; chặn bật lại khi khu vực đang Ngừng sử dụng, chặn Ngừng sử dụng khi còn phòng đang Sử dụng.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<FloorDTO>> Edit([FromBody] EditFloorCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật tầng khi không còn phòng tham chiếu.</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<FloorDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-02-03-11/12/13/14) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); dòng còn phòng tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> (non-atomic, bỏ qua dòng đã Sử dụng; dòng dưới khu vực đang Ngừng sử dụng bị chặn PARENT_INACTIVE theo dòng); quyền Edit như bản đơn (R67).</summary>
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
}
