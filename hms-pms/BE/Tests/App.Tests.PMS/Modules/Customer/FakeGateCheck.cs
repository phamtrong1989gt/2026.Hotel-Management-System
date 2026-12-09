using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Bên đăng ký GATE-11 giả: trả vướng theo hàm <see cref="Decide"/> (đếm số lần gọi) hoặc ném lỗi.</summary>
public sealed class FakeGateCheck : ICustomerGateCheck
{
    public string Source { get; init; } = "MOD-06";

    public int Calls { get; private set; }

    /// <summary>(lời gọi, lần gọi thứ mấy) → vướng.</summary>
    public Func<CustomerGateRequest, int, List<CustomerGateIssueDTO>> Decide { get; set; } = (_, _) => [];

    public bool Throw { get; set; }

    public static CustomerGateIssueDTO Block(int customerId, string code = "DANG_O") => new() { CustomerId = customerId, Source = "MOD-06", Code = code, Message = "Khách đang ở", Level = ECustomerGateLevel.Block };

    public static CustomerGateIssueDTO Warn(int customerId) => new() { CustomerId = customerId, Source = "MOD-06", Code = "DON_BOOKED", Message = "Khách có đơn Booked", Level = ECustomerGateLevel.Warn };

    public Task<CustomerGateCheckResult> CheckAsync(CustomerGateRequest request, CancellationToken ct)
    {
        Calls++;
        if (Throw)
            throw new InvalidOperationException("lỗi kiểm giả");
        return Task.FromResult(new CustomerGateCheckResult { Issues = Decide(request, Calls) });
    }
}
