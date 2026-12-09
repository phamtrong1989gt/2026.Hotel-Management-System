using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Kiểm phân bổ phiếu thu #32 GIẢ (ĐỢT 3, F-08-08 R-08-08-13): các Receivable trong <see cref="Allocated"/> coi như đã có phân bổ chưa đảo.</summary>
public sealed class FakeAllocationCheck : IPartnerReceiptAllocationCheck
{
    /// <summary>Receivable đã phân bổ.</summary>
    public HashSet<int> Allocated { get; } = [];

    /// <summary>Số lần được gọi.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public Task<IReadOnlySet<int>> GetAllocatedAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult<IReadOnlySet<int>>(transactionIds.Where(Allocated.Contains).ToHashSet());
    }
}
