using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>Kho tệp tạm GIẢ trong bộ nhớ (test #37): giữ nội dung + hạn theo (khách sạn, tên file) để soi file khai báo; <see cref="FailWrites"/> mô phỏng lỗi ghi file (R-07-02-18).</summary>
public sealed class MemoryDeclarationFileStore : IDeclarationFileStore
{
    /// <summary>Các file đã ghi.</summary>
    public Dictionary<(int HotelId, string FileName), byte[]> Files { get; } = [];

    /// <summary>Hạn giữ của từng file.</summary>
    public Dictionary<(int HotelId, string FileName), DateTime> Expires { get; } = [];

    /// <summary>Ghi file ném lỗi.</summary>
    public bool FailWrites { get; set; }

    /// <inheritdoc />
    public Task SaveAsync(int hotelId, string fileName, byte[] content, DateTime expiresAt, CancellationToken ct = default)
    {
        if (FailWrites) throw new IOException("Ổ đĩa đầy (giả)");
        Files[(hotelId, fileName)] = content;
        Expires[(hotelId, fileName)] = expiresAt;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<byte[]?> ReadAsync(int hotelId, string fileName, CancellationToken ct = default)
        => Task.FromResult(Files.TryGetValue((hotelId, fileName), out var content) ? content : null);

    /// <inheritdoc />
    public bool Delete(int hotelId, string fileName)
    {
        Expires.Remove((hotelId, fileName));
        return Files.Remove((hotelId, fileName));
    }

    /// <inheritdoc />
    public int PurgeExpired(DateTime now)
    {
        var expired = Expires.Where(x => now >= x.Value).Select(x => x.Key).ToList();
        foreach (var key in expired) Delete(key.HotelId, key.FileName);
        return expired.Count;
    }
}
