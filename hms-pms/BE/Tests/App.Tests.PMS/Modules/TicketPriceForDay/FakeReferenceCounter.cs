using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Bộ đếm tham chiếu giả: ghi cỡ từng lô; lô thứ <see cref="ReferencedBatch"/> (từ 1) trả 3 bản ghi của bảng giả.</summary>
public sealed class FakeReferenceCounter : IDayPriceReferenceCounter
{
    public List<int> BatchSizes { get; } = [];

    public int ReferencedBatch { get; set; }

    public Task<IReadOnlyList<DayPriceReferenceCountDTO>> CountAsync(IReadOnlyList<int> priceIds, CancellationToken ct = default)
    {
        BatchSizes.Add(priceIds.Count);
        IReadOnlyList<DayPriceReferenceCountDTO> result = BatchSizes.Count == ReferencedBatch ? [new DayPriceReferenceCountDTO("FolioLine", 3)] : [];
        return Task.FromResult(result);
    }
}
