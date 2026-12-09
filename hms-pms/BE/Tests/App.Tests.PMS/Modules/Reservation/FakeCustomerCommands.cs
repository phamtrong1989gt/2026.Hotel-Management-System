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

    /// <summary>#112: bật ⇒ giả ĐÚNG như CMD-04 thật — Mode khác Apply (trống = Check) chỉ dự kiến: «Created» KHÔNG có mã hồ sơ (không ghi).</summary>
    public bool HonorMode { get; set; }

    /// <summary>#112: bật ⇒ «Created» luôn KHÔNG có mã hồ sơ (CMD-04 hỏng / dự kiến) — bên gọi phải báo lỗi, không coi là xong.</summary>
    public bool CreatedWithoutId { get; set; }

    public Task<APIResponse<CustomerFindOrCreateResultDTO>> FindOrCreateAsync(FindOrCreateCustomerCommand command, CancellationToken ct = default)
    {
        Created.Add(command);
        var preview = NextOutcome == ECustomerCommandOutcome.Created && (CreatedWithoutId || (HonorMode && command.Mode != ECustomerCommandMode.Apply));
        return Task.FromResult(APIResponseWith<CustomerFindOrCreateResultDTO>.StatusOk(new CustomerFindOrCreateResultDTO
        {
            Outcome = NextOutcome, CustomerId = NextOutcome == ECustomerCommandOutcome.Duplicate || preview ? null : NewCustomerId, CandidateIds = NextOutcome == ECustomerCommandOutcome.Duplicate ? [901, 902] : [],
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
