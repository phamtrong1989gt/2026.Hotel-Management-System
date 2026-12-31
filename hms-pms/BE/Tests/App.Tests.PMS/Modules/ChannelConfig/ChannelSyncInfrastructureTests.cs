using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.EInvoiceProvider;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Bộ dùng chung cho #50, #51: ghi nhật ký Hotel Link và kho tình trạng (hạn thuê, kết quả đẩy / kéo).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelSyncInfrastructureTests : IDisposable
{
    private readonly ChannelConfigRig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    private ChannelConnectionStateStore Store()
    {
        var db = _rig.Db();
        return new ChannelConnectionStateStore(new ChannelConnectionStateRepository(db, _cache, db.Ambient!));
    }

    private async Task SeedStateAsync() => (await _rig.Service().SaveConnection(_rig.Connection())).Status.Should().BeTrue();

    [Fact]
    public async Task NhatKy_CheCatVaGhiNguoiThucHien()
    {
        var db = _rig.Db();
        var writer = new ChannelSyncLogWriter(new ChannelSyncLogRepository(db, _cache, db.Ambient!), new FakeCurrentUserService(ChannelConfigRig.Dept1) { UserId = 7 }, new ListLogger<ChannelSyncLogWriter>());

        await writer.WriteAsync(new ChannelSyncLogEntry
        {
            Operation = EChannelSyncOp.Receive, Result = EChannelSyncResult.Success, Scope = new string('s', 500), Automatic = true,
            Message = "liên hệ khach@example.test", ResponsePayload = "{\"Guests\":{\"FirstName\":\"An\"},\"x\":\"" + new string('a', 200_000) + "\"}",
        });

        _rig.Base.Rows("SELECT length(Scope), Message, length(ResponsePayload), CreatedUser, HotelId FROM \"ChannelSyncLog\"").Single()
            .Should().Be("200|liên hệ ***|100000|0|1");
        _rig.Base.Rows("SELECT ResponsePayload FROM \"ChannelSyncLog\"").Single().Should().StartWith("{\"Guests\":\"***\"");
    }

    [Fact]
    public async Task NhatKy_GhiHong_KhongNemRaNgoai()
    {
        var db = _rig.Db();
        var logger = new ListLogger<ChannelSyncLogWriter>();
        var writer = new ChannelSyncLogWriter(new ChannelSyncLogRepository(db, _cache, db.Ambient!), new FakeCurrentUserService(ChannelConfigRig.Dept1), logger);
        _rig.Base.Execute("DROP TABLE \"ChannelSyncLog\"");

        await writer.WriteAsync(new ChannelSyncLogEntry { Operation = EChannelSyncOp.Push, Result = EChannelSyncResult.Failed });

        logger.Entries.Should().ContainSingle();
    }

    [Fact]
    public async Task HanThue_MotNguoiGiu_NhaDungMocMoiNha()
    {
        await SeedStateAsync();

        var push = await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(5));
        push.Should().NotBeNull();
        (await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(5))).Should().BeNull();
        (await Store().TryAcquirePullLeaseAsync(TimeSpan.FromMinutes(5))).Should().NotBeNull("đẩy và kéo có hạn riêng");
        (await Store().ReleasePushLeaseAsync(push!.Value.AddSeconds(1))).Should().BeFalse("không nhả hạn của lượt khác");
        (await Store().ReleasePushLeaseAsync(push.Value)).Should().BeTrue();
        (await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(5))).Should().NotBeNull();
    }

    [Fact]
    public async Task HanThue_HetHan_NguoiKhacLayDuoc()
    {
        await SeedStateAsync();
        await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(-1));

        (await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(5))).Should().NotBeNull();
    }

    [Fact]
    public async Task KetQuaKeo_GiuYeuCauKeoDenSauLucBatDau()
    {
        await SeedStateAsync();
        await Store().RequestPullAsync();
        var requested = (await Store().GetAsync())!.PullRequestedAt!.Value;

        await Store().RecordPullAsync(requested.AddSeconds(-1), true, 0, null);
        (await Store().GetAsync())!.PullRequestedAt.Should().NotBeNull("yêu cầu tới sau lúc lượt kéo bắt đầu");
        (await Store().GetAsync())!.LastOrderAt.Should().BeNull();

        await Store().RecordPullAsync(requested.AddSeconds(1), true, 2, "gọi 0912345678");
        var state = (await Store().GetAsync())!;
        state.PullRequestedAt.Should().BeNull();
        state.LastOrderAt.Should().Be(state.LastPullAt);
        state.LastPullMessage.Should().Be("gọi ***");
    }

    [Fact]
    public async Task ChuaCoDongTinhTrang_KhongGhi()
    {
        (await Store().SetAuthAsync(true)).Should().BeFalse();
        (await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(1))).Should().BeNull();
        _rig.Count("ChannelConnectionState").Should().Be(0);
    }
}
