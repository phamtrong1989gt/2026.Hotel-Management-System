using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API Thu công nợ đối tác (MOD-08 · F-08-11, module #32) — <c>api/main/PartnerReceipt</c>. Quyền theo <c>Controller/Action</c> ở SSO (A-09, R-08-11-53): đọc Index / Detail; K20 <c>Create</c>; K21 <c>Reverse</c>.
/// KHÔNG Edit / Delete (R-08-11-8 — chỉ ghi thêm), KHÔNG Export / Import (R-08-11-52, UI-08-11-2).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class PartnerReceiptController : BaseController<PartnerReceipt, IPartnerReceiptService>
{
    /// <summary>Khởi tạo controller.</summary>
    /// <param name="service">Dịch vụ thu công nợ đối tác.</param>
    public PartnerReceiptController(IPartnerReceiptService service) : base(service)
    {
    }

    // ── READ ──

    /// <summary>M1 — danh sách công nợ đối tác (R-08-11-42).</summary>
    /// <param name="model">Lọc Mã / Tên + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang công nợ đối tác.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<PartnerDebtItemDTO>>> SearchPaged([FromQuery] PartnerDebtSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>M2 — đầu hộp + KPI công nợ của một đối tác.</summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tóm tắt công nợ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetPartnerDebt/{partnerId}")]
    public async Task<APIResponse<PartnerDebtSummaryDTO>> GetPartnerDebt(int partnerId, CancellationToken ct)
        => await Service.GetPartnerDebt(partnerId, ct);

    /// <summary>M2 tab «Giao dịch công nợ».</summary>
    /// <param name="model">Đối tác, chip còn nợ, trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phần còn nợ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchReceivables")]
    public async Task<APIResponse<List<PartnerReceivableLineDTO>>> SearchReceivables([FromQuery] PartnerReceivableSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchReceivablesAsync(model, ct);

    /// <summary>M2 tab «Phiếu thu».</summary>
    /// <param name="model">Đối tác và trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchReceipts")]
    public async Task<APIResponse<List<PartnerReceiptItemDTO>>> SearchReceipts([FromQuery] PartnerReceiptSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchReceiptsAsync(model, ct);

    /// <summary>M6 — chi tiết một phiếu.</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết phiếu.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<PartnerReceiptDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>M3 — ngữ cảnh hộp lập phiếu (chỉ người có quyền lập phiếu).</summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh lập phiếu.</returns>
    [AuthorizePermission("Create")]
    [HttpGet("GetCreateContext/{partnerId}")]
    public async Task<APIResponse<PartnerReceiptCreateContextDTO>> GetCreateContext(int partnerId, CancellationToken ct)
        => await Service.GetCreateContext(partnerId, ct);

    // ── WRITE ──

    /// <summary>K20 CreatePartnerReceipt — lập phiếu thu và phân bổ.</summary>
    /// <param name="value">Lệnh lập phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("Create")]
    public async Task<APIResponse<PartnerReceiptSaveResultDTO>> Create([FromBody] CreatePartnerReceiptCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>K21 ReversePartnerReceipt — đảo một phiếu thu.</summary>
    /// <param name="value">Lệnh đảo phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    [AuthorizePermission("Reverse")]
    [HttpPost("Reverse")]
    public async Task<APIResponse<PartnerReceiptSaveResultDTO>> Reverse([FromBody] ReversePartnerReceiptCommand value, CancellationToken ct)
        => await Service.Reverse(value, ct);
}
