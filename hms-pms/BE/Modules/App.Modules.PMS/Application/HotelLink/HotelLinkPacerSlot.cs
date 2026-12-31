namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Lượt gọi của một khách sạn trong <see cref="HotelLinkPacer"/>.</summary>
public sealed class HotelLinkPacerSlot : IDisposable
{
    private readonly IHotelLinkClock _clock;

    public HotelLinkPacerSlot(IHotelLinkClock clock)
    {
        _clock = clock;
    }

    public SemaphoreSlim Gate { get; } = new(1, 1);

    public DateTime? LastEnd { get; private set; }

    public void Dispose()
    {
        LastEnd = _clock.Now;
        Gate.Release();
    }
}
