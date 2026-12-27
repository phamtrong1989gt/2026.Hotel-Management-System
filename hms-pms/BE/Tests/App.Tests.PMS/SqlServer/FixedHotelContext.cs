using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.SqlServer;

/// <summary>Ngữ cảnh khách sạn cố định cho test chạy thẳng repository (không có HttpContext).</summary>
/// <param name="hotelId">Khách sạn của «request».</param>
internal sealed class FixedHotelContext(int hotelId) : IHotelContext
{
    /// <inheritdoc />
    public Exception? Violation { get; private set; }

    /// <inheritdoc />
    public NewHotelWriteLedger NewHotelWrites { get; } = new();

    /// <inheritdoc />
    public ValueTask<int?> GetHotelIdAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult<int?>(hotelId);

    /// <inheritdoc />
    public Task PrefetchAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc />
    public int? GetHotelId() => hotelId;

    /// <inheritdoc />
    public void RecordViolation(Exception violation) => Violation ??= violation;

    /// <inheritdoc />
    public void PermitSharedWrites(Type entityType)
    {
    }

    /// <inheritdoc />
    public bool IsSharedWritePermitted(Type entityType) => false;
}
