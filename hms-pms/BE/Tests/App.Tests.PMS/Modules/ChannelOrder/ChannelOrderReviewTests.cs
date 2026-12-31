using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using PTCore.Application;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Đợt soát cuối: mất dấu đặt phòng, kênh mở lại đơn đã huỷ, lượt đầu trùng bản, giữ đơn khi đang xử lý, công tắc tắt, báo đã nhận, job.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelOrderReviewTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    private static HotelLinkBooking B(string type = "New", int quantity = 1, decimal rate = 1_000_000m) => ChannelOrderRig.Booking(type: type, quantity: quantity, rate: rate);

    private void Expect(EChannelOrderStatus status, string? reason = null)
    {
        var order = _rig.Order();
        (order.Status, order.ReasonCode).Should().Be((status, reason), order.ReasonMessage);
    }

    private void Mode(EChannelMode mode) => _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET Mode = {(int)mode}");

    [Theory]
    [InlineData("Cancelled")]
    [InlineData("Modified")]
    public async Task MaTungGanDatPhong_NayKhongConAiMang_DeNguoiXem(string type)
    {
        await _rig.Pull(B());
        var reference = (await _rig.Side().Gateway.FindByOnlineCodeAsync("HL-1")).Single().BookingReference;
        _rig.Rig.Base.Execute("UPDATE \"Reservation\" SET OnlineCode = NULL");

        await _rig.Pull(B(type, rate: 900_000m));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.ReservationGone);
        _rig.Order().ReasonMessage.Should().Be(ChannelOrderReasons.MsgReservationGone(reference));
        ChannelOrderReasons.Short(ChannelOrderReasons.ReservationGone, null).Should().Be("Không thấy đặt phòng");
        _rig.Rig.Reservations().Should().Be(1);
        _rig.BookedRooms().Should().Be(1);
    }

    [Theory]
    [InlineData(1_000_000)]
    [InlineData(900_000)]
    public async Task DonDaHuy_KenhGuiLaiNew_HoiNguoi_KhongSinhThem(int rate)
    {
        await _rig.Pull(B());
        await _rig.Pull(B("Cancelled"));

        await _rig.Pull(B(rate: rate));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.Cancelled);
        _rig.Order().ReasonMessage.Should().Be(ChannelOrderReasons.MsgReopened);
        var rows = _rig.Orders();
        await _rig.Pull(B(rate: rate));
        await _rig.Pull(B(rate: rate));
        _rig.Orders().Should().Be(rows);
        _rig.Rig.Reservations().Should().Be(1);
        _rig.BookedRooms().Should().Be(0);

        await _rig.Pull(B("Modified", rate: 800_000m));
        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.Cancelled);
        _rig.BookedRooms().Should().Be(0);
    }

    [Fact]
    public async Task DonHuyChuaTungCoDatPhong_KenhMoLai_KhongTuTao()
    {
        await _rig.Pull(B("Cancelled"));

        await _rig.Pull(B());

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.Cancelled);
        _rig.Rig.Reservations().Should().Be(0);

        await _rig.Pull(B("Modified", rate: 900_000m));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.Cancelled);
        _rig.Rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task LuotDauChayThat_DonNamOHaiDanhSach_MotDong()
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnectionState\" SET FirstLivePullDone = 0");

        await _rig.Pull(B());

        _rig.Link.Fetches.Should().Be(2);
        _rig.Orders().Should().Be(1);
        Expect(EChannelOrderStatus.Applied);
    }

    [Fact]
    public async Task BiDuaVeChoApTrongLucDangAp_KhongGhiDe()
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PartnerId = NULL");
        await _rig.Pull(B());
        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET PartnerId = {_rig.Rig.Partner}");
        var id = _rig.Order().Id;
        var side = _rig.Side(wrap: inner => new ChannelOrderFixTests.Hooked(inner)
        {
            BeforeCreate = () => { _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET NextAttemptAt = NULL, UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}"); return Task.CompletedTask; },
        });
        (await side.Applier.ClaimAsync(id, [EChannelOrderStatus.NeedAction], 1, true)).Should().BeTrue();

        await side.Applier.ApplyClaimedAsync(id, 1, null);

        _rig.Order().Status.Should().Be(EChannelOrderStatus.Pending);
        _rig.Order().NextAttemptAt.Should().BeNull();
    }

    [Theory]
    [InlineData(10, EChannelOrderStatus.NeedAction)]
    [InlineData(-10, EChannelOrderStatus.Pending)]
    public async Task ApLaiVieCauHinh_KhongLayDonDangCoNguoiGiu(int minutes, EChannelOrderStatus expected)
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PartnerId = NULL");
        await _rig.Pull(B());
        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET PartnerId = {_rig.Rig.Partner}");
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET NextAttemptAt = '{ReservationRig.Text(DateTime.Now.AddMinutes(minutes))}'");
        var side = _rig.Side();
        var db = side.Reservation.Db;
        var hotel = side.Reservation.Hotel;

        await new ChannelOrderRequeue(side.Orders, new ChannelOrderEventRepository(db, _cache, hotel), new ChannelRoomMapRepository(db, _cache, hotel), _rig.Connections(side))
            .RequeueMissingDefaultsAsync();

        _rig.Order().Status.Should().Be(expected);
    }

    [Fact]
    public async Task CongTacTat_KhongThuLaiKhongApDu_VanBoQuaDuoc()
    {
        await _rig.Pull(B(quantity: 3));
        var id = _rig.Order().Id;
        _rig.Rig.Base.Execute("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0");

        (await _rig.Side().Service.Retry(new() { Id = id })).Message.Should().Be(ChannelOrderService.MsgSwitchedOff);
        (await _rig.Side().Service.ApplyOverbook(new() { Id = id, Reason = "đồng ý" })).Message.Should().Be(ChannelOrderService.MsgSwitchedOff);
        _rig.Rig.Reservations().Should().Be(0);
        (await _rig.Side().Service.Ignore(new() { Id = id, Reason = "bỏ" })).Status.Should().BeTrue();
    }

    [Fact]
    public async Task DaBoQua_QuaChayThu_RoiChayThat_VanHoiNguoi()
    {
        await _rig.Pull(B(quantity: 3));
        await _rig.Side().Service.Ignore(new() { Id = _rig.Order().Id, Reason = "đơn thử" });
        Mode(EChannelMode.Test);
        await _rig.Pull(B("Modified"));
        Expect(EChannelOrderStatus.TestOnly);

        Mode(EChannelMode.Live);
        await _rig.Pull(B("Modified"));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.IgnoredBefore);
        _rig.Rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task MaCoBanGhiHongTrongLuot_ChuaBaoDaNhan()
    {
        _rig.Link.AckError = HotelLinkErrorKind.TamThoi;
        await _rig.Pull(B());
        _rig.Link.AckError = null;
        _rig.Rig.Base.Execute($"CREATE TRIGGER hong BEFORE INSERT ON \"ChannelOrder\" WHEN NEW.NotificationType = {(int)EChannelNotificationType.Modified} BEGIN SELECT RAISE(ABORT, 'hong'); END");

        await _rig.Pull(B("Modified", rate: 900_000m));

        _rig.Link.Acked.Should().BeEmpty();
        _rig.Order().AckState.Should().Be(EChannelAckState.Waiting);
    }

    private ChannelPullScheduler Scheduler(ChannelOrderJobHost host, IBackgroundJobRegistry registry, ILogger<ChannelPullScheduler> log)
        => new(host.Provider.GetRequiredService<IServiceScopeFactory>(), new ServiceCollection().AddSingleton(registry).BuildServiceProvider(), host.Scope,
            Options.Create(new ChannelPullOptions()), log);

    [Fact]
    public async Task Job_LuotKeoHong_TinhLaLoi()
    {
        using var host = new ChannelOrderJobHost(_rig);
        var registry = new Mock<IBackgroundJobRegistry>();
        _rig.Link.FetchError = HotelLinkErrorKind.TamThoi;

        await Scheduler(host, registry.Object, new ListLogger<ChannelPullScheduler>()).TickOnceAsync(DateTime.Now, default);

        registry.Verify(x => x.ReportResult(ChannelPullScheduler.JobKey, false, It.IsAny<string>(), It.IsAny<DateTime?>()), Times.Once);
    }

    [Fact]
    public async Task Job_KhongGiuVaiTro_CanhBaoMotLan()
    {
        using var host = new ChannelOrderJobHost(_rig);
        var log = new ListLogger<ChannelPullScheduler>();
        _rig.Rig.Base.Execute("UPDATE \"Hotel\" SET DepartmentMappingId = 999 WHERE Id = 2");
        var scheduler = Scheduler(host, Mock.Of<IBackgroundJobRegistry>(), log);

        await scheduler.TickOnceAsync(DateTime.Now, default);
        await scheduler.TickOnceAsync(DateTime.Now.AddMinutes(1), default);

        log.Entries.Count(x => x.Message.Contains("không giữ vai trò", StringComparison.Ordinal)).Should().Be(1);
    }
}
