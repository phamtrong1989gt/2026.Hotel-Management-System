using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chỗ giữ bản lưu tạm xem trước (R-11-02-7; A-114 mục 3, decisions #14): <see cref="IDistributedCache"/> của lõi (host đăng ký <c>AddDistributedMemoryCache</c>; nhiều máy chủ ⇒ đổi backend ở lõi), khoá theo
/// (cổng, người dùng, khách sạn, <c>PreviewRunId</c>), hết hạn TRƯỢT 60 phút kể từ lần đọc cuối. Không ghi nhật ký, không khoá. Không tự dựng bộ nhớ đệm riêng.
/// </summary>
public sealed class NightAuditPreviewStore
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly IDistributedCache _cache;

    /// <summary>Hàm làm gì: dựng chỗ giữ. Tham số: <paramref name="cache"/> — bộ nhớ đệm phân tán của lõi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="cache">Bộ nhớ đệm phân tán.</param>
    public NightAuditPreviewStore(IDistributedCache cache) => _cache = cache;

    /// <summary>Hàm làm gì: lưu bản tạm. Tham số: <paramref name="userId"/>, <paramref name="hotelId"/> — chủ bản tạm; <paramref name="snapshot"/> — bản tạm; <paramref name="ct"/> — token huỷ. Trả về: tác vụ. Tác dụng phụ: ghi bộ nhớ đệm.</summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="snapshot">Bản tạm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    public Task SaveAsync(int userId, int hotelId, NightAuditPreviewSnapshot snapshot, CancellationToken ct)
        => _cache.SetAsync(Key(snapshot.Gate, userId, hotelId, snapshot.RunId), JsonSerializer.SerializeToUtf8Bytes(snapshot, Json),
            new DistributedCacheEntryOptions { SlidingExpiration = NightAuditRules.PreviewSlidingExpiration }, ct);

    /// <summary>
    /// Hàm làm gì: đọc bản tạm (đọc làm mới hạn trượt). Tham số: cổng, người dùng, khách sạn, mã lượt, token huỷ. Trả về: bản tạm hoặc <c>null</c> khi hết hạn / không có / mã lượt trống.
    /// Tác dụng phụ: đọc bộ nhớ đệm.
    /// </summary>
    /// <param name="gate">Cổng.</param>
    /// <param name="userId">Người dùng.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="runId">Mã lượt.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản tạm hoặc null.</returns>
    public async Task<NightAuditPreviewSnapshot?> GetAsync(NightAuditGate gate, int userId, int hotelId, string? runId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(runId))
            return null;
        var bytes = await _cache.GetAsync(Key(gate, userId, hotelId, runId.Trim()), ct);
        if (bytes is null)
            return null;
        try
        {
            return JsonSerializer.Deserialize<NightAuditPreviewSnapshot>(bytes, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Key(NightAuditGate gate, int userId, int hotelId, string runId)
        => string.Create(CultureInfo.InvariantCulture, $"night-audit:{(int)gate}:{userId}:{hotelId}:{runId}");
}
