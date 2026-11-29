namespace App.Modules.PMS.Application;

/// <summary>
/// Bản mặc định của <see cref="ITicketPriceEALReferenceCounter"/>: giai đoạn 1 KHÔNG bảng nào tham chiếu tiêu đề / mốc phụ phí (<c>_architecture/sql-table</c> — chỉ bảng mốc trỏ về tiêu đề, đã chặn riêng ở R-04-03-22) nên luôn trả rỗng, không truy vấn (R-04-03-23).
/// </summary>
public sealed class NoTicketPriceEALReferenceCounter : ITicketPriceEALReferenceCounter
{
    /// <inheritdoc />
    public Task<IReadOnlyList<TicketPriceEALReferenceCount>> CountHeaderAsync(int headerId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TicketPriceEALReferenceCount>>([]);

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketPriceEALReferenceCount>> CountItemAsync(int itemId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TicketPriceEALReferenceCount>>([]);
}
