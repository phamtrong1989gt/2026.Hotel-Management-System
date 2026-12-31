using System.Linq.Expressions;
using System.Text.Json;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.EInvoiceProvider;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Che chữ chỉ trong giá trị chuỗi · gia hạn hạn thuê · yêu cầu kéo tới chen ngang không bị xoá.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelRedactionAndLeaseTests : IDisposable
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

    [Fact]
    public void Che_SoTienDangSo_MaPhongMaDon_ConNguyen_ThanVanLaJson()
    {
        const string body = "{\"Amount\":150000000,\"TaxFee\":250000000.50,\"Deposit\":\"150000000\",\"Total\":\"150000000.00\",\"RoomId\":\"123456789\",\"BookingId\":\"987654321012\",\"ExtBookingRef\":\"4455667788990\",\"Bookings\":[\"987654321012\"],\"Ghi\":\"gọi 0912345678, khach@example.test\",\"List\":[\"0912345678\"]}";

        var redacted = HotelLinkRedactor.Redact(body)!;

        using var document = JsonDocument.Parse(redacted);
        var root = document.RootElement;
        root.GetProperty("Amount").GetInt64().Should().Be(150_000_000);
        root.GetProperty("TaxFee").GetDecimal().Should().Be(250_000_000.50m);
        root.GetProperty("Deposit").GetString().Should().Be("150000000");
        root.GetProperty("Total").GetString().Should().Be("150000000.00");
        root.GetProperty("RoomId").GetString().Should().Be("123456789");
        root.GetProperty("BookingId").GetString().Should().Be("987654321012");
        root.GetProperty("ExtBookingRef").GetString().Should().Be("4455667788990");
        root.GetProperty("Bookings")[0].GetString().Should().Be("987654321012");
        root.GetProperty("Ghi").GetString().Should().Be("gọi ***, ***");
        root.GetProperty("List")[0].GetString().Should().Be("***");
    }

    [Fact]
    public void Che_KhoaVaEmailNamTrongTenTruong_SoDienThoaiGuiDangSo()
    {
        const string body = "{\"errors\":{\"KHOA-BI-MAT\":[\"invalid\"],\"khach@example.test\":1,\"***\":2},\"Telephone\":84912345678,\"Amount\":150000000}";

        var redacted = HotelLinkRedactor.Redact(body, "KHOA-BI-MAT")!;

        redacted.Should().NotContain("KHOA-BI-MAT").And.NotContain("khach@").And.NotContain("84912345678");
        using var document = JsonDocument.Parse(redacted);
        document.RootElement.GetProperty("errors").EnumerateObject().Should().HaveCount(3, "đổi tên trường không được làm rơi dữ liệu");
        document.RootElement.GetProperty("Telephone").GetString().Should().Be("***");
        document.RootElement.GetProperty("Amount").GetInt64().Should().Be(150_000_000);
        HotelLinkRedactor.Redact(redacted).Should().Be(redacted);
    }

    [Theory]
    [InlineData("{\"Amount\":150000000,\"x\":\"gọi 0912345678\",\"Guests\":{\"a\":1}}")]
    [InlineData("gọi 0912345678 hoặc khach@example.test")]
    [InlineData("<html>0912345678</html>")]
    [InlineData("{ hỏng 0912345678")]
    public void Che_HaiLan_CungKetQua(string text)
    {
        var once = HotelLinkRedactor.Redact(text);

        HotelLinkRedactor.Redact(once).Should().Be(once);
        once.Should().NotContain("0912345678");
    }

    [Fact]
    public async Task GiaHan_ChiKhiMocConDungCuaMinh()
    {
        (await _rig.Service().SaveConnection(_rig.Connection())).Status.Should().BeTrue();
        var push = (await Store().TryAcquirePushLeaseAsync(TimeSpan.FromMinutes(1)))!.Value;
        var pull = (await Store().TryAcquirePullLeaseAsync(TimeSpan.FromMinutes(1)))!.Value;

        (await Store().RenewPushLeaseAsync(push.AddSeconds(1), TimeSpan.FromMinutes(5))).Should().BeNull();
        (await Store().RenewPullLeaseAsync(pull.AddSeconds(1), TimeSpan.FromMinutes(5))).Should().BeNull();
        var pushed = await Store().RenewPushLeaseAsync(push, TimeSpan.FromMinutes(5));
        var pulled = await Store().RenewPullLeaseAsync(pull, TimeSpan.FromMinutes(5));

        pushed.Should().BeAfter(push);
        pulled.Should().BeAfter(pull);
        (await Store().GetAsync())!.PushLeaseUntil.Should().Be(pushed);
        (await Store().RenewPushLeaseAsync(push, TimeSpan.FromMinutes(5))).Should().BeNull("mốc cũ không còn là của mình");
        (await Store().ReleasePushLeaseAsync(pushed!.Value)).Should().BeTrue();
    }

    [Fact]
    public async Task KetQuaKeo_YeuCauMoiChenGiuaLucDocVaLucLuu_KhongBiXoa()
    {
        (await _rig.Service().SaveConnection(_rig.Connection())).Status.Should().BeTrue();
        await Store().RequestPullAsync();
        var startedAt = (await Store().GetAsync())!.PullRequestedAt!.Value.AddSeconds(1);
        var arrived = startedAt.AddMinutes(1);   // ghi thô cùng dạng chữ EF dùng cho SQLite (bỏ số 0 đuôi), token mới so khớp được
        var db = _rig.Db();
        var store = new ChannelConnectionStateStore(new InterruptedStateRepository(db, _cache, db.Ambient!,
            () => _rig.Base.Execute($"UPDATE \"ChannelConnectionState\" SET PullRequestedAt = '{arrived:yyyy-MM-dd HH:mm:ss.FFFFFFF}'")));

        (await store.RecordPullAsync(startedAt, true, 0, null)).Should().BeTrue();

        var state = (await Store().GetAsync())!;
        state.PullRequestedAt.Should().Be(arrived);
        state.LastPullOk.Should().BeTrue();
    }

    /// <summary>Kho tình trạng bị «người khác» ghi chen ngay sau lần đọc đầu tiên.</summary>
    private sealed class InterruptedStateRepository(Microsoft.EntityFrameworkCore.DbContext context, IMemoryCache cache, IHotelContext hotel, Action interrupt)
        : ChannelConnectionStateRepository(context, cache, hotel)
    {
        private Action? _interrupt = interrupt;

        public override async Task<ChannelConnectionState?> FirstOrDefaultAsync(Expression<Func<ChannelConnectionState, bool>> predicate, bool asNoTracking = true, CancellationToken cancellationToken = default)
        {
            var row = await base.FirstOrDefaultAsync(predicate, asNoTracking, cancellationToken);
            _interrupt?.Invoke();
            _interrupt = null;
            return row;
        }
    }
}
