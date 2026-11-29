using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>CMD-04 / CMD-09 GIẢ: ghi lại các lệnh đã gọi; <see cref="NextOutcome"/> quyết định kết quả tìm / tạo khách.</summary>
public sealed class FakeCustomerCommands : ICustomerCommands
{
    public List<FindOrCreateCustomerCommand> Created { get; } = [];

    public List<GrantCustomerConsentCommand> Consents { get; } = [];

    public ECustomerCommandOutcome NextOutcome { get; set; } = ECustomerCommandOutcome.Created;

    public int NewCustomerId { get; set; } = 900;

    public bool FailConsent { get; set; }

    public Task<APIResponse<CustomerFindOrCreateResultDTO>> FindOrCreateAsync(FindOrCreateCustomerCommand command, CancellationToken ct = default)
    {
        Created.Add(command);
        return Task.FromResult(APIResponseWith<CustomerFindOrCreateResultDTO>.StatusOk(new CustomerFindOrCreateResultDTO
        {
            Outcome = NextOutcome, CustomerId = NextOutcome == ECustomerCommandOutcome.Duplicate ? null : NewCustomerId, CandidateIds = NextOutcome == ECustomerCommandOutcome.Duplicate ? [901, 902] : [],
        }));
    }

    public Task<APIResponse<CustomerConsentCommandResultDTO>> GrantConsentAsync(GrantCustomerConsentCommand command, CancellationToken ct = default)
    {
        Consents.Add(command);
        return Task.FromResult(FailConsent
            ? APIResponseWith<CustomerConsentCommandResultDTO>.WithMessage(false, "ERR-STATE")
            : APIResponseWith<CustomerConsentCommandResultDTO>.StatusOk(new CustomerConsentCommandResultDTO { CustomerId = command.CustomerId, Channel = command.Channel!.Value, Changed = true }));
    }
}
