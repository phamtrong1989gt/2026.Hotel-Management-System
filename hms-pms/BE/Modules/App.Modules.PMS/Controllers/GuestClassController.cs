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
/// REST controller của hạng khách (<see cref="GuestClass"/>, danh mục THEO KHÁCH SẠN — A-97; client không gửi <c>HotelId</c>) — route <c>api/main/GuestClass</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/guest-class</c>).
/// 7 endpoint: SearchPaged · Count · GetById · Create · Edit · Delete · CountReferences. KHÔNG có Export / Import / BatchDelete (UI-01-02-2).
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc → <c>Index</c>; Create / Edit → <c>Edit</c>; Delete → <c>Delete</c>; <c>HashRole = MD5("guestclass/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class GuestClassController : BaseController<GuestClass, IGuestClassService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ hạng khách (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ hạng khách. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ hạng khách.</param>
    public GuestClassController(IGuestClassService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang hạng khách (mặc định 50 dòng, tối đa 100, Id giảm dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang hạng khách.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<GuestClassDTO>>> SearchPaged([FromQuery] GuestClassSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] GuestClassCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp hạng khách mới nhất theo Id (trước khi mở hộp sửa).</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<GuestClassDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một hạng khách theo từng bảng — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4).
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm — decisions #5, chờ coder chốt Index hay Edit).
    /// </summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<GuestClassReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm hạng khách.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<GuestClassDTO>> Create([FromBody] CreateGuestClassCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa hạng khách.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<GuestClassDTO>> Edit([FromBody] EditGuestClassCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật hạng khách khi không còn khách tham chiếu.</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<GuestClassDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);
}
