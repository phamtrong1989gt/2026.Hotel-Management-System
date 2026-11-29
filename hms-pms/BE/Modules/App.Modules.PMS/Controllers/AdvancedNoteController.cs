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
/// REST controller của ghi chú nâng cao (<see cref="AdvancedNote"/>, danh mục THEO KHÁCH SẠN — A-97; client không gửi <c>HotelId</c>, bản ghi khách sạn khác ⇒ 403) — route <c>api/main/AdvancedNote</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/advanced-note</c>); tên controller = tên module = tên entity <c>AdvancedNote</c>.
/// 11 endpoint: SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate. KHÔNG Export / ImportTemplate / Import (dev chốt 2026-11-22).
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; KHÔNG quyền <c>Export</c>;
/// <c>HashRole = MD5("advancednote/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class AdvancedNoteController : BaseController<AdvancedNote, IAdvancedNoteService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ ghi chú nâng cao (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ ghi chú nâng cao.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ ghi chú nâng cao.</param>
    public AdvancedNoteController(IAdvancedNoteService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang ghi chú nâng cao (mặc định 50 dòng, tối đa 100, Id giảm dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Loại (kể cả «Chưa phân loại») / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang ghi chú nâng cao.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<AdvancedNoteDTO>>> SearchPaged([FromQuery] AdvancedNoteSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên / Loại).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] AdvancedNoteCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp ghi chú nâng cao mới nhất theo Id (trước khi mở hộp sửa).</summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<AdvancedNoteDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một ghi chú nâng cao theo từng bảng (RoomAdvancedNote) — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4).
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm — decisions #10, đã chốt 2026-11-21 ở module trước, áp theo khuôn).
    /// </summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<AdvancedNoteReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-05-23) — giao diện gọi TRƯỚC <c>BatchDeactivate</c>; rỗng ⇒ ngừng thẳng không cần hộp.
    /// Quyền <c>Index</c> (đọc nông — decisions #10). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đang Sử dụng có số đếm &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<AdvancedNoteBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm ghi chú nâng cao (cũng là đường của «Lưu và tạo mới tiếp» — giao diện gọi cùng hàm).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<AdvancedNoteDTO>> Create([FromBody] CreateAdvancedNoteCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa ghi chú nâng cao (không có luật xác nhận đổi tên).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<AdvancedNoteDTO>> Edit([FromBody] EditAdvancedNoteCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật ghi chú nâng cao khi không còn ghi chú gắn phòng tham chiếu.</summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<AdvancedNoteDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-01-05-21…23) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); dòng còn ghi chú gắn phòng tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá.</summary>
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

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> (non-atomic, bỏ qua dòng đã Ngừng); bước cảnh báo M6 là của giao diện; quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);
}
