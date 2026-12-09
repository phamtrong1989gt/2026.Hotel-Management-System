using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Nộp két và chi tiền mặt trong ca (<see cref="ShiftCashMovement"/>; MOD-10 · F-10-08, module #27) — route <c>api/main/ShiftCashMovement</c>, 8 endpoint: đọc ×4 (Index / Detail) · ghi ×4 (quyền RIÊNG theo tệp luồng §3: Add · Void · Confirm · Reject).
/// KHÔNG Xuất / Nhập Excel, KHÔNG Edit / Delete / hàng loạt (DEV CHỐT 4 / 5, A-112). Mọi lệnh ghi mang <c>RequestId</c> (DC-08).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ShiftCashMovementController : BaseController<ShiftCashMovement, IShiftCashMovementService>
{
    /// <summary>Khởi tạo controller với dịch vụ khoản nộp két / chi.</summary>
    /// <param name="service">Dịch vụ khoản nộp két / chi.</param>
    public ShiftCashMovementController(IShiftCashMovementService service) : base(service)
    {
    }

    // ── READ ──

    /// <summary>Ngữ cảnh trang (M1 / M2): ca chưa đóng của tôi + số khoản chờ xác nhận (không số tiền).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<ShiftCashMovementContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Bảng «Khoản của ca» (M1 tab 1).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ShiftCashMovementItemDTO>>> SearchPaged([FromQuery] ShiftCashMovementSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Bảng «Chi chờ xác nhận» (M1 tab 2).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPending")]
    public async Task<APIResponse<List<ShiftCashMovementItemDTO>>> SearchPending([FromQuery] ShiftCashMovementPendingSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPendingAsync(model, ct);

    /// <summary>Xem một khoản (M5) — quyền RIÊNG Detail.</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ShiftCashMovementItemDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    // ── WRITE ──

    /// <summary>K32 Ghi khoản (Nộp két / Chi tiền mặt).</summary>
    [AuthorizePermission("Add")]
    [HttpPost("Add")]
    public async Task<APIResponse<ShiftCashMovementSaveResultDTO>> Add([FromBody] AddShiftCashMovementCommand value, CancellationToken ct)
        => await Service.Add(value, ct);

    /// <summary>K33 Huỷ khoản.</summary>
    [AuthorizePermission("Void")]
    [HttpPost("Void")]
    public async Task<APIResponse<ShiftCashMovementSaveResultDTO>> Void([FromBody] VoidShiftCashMovementCommand value, CancellationToken ct)
        => await Service.Void(value, ct);

    /// <summary>K34 Xác nhận khoản Chi.</summary>
    [AuthorizePermission("Confirm")]
    [HttpPost("Confirm")]
    public async Task<APIResponse<ShiftCashMovementSaveResultDTO>> Confirm([FromBody] DecideShiftCashMovementCommand value, CancellationToken ct)
        => await Service.Confirm(value, ct);

    /// <summary>K35 Từ chối khoản Chi.</summary>
    [AuthorizePermission("Reject")]
    [HttpPost("Reject")]
    public async Task<APIResponse<ShiftCashMovementSaveResultDTO>> Reject([FromBody] DecideShiftCashMovementCommand value, CancellationToken ct)
        => await Service.Reject(value, ct);
}
