using System.Text.Json;
using App.Modules.PMS.Application;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Bản tạm Rà soát (R-11-06-24; IDOR): khoá theo (người dùng, khách sạn, ScanRunId) — hai khách sạn cùng mã lượt KHÔNG đè nhau; và lớp phòng thủ thứ hai: nội dung mang khách sạn khác với khoá
/// ⇒ không trả (mỗi lớp có một ca riêng để đột biến bỏ từng lớp đều bị bắt).
/// </summary>
public sealed class NightAuditScanStoreTests
{
    private readonly IDistributedCache _cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    private static NightAuditScanSnapshot Snap(int hotelId, string status = NightAuditScanRules.StatusDone)
        => new() { ScanRunId = "run-1", UserId = 7, HotelId = hotelId, Status = status, FromDate = new DateTime(2026, 11, 20), ToDate = new DateTime(2026, 11, 21) };

    [Fact]
    public async Task HaiKhachSanCungMaLuot_KhongDeNhau()
    {
        var store = new NightAuditScanStore(_cache);

        await store.SaveAsync(Snap(1), default);
        await store.SaveAsync(Snap(2, NightAuditScanRules.StatusInterrupted), default);

        (await store.GetAsync(7, 1, "run-1", default))!.Status.Should().Be(NightAuditScanRules.StatusDone);
        (await store.GetAsync(7, 2, "run-1", default))!.Status.Should().Be(NightAuditScanRules.StatusInterrupted);
        (await store.GetAsync(8, 1, "run-1", default)).Should().BeNull();   // người khác
    }

    [Fact]
    public async Task NoiDungKhacKhachSanCuaKhoa_KhongTra()
    {
        var store = new NightAuditScanStore(_cache);
        await _cache.SetAsync("night-audit-scan:7:2:run-1", JsonSerializer.SerializeToUtf8Bytes(Snap(1)), new DistributedCacheEntryOptions());

        (await store.GetAsync(7, 2, "run-1", default)).Should().BeNull();
    }
}
