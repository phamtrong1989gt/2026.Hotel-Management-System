using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Phần ĐỢT 3 (A-136) của <see cref="FolioController"/> (cùng route <c>api/main/Folio</c>, tệp partial riêng cho dễ đọc): F-08-06 tính tiền phòng hàng loạt (K14), M7 ghi dịch vụ theo số phòng (thao tác con của K13), F-08-08 điều chỉnh sau Check-out / sau đóng ngày (K19).
/// Quyền theo tệp luồng §3: <c>Folio/PostRoomCharge</c> (xem trước + Commit) · <c>Folio/PostService</c> (ghi theo số phòng) · <c>Folio/Adjust</c> (nhạy cảm, <c>default: deny</c>). Mọi lệnh ghi mang <c>ExpectedDate</c> + <c>RequestId</c> (DC-08).
/// </summary>
public partial class FolioController
{
    /// <summary>Xem trước tiền phòng của một biến thể (M17; F-08-06) — chỉ đọc.</summary>
    [AuthorizePermission("PostRoomCharge")]
    [HttpGet("RoomChargePreview")]
    public async Task<APIResponse<FolioRoomChargePreviewDTO>> RoomChargePreview([FromQuery] FolioRoomChargePreviewQuery model, CancellationToken ct)
        => await Service.RoomChargePreview(model, ct);

    /// <summary>Xem trước tiền của MỘT dòng sắp ghi (khối tóm tắt tiền của M5 / M7 / M8 / M9 / M14 — dev 2026-12-03) — chỉ đọc, quyền xem Folio.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("AmountPreview")]
    public async Task<APIResponse<FolioAmountPreviewDTO>> AmountPreview([FromQuery] FolioAmountPreviewQuery model, CancellationToken ct)
        => await Service.AmountPreview(model, ct);

    /// <summary>Commit tiền phòng theo lô (M18 / M19; K14).</summary>
    [AuthorizePermission("PostRoomCharge")]
    [HttpPost("PostRoomCharge")]
    public async Task<APIResponse<FolioBatchResultDTO>> PostRoomCharge([FromBody] PostFolioRoomChargeCommand value, CancellationToken ct)
        => await Service.PostRoomCharge(value, ct);

    /// <summary>Ghi dịch vụ theo số phòng (M7; K13): xem trước hoặc ghi theo lô.</summary>
    [AuthorizePermission("PostService")]
    [HttpPost("PostServiceByRoom")]
    public async Task<APIResponse<FolioBatchResultDTO>> PostServiceByRoom([FromBody] PostFolioServiceByRoomCommand value, CancellationToken ct)
        => await Service.PostServiceByRoom(value, ct);

    /// <summary>Điều chỉnh sau Check-out / sau đóng ngày (M21–M23; K19): xem trước hoặc ghi.</summary>
    [AuthorizePermission("Adjust")]
    [HttpPost("Adjust")]
    public async Task<APIResponse<FolioAdjustResultDTO>> Adjust([FromBody] AdjustFolioAfterCloseCommand value, CancellationToken ct)
        => await Service.Adjust(value, ct);
}
