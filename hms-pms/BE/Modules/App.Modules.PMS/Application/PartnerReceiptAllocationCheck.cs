using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IPartnerReceiptAllocationCheck"/> (R-08-11-39) trên repository có phạm vi của module.</summary>
public sealed class PartnerReceiptAllocationCheck : IPartnerReceiptAllocationCheck
{
    private readonly IPartnerReceiptRepository _receipts;
    private readonly IPartnerReceiptAllocationRepository _allocations;

    /// <summary>Khởi tạo bộ kiểm.</summary>
    /// <param name="receipts">Repository phiếu.</param>
    /// <param name="allocations">Repository dòng phân bổ.</param>
    public PartnerReceiptAllocationCheck(IPartnerReceiptRepository receipts, IPartnerReceiptAllocationRepository allocations)
    {
        _receipts = receipts;
        _allocations = allocations;
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetAllocatedAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactionIds);
        var ids = transactionIds.Distinct().ToList();
        if (ids.Count == 0)
            return new HashSet<int>();
        var allocations = await _allocations.GetAllAsync(x => ids.Contains(x.TransactionId), ct);
        if (allocations.Count == 0)
            return new HashSet<int>();
        var receiptIds = allocations.Select(x => x.PartnerReceiptId).Distinct().ToList();
        var reversed = (await _receipts.GetAllAsync(x => x.ReversesReceiptId != null && receiptIds.Contains(x.ReversesReceiptId.Value), ct)).Select(x => x.ReversesReceiptId!.Value).ToHashSet();
        return allocations.Where(x => !reversed.Contains(x.PartnerReceiptId)).Select(x => x.TransactionId).ToHashSet();
    }
}
