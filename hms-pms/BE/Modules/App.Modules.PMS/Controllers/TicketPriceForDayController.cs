using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Giá theo ngày (MOD-04 · F-04-01) của khách sạn của vai trò. Quyền: <c>Index</c> xem; <c>Edit</c> Áp dụng và Sao chép giá (COPY_PRICE kế thừa quyền của APPLY — CR-13); <c>Delete</c> Xoá giá. Không Xuất / Nhập Excel.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class TicketPriceForDayController : BaseController<TicketPriceForDay, ITicketPriceForDayService>
{
    /// <summary>
    /// Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — nghiệp vụ giá theo ngày. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ giá theo ngày.</param>
    public TicketPriceForDayController(ITicketPriceForDayService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Loại phòng và nhóm nguồn khách đang Sử dụng cho các ô chọn.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu ô chọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Options")]
    public async Task<APIResponse<DayPriceOptionsDTO>> Options(CancellationToken ct)
        => await Service.GetOptionsAsync(ct);

    /// <summary>Lưới giá loại phòng × ngày của một ngữ cảnh tìm kiếm (chỉ đọc).</summary>
    /// <param name="value">Ngữ cảnh tìm kiếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lưới giá.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("Grid")]
    public async Task<APIResponse<DayPriceGridDTO>> Grid([FromBody] DayPriceContextCommand value, CancellationToken ct)
        => await Service.GetGridAsync(value, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Áp dụng các ô giá đang đổi trên màn trong một giao dịch.</summary>
    /// <param name="value">Ngữ cảnh và các ô đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Apply")]
    public async Task<APIResponse<DayPriceWriteResultDTO>> Apply([FromBody] ApplyDayPriceCommand value, CancellationToken ct)
        => await Service.ApplyAsync(value, ct);

    /// <summary>Xoá thật các ô giá khớp thứ đã tick trong ngữ cảnh tìm kiếm.</summary>
    /// <param name="value">Ngữ cảnh và các thứ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("DeletePrices")]
    public async Task<APIResponse<DayPriceWriteResultDTO>> DeletePrices([FromBody] DeleteDayPriceCommand value, CancellationToken ct)
        => await Service.DeletePricesAsync(value, ct);

    /// <summary>Xem trước sao chép giá (không ghi).</summary>
    /// <param name="value">Tham số sao chép và trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang bảng xem trước.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("CopyPreview")]
    public async Task<APIResponse<DayPriceCopyPreviewDTO>> CopyPreview([FromBody] CopyDayPricePreviewCommand value, CancellationToken ct)
        => await Service.PreviewCopyAsync(value, ct);

    /// <summary>Áp dụng sao chép giá đúng bảng đã xem trước.</summary>
    /// <param name="value">Tham số sao chép và mã băm xem trước.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("CopyApply")]
    public async Task<APIResponse<DayPriceWriteResultDTO>> CopyApply([FromBody] ApplyCopyDayPriceCommand value, CancellationToken ct)
        => await Service.ApplyCopyAsync(value, ct);
}
