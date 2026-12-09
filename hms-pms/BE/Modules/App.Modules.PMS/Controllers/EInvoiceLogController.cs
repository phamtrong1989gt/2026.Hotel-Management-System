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
/// Tra cứu hoá đơn và nhật ký nhà cung cấp (MOD-09 · F-09-06 — module #35, A-147) — route <c>api/main/EInvoiceLog</c>, 7 endpoint, CHỈ ĐỌC.
/// Quyền (DEV CHỐT 3, R67): <c>Index</c> (danh sách + đếm + ngữ cảnh) · <c>Detail</c> (chi tiết) · <c>LogIndex</c> (nhật ký nhà cung cấp) · <c>ViewPayload</c> (nội dung gửi / nhận — mặc định KHÔNG cấp, R-09-06-3) · <c>Locks</c> (bill đã lập hoá đơn).
/// KHÔNG Create / Edit / Delete / Export / Import (R-09-06-2, DEV CHỐT 4). Không tham số <c>HotelId</c> (A-83). Root kỹ thuật <see cref="EInvoiceProviderRef"/>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class EInvoiceLogController : BaseController<EInvoiceProviderRef, IEInvoiceLogService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: dịch vụ tra cứu. Trả về: không.</summary>
    /// <param name="service">Dịch vụ tra cứu hoá đơn.</param>
    public EInvoiceLogController(IEInvoiceLogService service) : base(service)
    {
    }

    /// <summary>Danh sách hoá đơn (M1 + bộ lọc M7).</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<EInvoiceLogListItemDTO>>> SearchPaged([FromQuery] EInvoiceLogSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Chip trạng thái (đếm theo khách sạn — R-09-06-41).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EInvoiceStatus>>>> Count(CancellationToken ct)
        => await Service.Count(ct);

    /// <summary>Ngữ cảnh màn (ngày D, thời hạn lưu, số quá hạn lưu, mặc định hộp M7).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<EInvoiceLogContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Chi tiết hoá đơn chỉ đọc (M2).</summary>
    /// <param name="id">Mã hoá đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<EInvoiceLogDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Nhật ký nhà cung cấp (M3) — không kèm payload.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang.</returns>
    [AuthorizePermission("LogIndex")]
    [HttpGet("LogSearchPaged")]
    public async Task<APIResponse<List<EInvoiceProviderLogListItemDTO>>> LogSearchPaged([FromQuery] EInvoiceProviderLogSearchCommand model, CancellationToken ct)
        => await Service.LogSearchPagedAsync(model, ct);

    /// <summary>Nội dung gửi và nhận của một dòng log (M4) — quyền riêng; ghi adm.Log; phản hồi KHÔNG cho trình duyệt lưu đệm (R-09-06-26).</summary>
    /// <param name="id">Mã dòng log.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nội dung đã cắt 20000 ký tự.</returns>
    [AuthorizePermission("ViewPayload")]
    [HttpGet("ViewPayload/{id}")]
    public async Task<APIResponse<EInvoiceProviderPayloadDTO>> ViewPayload(int id, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        return await Service.ViewPayload(id, ct);
    }

    /// <summary>Bill đã lập hoá đơn (M5).</summary>
    /// <param name="model">Mã đặt phòng hoặc mã giao dịch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bill.</returns>
    [AuthorizePermission("Locks")]
    [HttpGet("SearchLocks")]
    public async Task<APIResponse<List<EInvoiceLockBillDTO>>> SearchLocks([FromQuery] EInvoiceLockSearchCommand model, CancellationToken ct)
        => await Service.SearchLocks(model, ct);
}
