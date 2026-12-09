using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chỗ giữ bản tạm của Rà soát dữ liệu (R-11-06-24, 27, 28; OQ-M11-022 theo A-135): <see cref="IDistributedCache"/> của lõi (cùng chỗ với bản tạm xem trước — decisions #14), khoá theo
/// (người dùng, khách sạn, <c>ScanRunId</c>) nên KHÔNG mở được lượt của người khác / khách sạn khác; hết hạn TRƯỢT 60 phút kể từ lần đọc cuối. Thêm: con trỏ «lượt gần nhất» và dấu «đang chạy»
/// (hết hạn TUYỆT ĐỐI = tuổi tối đa của lượt, không gia hạn theo lần đọc). Bộ nhớ đệm phân tán không có «đặt nếu chưa có» nguyên tử ⇒ dấu «đang chạy» là best-effort (GAP, decisions #37).
/// </summary>
public sealed class NightAuditScanStore
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private static readonly byte[] Marker = [1];

    private readonly IDistributedCache _cache;

    /// <summary>Hàm làm gì: dựng chỗ giữ. Tham số: <paramref name="cache"/> — bộ nhớ đệm phân tán của lõi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="cache">Bộ nhớ đệm phân tán.</param>
    public NightAuditScanStore(IDistributedCache cache) => _cache = cache;

    /// <summary>Hàm làm gì: lưu bản tạm + con trỏ lượt gần nhất (trượt 60 phút). Tham số: bản tạm, token huỷ. Trả về: tác vụ. Tác dụng phụ: ghi bộ nhớ đệm.</summary>
    /// <param name="snapshot">Bản tạm (mang người dùng + khách sạn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    public async Task SaveAsync(NightAuditScanSnapshot snapshot, CancellationToken ct)
    {
        var options = new DistributedCacheEntryOptions { SlidingExpiration = NightAuditScanRules.SlidingExpiration };
        await _cache.SetAsync(Key(snapshot.UserId, snapshot.HotelId, snapshot.ScanRunId), JsonSerializer.SerializeToUtf8Bytes(snapshot, Json), options, ct);
        await _cache.SetAsync(LatestKey(snapshot.UserId, snapshot.HotelId), System.Text.Encoding.UTF8.GetBytes(snapshot.ScanRunId), options, ct);
    }

    /// <summary>Hàm làm gì: đọc bản tạm của chính người dùng ở khách sạn (đọc làm mới hạn trượt). Tham số: người dùng, khách sạn, mã lượt, token. Trả về: bản tạm hoặc null. Tác dụng phụ: đọc bộ nhớ đệm.</summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="runId">Mã lượt.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản tạm hoặc null.</returns>
    public async Task<NightAuditScanSnapshot?> GetAsync(int userId, int hotelId, string runId, CancellationToken ct)
    {
        var bytes = await _cache.GetAsync(Key(userId, hotelId, runId), ct);
        if (bytes is null)
            return null;
        try
        {
            var snapshot = JsonSerializer.Deserialize<NightAuditScanSnapshot>(bytes, Json);
            // [Guard] IDOR: khoá đã gồm người dùng + khách sạn; đối chiếu thêm nội dung (phòng khoá trùng do lỗi lập trình).
            return snapshot is not null && snapshot.UserId == userId && snapshot.HotelId == hotelId ? snapshot : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Hàm làm gì: mã lượt gần nhất của người dùng ở khách sạn (còn hạn). Tham số: người dùng, khách sạn, token. Trả về: mã hoặc null. Tác dụng phụ: đọc bộ nhớ đệm.</summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mã lượt hoặc null.</returns>
    public async Task<string?> LatestAsync(int userId, int hotelId, CancellationToken ct)
    {
        var bytes = await _cache.GetAsync(LatestKey(userId, hotelId), ct);
        return bytes is null ? null : System.Text.Encoding.UTF8.GetString(bytes);
    }

    /// <summary>Hàm làm gì: đặt dấu «đang chạy» (R-11-06-28) nếu chưa có. Tham số: người dùng, khách sạn, tuổi tối đa, token. Trả về: true = đã đặt; false = đang có lượt chạy. Tác dụng phụ: ghi bộ nhớ đệm.</summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="maxAge">Tuổi tối đa tuyệt đối.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đã đặt.</returns>
    public async Task<bool> TryMarkRunningAsync(int userId, int hotelId, TimeSpan maxAge, CancellationToken ct)
    {
        var key = RunningKey(userId, hotelId);
        if (await _cache.GetAsync(key, ct) is not null)
            return false;
        await _cache.SetAsync(key, Marker, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = maxAge }, ct);
        return true;
    }

    /// <summary>Hàm làm gì: gỡ dấu «đang chạy». Tham số: người dùng, khách sạn. Trả về: tác vụ. Tác dụng phụ: xoá khoá (không nhận token huỷ — luôn gỡ kể cả khi lượt bị huỷ).</summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Tác vụ.</returns>
    public Task ClearRunningAsync(int userId, int hotelId) => _cache.RemoveAsync(RunningKey(userId, hotelId), CancellationToken.None);

    private static string Key(int userId, int hotelId, string runId) => string.Create(CultureInfo.InvariantCulture, $"night-audit-scan:{userId}:{hotelId}:{runId.Trim()}");

    private static string LatestKey(int userId, int hotelId) => string.Create(CultureInfo.InvariantCulture, $"night-audit-scan-latest:{userId}:{hotelId}");

    private static string RunningKey(int userId, int hotelId) => string.Create(CultureInfo.InvariantCulture, $"night-audit-scan-running:{userId}:{hotelId}");
}
