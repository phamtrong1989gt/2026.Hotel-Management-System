using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>Giả <see cref="IHotelResolver"/>: bảng «đơn vị → khách sạn», đếm số lần gọi + danh sách đơn vị đã hỏi; có móc để chèn trễ / lỗi.</summary>
public sealed class FakeHotelResolver : IHotelResolver
{
    private readonly Dictionary<int, int> _map;
    private readonly List<int> _asked = new();
    private int _calls;

    /// <summary>Tạo bản giả với bảng ánh xạ cho trước.</summary>
    /// <param name="map">Đơn vị → khách sạn.</param>
    public FakeHotelResolver(Dictionary<int, int> map) => _map = map;

    /// <summary>Số lần <see cref="ResolveHotelIdAsync"/> đã được gọi.</summary>
    public int Calls => Volatile.Read(ref _calls);

    /// <summary>Các đơn vị đã bị hỏi (theo thứ tự).</summary>
    public IReadOnlyList<int> Asked
    {
        get
        {
            lock (_asked) return _asked.ToList();
        }
    }

    /// <summary>Móc chạy TRƯỚC khi trả kết quả (chèn trễ để thử song song, hoặc ném lỗi).</summary>
    public Func<int, Task>? Hook { get; set; }

    /// <inheritdoc />
    public async Task<int?> ResolveHotelIdAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _calls);
        lock (_asked) _asked.Add(departmentId);
        if (Hook is not null) await Hook(departmentId);
        return _map.TryGetValue(departmentId, out var hotelId) ? hotelId : null;
    }
}
