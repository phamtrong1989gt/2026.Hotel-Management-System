using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bản cài <see cref="IChannelWebhookLookup"/>. TRUY VẤN XUYÊN KHÁCH SẠN CÓ CHỦ ĐÍCH (R-16-06-2): webhook không mang vai trò nên chưa biết khách sạn nào;
/// chỉ đọc trên <see cref="HotelLookupDbContext"/> riêng, mã đi qua tham số, không trả gì ra ngoài máy chủ, không ghi mã vào log (R-16-06-3).
/// </summary>
public sealed class ChannelWebhookLookup : IChannelWebhookLookup
{
    private readonly IDbContextFactory<HotelLookupDbContext> _factory;

    public ChannelWebhookLookup(IDbContextFactory<HotelLookupDbContext> factory)
    {
        _factory = factory;
    }

    /// <inheritdoc />
    public async Task<ChannelWebhookTarget?> FindAsync(string webhookKey, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.Database.SqlQuery<ChannelWebhookTarget>(
                $"SELECT c.HotelId AS HotelId, h.DepartmentMappingId AS DepartmentId, c.WebhookKey AS WebhookKey FROM ChannelConnection AS c INNER JOIN Hotel AS h ON h.Id = c.HotelId WHERE c.WebhookKey = {webhookKey} AND h.Status = 1 AND h.ChannelSyncEnabled = 1") // hotel-scope-ok: webhook ẩn danh, tra khách sạn theo mã bí mật, chỉ đọc
            .ToListAsync(ct);
        return rows.FirstOrDefault(x => string.Equals(x.WebhookKey, webhookKey, StringComparison.Ordinal));
    }
}
