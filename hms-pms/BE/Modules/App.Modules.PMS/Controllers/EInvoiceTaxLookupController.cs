using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Nguồn tra cứu mã số thuế dùng chung mọi khách sạn (quyết định EInvoice #41) — route <c>api/main/EInvoiceTaxLookup</c>. Quyền RIÊNG của cấu hình (Index / Create / Edit /
/// Delete / Test, cấp cho vai quản trị); tra cứu khi lập hoá đơn đi ở <c>EInvoiceController.LookupTaxCode</c>. Không phản hồi nào mang giá trị khoá gửi kèm.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class EInvoiceTaxLookupController : BaseController<EInvoiceTaxLookupSource, IEInvoiceTaxLookupService>
{
    public EInvoiceTaxLookupController(IEInvoiceTaxLookupService service) : base(service)
    {
    }

    /// <summary>Mọi nguồn theo thứ tự gọi (không kèm khoá).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetList")]
    public async Task<APIResponse<List<EInvoiceTaxLookupSourceDTO>>> GetList(CancellationToken ct)
        => await Service.GetSourcesAsync(ct);

    /// <summary>Một nguồn cho hộp sửa (chỉ tên khoá).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<EInvoiceTaxLookupSourceDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetSourceAsync(id, ct);

    [AuthorizePermission("Create")]
    [HttpPost("Create")]
    public async Task<APIResponse<EInvoiceTaxLookupSourceDTO>> Create([FromBody] CreateEInvoiceTaxLookupSourceCommand value, CancellationToken ct)
        => await Service.CreateAsync(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<EInvoiceTaxLookupSourceDTO>> Edit([FromBody] EditEInvoiceTaxLookupSourceCommand value, CancellationToken ct)
        => await Service.EditAsync(value, ct);

    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<bool>> Delete(int id, CancellationToken ct)
        => await Service.DeleteAsync(id, ct);

    /// <summary>
    /// Gọi thử một lời khai nguồn (máy chủ gọi, chỉ https tới máy chủ công khai). Có thể dùng làm bàn đạp gọi ra ngoài ⇒ chính sách khung <c>send-test</c> (10 lần / phút / IP, 429 khi vượt).
    /// </summary>
    [EnableRateLimiting("send-test")]
    [AuthorizePermission("Test")]
    [HttpPost("Test")]
    public async Task<APIResponse<EInvoiceTaxLookupTestDTO>> Test([FromBody] TestEInvoiceTaxLookupCommand value, CancellationToken ct)
        => await Service.TestAsync(value, ct);
}
