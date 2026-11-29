namespace App.Modules.PMS.Application;

/// <summary>
/// Bản mặc định của <see cref="ITicketPriceForHourReferenceCounter"/>: giai đoạn 1 không bảng nào tham chiếu hai bảng giá giờ (R-04-02-22) nên luôn trả rỗng.
/// </summary>
public sealed class NoTicketPriceForHourReferenceCounter : ITicketPriceForHourReferenceCounter
{
    /// <inheritdoc />
    public Task<IReadOnlyList<TicketPriceForHourReferenceCount>> CountHeaderAsync(int headerId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TicketPriceForHourReferenceCount>>([]);

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketPriceForHourReferenceCount>> CountItemAsync(int itemId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TicketPriceForHourReferenceCount>>([]);
}
