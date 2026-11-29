using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Chuyển kho (<see cref="StockTransfer"/>; MOD-12 · F-12-07, module #40) — route <c>api/main/StockTransfer</c>, 8 endpoint: đọc ×7 (Index · Detail) · ghi ×1 (Create). Phiếu CHỈ GHI THÊM: KHÔNG có action sửa / xoá /
/// hàng loạt / Excel (R-12-07-20, DEV CHỐT 1). Quyền: mỗi action ĐÚNG MỘT quyền (R67 / R73) — quyền RIÊNG <c>Create</c> của K58 đặt trên action <c>CreateStockTransfer</c>.
/// <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào — máy chủ suy từ vai trò (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockTransferController : BaseController<StockTransfer, IStockTransferService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ chuyển kho. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ chuyển kho.</param>
    public StockTransferController(IStockTransferService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách phiếu chuyển kho phân trang (R-12-07-25 / 26).</summary>
    /// <param name="model">Bộ lọc + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang phiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockTransferDTO>>> SearchPaged([FromQuery] StockTransferSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Xem một phiếu — quyền <c>Detail</c> (R-12-07-31).</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<StockTransferDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Hai dòng sổ kho của một phiếu (hộp xem phiếu) — cùng quyền <c>Detail</c>.</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng sổ kho hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetMovements/{id}")]
    public async Task<APIResponse<List<StockTransferMovementDTO>>> GetMovements(int id, CancellationToken ct)
        => await Service.GetMovements(id, ct);

    /// <summary>Ô chọn sản phẩm (tìm phía máy chủ; chỉ sản phẩm theo dõi kho đang Sử dụng).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 sản phẩm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchProducts")]
    public async Task<APIResponse<List<StockTransferProductOptionDTO>>> SearchProducts([FromQuery] StockTransferProductLookupCommand model, CancellationToken ct)
        => await Service.SearchProducts(model, ct);

    /// <summary>Ô lọc Sản phẩm của danh sách (mọi sản phẩm của khách sạn, kể cả đã ngừng / thôi theo dõi kho — R-12-07-25).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 sản phẩm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchFilterProducts")]
    public async Task<APIResponse<List<StockTransferProductOptionDTO>>> SearchFilterProducts([FromQuery] StockTransferProductLookupCommand model, CancellationToken ct)
        => await Service.SearchFilterProducts(model, ct);

    /// <summary>Ngày hệ thống và danh sách kho cho hộp «Chuyển kho» và hàng lọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh mở hộp.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockTransferFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);

    /// <summary>Tồn của sản phẩm ở kho nguồn / kho đích tại ngày hệ thống (R-12-07-23).</summary>
    /// <param name="model">Sản phẩm và hai kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn hai kho.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetStock")]
    public async Task<APIResponse<StockTransferStockDTO>> GetStock([FromQuery] StockTransferStockQuery model, CancellationToken ct)
        => await Service.GetStock(model, ct);

    // ──────────────────────────────────────────
    // ── WRITE (K58 TransferStock — mang RequestId)
    // ──────────────────────────────────────────

    /// <summary>Chuyển kho (K58) — quyền RIÊNG <c>Create</c> (tên action khác bảng R67).</summary>
    /// <param name="value">Lệnh chuyển kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu vừa ghi, kết quả cũ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateStockTransfer")]
    public async Task<APIResponse<StockTransferSaveResultDTO>> CreateStockTransfer([FromBody] CreateStockTransferCommand value, CancellationToken ct)
        => await Service.CreateStockTransfer(value, ct);
}
