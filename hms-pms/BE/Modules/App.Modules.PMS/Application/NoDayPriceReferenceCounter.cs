using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài mặc định của <see cref="IDayPriceReferenceCounter"/>: giai đoạn 1 chưa bảng nào khai khoá ngoại tới <c>TicketPriceForDay</c> nên đếm luôn bằng 0 (R-04-01-28). Đăng ký bằng <c>TryAdd</c> để bản thật đè được.
/// </summary>
public sealed class NoDayPriceReferenceCounter : IDayPriceReferenceCounter
{
    /// <inheritdoc />
    public Task<IReadOnlyList<DayPriceReferenceCountDTO>> CountAsync(IReadOnlyList<int> priceIds, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<DayPriceReferenceCountDTO>>([]);
}
