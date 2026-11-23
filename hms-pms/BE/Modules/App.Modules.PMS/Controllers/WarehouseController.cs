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
/// REST controller của kho (<see cref="Warehouse"/>) — route <c>api/main/Warehouse</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/warehouse</c>); tên controller = tên module = tên entity <c>Warehouse</c>.
/// THEO KHÁCH SẠN (H1): mọi endpoint chỉ xử lý khách sạn của vai trò đang dùng (A-83) — KHÔNG có tham số <c>HotelId</c>; bản ghi khách sạn khác ⇒ 403 (<c>HOTEL_ACCESS_DENIED</c>), đơn vị chưa gán khách sạn ⇒ 400 (<c>HOTEL_NOT_ASSIGNED</c>) do <c>HotelScopeViolationFilter</c> toàn cục.
/// 11 endpoint: SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate. KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) nên không có quyền <c>Export</c>.
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; <c>HashRole = MD5("warehouse/&lt;action&gt;")</c> đăng ký ở SSO (script sso-071).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class WarehouseController : BaseController<Warehouse, IWarehouseService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ kho (giữ trong <c>Service</c> của lớp nền). Tham số: <paramref name="service"/> — dịch vụ kho.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ kho.</param>
    public WarehouseController(IWarehouseService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang kho của khách sạn đang làm việc (mặc định 50 dòng, tối đa 100, Mã tăng dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang kho.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<WarehouseDTO>>> SearchPaged([FromQuery] WarehouseSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] WarehouseCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp kho mới nhất theo Id (trước khi mở hộp sửa); kho của khách sạn khác ⇒ 403, không trả dữ liệu.</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<WarehouseDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một kho theo từng bảng (Service kèm số đang Sử dụng + ≤ 10 mã, TransactionItem, StockMovement, StockCount, StockTransfer) — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4) / thông báo chặn kho xuất của dịch vụ.
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm — api.yaml, chờ coder chốt Index hay Edit).
    /// </summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng, mã dịch vụ) chỉ gồm bảng có tổng &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<WarehouseReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-16-12) — giao diện gọi TRƯỚC <c>BatchDeactivate</c>; rỗng ⇒ ngừng thẳng không cần hộp.
    /// Quyền <c>Index</c> (đọc nông — api.yaml, chờ coder chốt Index hay Edit). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đang Sử dụng có tham chiếu, là Kho chính hoặc có dịch vụ đang dùng làm kho xuất.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<WarehouseBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm kho thường vào khách sạn đang làm việc (<c>HotelId</c> do máy chủ gán từ vai trò, không nhận từ client; mã <c>KHO_CHINH</c> dành riêng cho Kho chính).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<WarehouseDTO>> Create([FromBody] CreateWarehouseCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa kho (Kho chính khoá Mã và không ngừng sử dụng được; kho là kho xuất của dịch vụ đang Sử dụng không ngừng sử dụng được).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<WarehouseDTO>> Edit([FromBody] EditWarehouseCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật kho thường khi không còn bản ghi nào tham chiếu (Kho chính không xoá được).</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<WarehouseDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-02-16-8/11/13/14) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); Kho chính và dòng còn tham chiếu bị loại, dòng hợp lệ vẫn xoá.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>IsActive = true</c> (non-atomic, bỏ qua dòng đã Sử dụng); quyền Edit như bản đơn (R67).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>IsActive = false</c> (non-atomic, bỏ qua dòng đã Ngừng; Kho chính và kho xuất của dịch vụ đang Sử dụng bị chặn); bước cảnh báo M6 là của giao diện; quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);
}
