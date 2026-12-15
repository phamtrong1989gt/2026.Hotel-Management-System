using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Phiếu nhập kho (<see cref="StockReceipt"/>; MOD-12 · F-12-03, A-197) — route <c>api/main/StockReceipt</c>, 7 endpoint: đọc ×5 (Index · Detail) · ghi ×2 (Create = K57 lập phiếu · Cancel = K81 huỷ phiếu).
/// Thay API <c>Stock/Receive</c> một sản phẩm (đã bỏ cùng quyền, R-12-03-25). Phiếu KHÔNG sửa, KHÔNG xoá (R-12-03-18). Mỗi action ĐÚNG MỘT quyền (R67 / R73).
/// <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào — máy chủ suy từ vai trò (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockReceiptController : BaseController<StockReceipt, IStockReceiptService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ phiếu nhập kho. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ phiếu nhập kho.</param>
    public StockReceiptController(IStockReceiptService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách phiếu nhập phân trang (R-12-03-27…30).</summary>
    /// <param name="model">Bộ lọc + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang phiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockReceiptDTO>>> SearchPaged([FromQuery] StockReceiptSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Số phiếu theo trạng thái (Tất cả · Đã nhập · Đã huỷ) cho cùng bộ lọc, trừ trạng thái.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<StockReceiptCountDTO>> Count([FromQuery] StockReceiptSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Danh sách nạp sẵn của các ô lọc (kho · sản phẩm · người).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba danh sách.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFilterOptions")]
    public async Task<APIResponse<StockReceiptFilterOptionsDTO>> GetFilterOptions(CancellationToken ct)
        => await Service.GetFilterOptions(ct);

    /// <summary>Ngày hệ thống, kho đang Sử dụng và sản phẩm nhập được (kèm tồn từng kho) cho hộp «Nhập kho».</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh mở hộp.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockReceiptFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);

    /// <summary>Xem một phiếu kèm các dòng — quyền <c>Detail</c> (R-12-03-25).</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu hoặc «Không tìm thấy phiếu nhập».</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<StockReceiptDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    // ──────────────────────────────────────────
    // ── WRITE (K57 ReceiveStock · K81 CancelStockReceipt — mang RequestId)
    // ──────────────────────────────────────────

    /// <summary>Lập phiếu nhập kho (K57) — quyền <c>Create</c>.</summary>
    /// <param name="value">Lệnh lập phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu vừa ghi, kết quả cũ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("Create")]
    public async Task<APIResponse<StockReceiptSaveResultDTO>> Create([FromBody] CreateStockReceiptCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Huỷ phiếu nhập kho (K81) — quyền RIÊNG <c>Cancel</c>.</summary>
    /// <param name="value">Lệnh huỷ phiếu (số phiếu + lý do).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu đã huỷ, kết quả cũ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    [AuthorizePermission("Cancel")]
    [HttpPost("Cancel")]
    public async Task<APIResponse<StockReceiptSaveResultDTO>> Cancel([FromBody] CancelStockReceiptCommand value, CancellationToken ct)
        => await Service.Cancel(value, ct);
}
