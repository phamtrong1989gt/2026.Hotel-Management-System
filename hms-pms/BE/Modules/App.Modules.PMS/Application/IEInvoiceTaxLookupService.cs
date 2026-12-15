using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Nguồn tra cứu mã số thuế dùng chung mọi khách sạn và việc tra cứu người mua (quyết định EInvoice #41).</summary>
public interface IEInvoiceTaxLookupService : IService<EInvoiceTaxLookupSource>
{
    Task<APIResponse<List<EInvoiceTaxLookupSourceDTO>>> GetSourcesAsync(CancellationToken ct);

    Task<APIResponse<EInvoiceTaxLookupSourceDTO>> GetSourceAsync(int id, CancellationToken ct);

    Task<APIResponse<EInvoiceTaxLookupSourceDTO>> CreateAsync(CreateEInvoiceTaxLookupSourceCommand model, CancellationToken ct);

    Task<APIResponse<EInvoiceTaxLookupSourceDTO>> EditAsync(EditEInvoiceTaxLookupSourceCommand model, CancellationToken ct);

    Task<APIResponse<bool>> DeleteAsync(int id, CancellationToken ct);

    Task<APIResponse<EInvoiceTaxLookupTestDTO>> TestAsync(TestEInvoiceTaxLookupCommand model, CancellationToken ct);

    Task<APIResponse<EInvoiceTaxLookupResultDTO>> LookupAsync(LookupEInvoiceTaxCodeCommand model, CancellationToken ct);
}
