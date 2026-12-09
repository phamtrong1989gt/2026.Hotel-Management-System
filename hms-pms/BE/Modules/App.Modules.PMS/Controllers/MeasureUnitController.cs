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
/// REST controller của đơn vị tính (<see cref="Unit"/>) — route <c>api/main/MeasureUnit</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/measure-unit</c>); tên controller = tên module <c>MeasureUnit</c> (D-02, S9), entity gốc <c>Unit</c>.
/// 7 endpoint: SearchPaged · Count · GetById · Create · Edit · Delete · CountReferences. KHÔNG có Export / Import / BatchDelete (UI-01-03-2).
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc → <c>Index</c>; Create / Edit → <c>Edit</c>; Delete → <c>Delete</c>; <c>HashRole = MD5("measureunit/&lt;action&gt;")</c> đăng ký ở SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class MeasureUnitController : BaseController<Unit, IUnitService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ đơn vị tính (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ đơn vị tính. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ đơn vị tính.</param>
    public MeasureUnitController(IUnitService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang đơn vị tính (mặc định 50 dòng, tối đa 100, Id giảm dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang đơn vị tính.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<UnitDTO>>> SearchPaged([FromQuery] UnitSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] UnitCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp đơn vị tính mới nhất theo Id (trước khi mở hộp sửa).</summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<UnitDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một đơn vị tính theo từng bảng (Service, Product) — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4) / cảnh báo đổi tên (M5).
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm — decisions #7, chờ coder chốt Index hay Edit).
    /// </summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<UnitReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm đơn vị tính.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<UnitDTO>> Create([FromBody] CreateUnitCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa đơn vị tính (Mã không đổi được sau khi tạo; đơn vị đã có dịch vụ / sản phẩm dùng thì không đổi được Tên — máy chủ ép).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<UnitDTO>> Edit([FromBody] EditUnitCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật đơn vị tính khi không còn dịch vụ / sản phẩm tham chiếu.</summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<UnitDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);
}
