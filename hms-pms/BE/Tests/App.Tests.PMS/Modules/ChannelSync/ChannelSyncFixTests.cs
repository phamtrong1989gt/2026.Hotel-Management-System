using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.ChannelOrder;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using PTCore.Application;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Đợt sửa sau hai lượt soát (#51): khi không chắc thì kênh giữ số thấp, và không đẩy được thì màn phải thấy.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelSyncFixTests
{
    private static readonly Lazy<DateTime> Start = new(() => ChannelSyncClock.Now.AddSeconds(5));

    private static DateTime T0 => Start.Value;

    private static Task<ChannelAutoPushResult> Run(ChannelSyncRig rig, DateTime? now = null, DateTime? failingSince = null)
    {
        rig.DueAgain();
        return rig.Side().Auto.RunAsync(now ?? T0, failingSince);
    }

    private static void NotCaughtUp(ChannelSyncRig rig) => rig.Sql("UPDATE \"ChannelConnectionState\" SET FirstLivePullDone = 0");

    private static (long Ok, List<string> Message) Card(ChannelSyncRig rig)
        => (rig.Count("SELECT COALESCE(LastPushOk, -1) FROM \"ChannelConnectionState\""), rig.Rows("SELECT COALESCE(LastPushMessage, '') FROM \"ChannelConnectionState\""));

    // ── 1. Chưa kéo bù xong = chưa biết đơn ──

    [Fact]
    public async Task ChuaKeoBuXong_TuDongHoan_QuaBaMuoiPhutChiDayGiam()
    {
        using var rig = new ChannelSyncRig();
        NotCaughtUp(rig);
        rig.Pull = new StubPullRunner(ChannelPullOutcome.Done);
        rig.Enqueue(rig.Type, 0, 1);
        rig.Hold("DLX", 5, 0);
        rig.Hold("DLX", 0, 1);

        var held = await Run(rig);
        (held.Ran, held.PullFailing).Should().Be((false, true));
        rig.Link.Saves.Should().BeEmpty();

        await Run(rig, T0.AddMinutes(31), failingSince: T0);
        ChannelSyncRig.Lines(rig.Link.Saves.Single()).Should().Equal(("DLX", 0, 0, 2));
    }

    [Fact]
    public async Task ChuaKeoBuXong_DayTay_TuChoiOTang_OGiamVaSoKhongVanGui()
    {
        using var rig = new ChannelSyncRig();
        NotCaughtUp(rig);
        rig.Hold("DLX", 0, 0);
        rig.Hold("DLX", 2, 1);

        var result = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1), (1, 1), (2, 1), (3, 0)));

        var cells = result.Data!.Cells.OrderBy(x => x.Date).ToList();
        cells.Select(x => x.State).Should().Equal("notSent", "pushed", "notSent", "pushed");
        result.Data.Warning.Should().BeNull("lý do nằm ở từng ô, câu thành công lõi tự điền không được thành cảnh báo");
        cells[0].Message.Should().Be(ChannelPushRules.MsgNoIncrease);
        cells[2].Message.Should().Be(ChannelPushRules.MsgNoIncrease, "số kênh đang giữ chưa biết thì không chắc là giảm");
        rig.Link.Inventory[("DLX", ChannelSyncRig.Night(0))].Should().Be(0);
    }

    // ── 2. Thẻ số ──

    [Fact]
    public async Task NhipKhongCoViec_KhongGhiDeKetQuaCu()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnectionState\" SET LastPushOk = 0, LastPushCells = 7, LastPushMessage = 'câu cũ', LastPushAt = NULL");

        (await rig.Side().Auto.RunAsync(T0, null)).Ran.Should().BeFalse();

        Card(rig).Should().BeEquivalentTo((0L, new List<string> { "câu cũ" }));
        rig.Count("SELECT LastPushCells FROM \"ChannelConnectionState\"").Should().Be(7);
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastPushAt IS NOT NULL").Should().Be(1);
    }

    [Fact]
    public async Task ConDongDangThuLai_TheVanDo_XanhKhiLuotCoViecChayHetKhongLoi()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        rig.Link.GetError = HotelLinkErrorKind.TamThoi;
        await Run(rig);
        Card(rig).Ok.Should().Be(0);

        rig.Sql("UPDATE \"ChannelConnectionState\" SET LastPushOk = 1, LastPushMessage = NULL");
        rig.Link.GetError = null;
        await Run(rig, T0.AddSeconds(10));
        Card(rig).Ok.Should().Be(0, "dòng chờ thử lại chưa tới hạn");
        Card(rig).Message.Should().Equal(ChannelPushRules.MsgNoAnswer);

        await Run(rig, T0.AddMinutes(2));
        Card(rig).Ok.Should().Be(1);
    }

    [Fact]
    public async Task LoaiBiTuChoi_LoaiKhacXongVanDo_DayDuocLaiThiKhepDongLoi()
    {
        using var rig = new ChannelSyncRig();
        var other = rig.AddType("SUP", 3);
        rig.Enqueue(other, 0, 0);
        rig.Link.RefusedOnSave.Add("SUP");
        await Run(rig);

        rig.Enqueue(rig.Type, 0, 0);
        await Run(rig, T0.AddMinutes(10));
        Card(rig).Ok.Should().Be(0);
        Card(rig).Message.Single().Should().StartWith("Invalid room");

        rig.Link.RefusedOnSave.Clear();
        rig.Enqueue(other, 0, 0);
        await Run(rig, T0.AddMinutes(20));
        rig.Queue("Status = 3").Should().Be(0);
        rig.Queue($"Status = 4 AND LastErrorCode = '{ChannelPushRules.CodeResolved}'").Should().Be(1);
        Card(rig).Ok.Should().Be(1);
    }

    // ── 4. Kéo đơn trước và giữa lượt ──

    [Fact]
    public async Task DangCoLuotKeoKhac_BoQuaKhongGhiTinhTrang()
    {
        using var rig = new ChannelSyncRig();
        rig.Pull = new StubPullRunner(ChannelPullOutcome.Busy);
        rig.Enqueue(rig.Type, 0, 0);

        var result = await Run(rig);

        result.Should().Be(ChannelAutoPushResult.Idle);
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastPushAt IS NULL AND LastPushOk IS NULL AND PushLeaseUntil IS NULL").Should().Be(1);
        rig.Queue("Status = 0").Should().Be(1);
    }

    [Theory]
    [InlineData(ChannelPullOutcome.Done, 2)]
    [InlineData(ChannelPullOutcome.Failed, 1)]
    public async Task LuotDai_QuaHaiPhutKeoLaiTruocDoanKe_KhongKeoDuocThiChiDayGiam(ChannelPullOutcome second, int saves)
    {
        using var rig = new ChannelSyncRig();
        var pull = new StubPullRunner(ChannelPullOutcome.Done, second);
        rig.Pull = pull;
        rig.Enqueue(rig.Type, 0, 14);
        rig.Link.OnSave = () =>
        {
            rig.Clock.Now = rig.Clock.Now.AddMinutes(3);
            return Task.CompletedTask;
        };

        await Run(rig);

        pull.Calls.Should().Be(2);
        rig.Link.Saves.Should().HaveCount(saves);
        rig.Queue("Status = 2").Should().Be(saves == 2 ? 1 : 0);
        Card(rig).Ok.Should().Be(saves == 2 ? 1 : 0);
    }

    // ── 5. Đơn vào đặt phòng giữa hai lần đọc ──

    [Fact]
    public async Task DonVaoDatPhongGiuaHaiLanDoc_SoKhongBaoGioCaoHonThat()
    {
        using var rig = new ChannelSyncRig();
        rig.Base.Link.Bookings = [];
        var reads = 0;
        var converted = false;
        Task Between()
        {
            if (++reads == 1)
            {
                rig.Base.Rig.SeedBooking("BK-DOI");
                converted = true;
            }

            return Task.CompletedTask;
        }

        var side = rig.Side();
        var stock = new Mock<IReservationAvailability>();
        stock.Setup(x => x.GetNightlyAsync(It.IsAny<int?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Returns(async (int? type, DateTime from, DateTime to, CancellationToken ct) =>
            {
                var rows = await side.Availability.GetNightlyAsync(type, from, to, ct);
                await Between();
                return rows;
            });
        var holds = new HookedHolds(() => converted ? [] : [new ChannelOrderHold(1, "BK-DOI", "web", EChannelOrderStatus.Pending, rig.Type, ChannelSyncRig.Day(0), 1)], Between);
        var numbers = side.NumbersWith(holds, stock.Object);

        var set = (await numbers.GetAsync(ChannelSyncRig.Day(0), ChannelSyncRig.Day(0)))!;

        set.Numbers.Single().Value.Should().BeLessThanOrEqualTo(1, "thật còn một phòng; thà trừ hai lần còn hơn không trừ lần nào");
    }

    // ── 6. Đẩy tay đã giành lượt thì chạy tới cùng ──

    [Fact]
    public async Task DayTay_NguoiDungHuyGiuaChung_VanGhiNhatKyVaXepTraLai()
    {
        using var rig = new ChannelSyncRig();
        using var cancel = new CancellationTokenSource();
        rig.Link.OnSave = () =>
        {
            cancel.Cancel();
            return Task.CompletedTask;
        };

        await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1)), cancel.Token);

        rig.Logs("Operation = 1").Should().Be(1);
        rig.Queue($"SourceEventCode = '{ChannelPushRules.SourceManual}'").Should().Be(1);
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE PushLeaseUntil IS NULL").Should().Be(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DayTay_KhongRoKetQua_VanXepTraLaiOKhacSoPms(bool throws)
    {
        using var rig = new ChannelSyncRig();
        if (throws)
            rig.Link.OnSave = () => throw new TimeoutException();
        else
            rig.Link.SaveError = HotelLinkErrorKind.TamThoi;

        var result = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1), (1, 2)));

        result.Status.Should().BeFalse();
        rig.Queue($"SourceEventCode = '{ChannelPushRules.SourceManual}' AND DateFrom = '{ChannelSyncRig.Night(0):yyyy-MM-dd}' AND DateTo = '{ChannelSyncRig.Night(0):yyyy-MM-dd}'").Should().Be(1);
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE PushLeaseUntil IS NULL").Should().Be(1);
    }

    // ── 7. Vừa bị từ chối vừa còn đêm chưa gửi ──

    [Fact]
    public async Task DongCoOBiTuChoiVaDemChuaGui_XepLaiTuDemChuaGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 14);
        rig.Link.RefusedOnSave.Add("DLX");
        rig.Link.OnSave = () =>
        {
            rig.Clock.Now = rig.Clock.Now.AddMinutes(9);
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Queue($"Status = 0 AND DateFrom = '{ChannelSyncRig.Night(10):yyyy-MM-dd}'").Should().Be(1);
    }

    // ── 8. Job ──

    [Fact]
    public async Task Job_GioRiengTungKhachSan_KhongVaoDuocThiBaoHongVaCanhBaoMotLan()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"Hotel\" SET ChannelSyncEnabled = 1, Status = 1");
        var times = new List<DateTime>();
        var auto = new Mock<IChannelAutoPush>();
        auto.Setup(x => x.RunAsync(It.IsAny<DateTime>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .Returns(async (DateTime now, DateTime? _, CancellationToken _) =>
            {
                times.Add(now);
                await Task.Delay(50);
                return ChannelAutoPushResult.Idle;
            });
        var registry = new Mock<IBackgroundJobRegistry>();
        var logger = new Mock<ILogger<ChannelPushScheduler>>();
        var broken = false;

        var services = new ServiceCollection();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddSingleton(registry.Object);
        services.AddScoped(sp =>
        {
            var header = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request.Headers["RoleCode"].ToString() ?? string.Empty;
            var department = int.TryParse(header[(header.LastIndexOf('-') + 1)..], out var id) ? id : ReservationRig.Dept1;
            return rig.Side(broken ? ReservationRig.Dept1 : department);
        });
        services.AddScoped<IHotelContext>(sp => sp.GetRequiredService<SyncSide>().Orders.Reservation.Hotel);
        services.AddScoped(_ => auto.Object);
        services.AddScoped<IChannelSyncCleaner>(sp => sp.GetRequiredService<SyncSide>().Cleaner);
        services.AddScoped<IHotelRepository>(_ => rig.Base.Hotels(ReservationRig.Dept1));
        using var provider = services.BuildServiceProvider();
        var scope = new ChannelHotelScope(provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new NotificationSchedulerOptions { RunAsUserId = ReservationRig.ActorId, RunAsRoleCode = "JOB" }));
        var scheduler = new ChannelPushScheduler(provider.GetRequiredService<IServiceScopeFactory>(), provider, scope, Options.Create(new ChannelPushOptions()), logger.Object);
        int Warnings() => logger.Invocations.Count(x => x.Arguments[0] is LogLevel.Warning);

        await scheduler.TickOnceAsync(T0, default);
        times.Should().HaveCount(2);
        (times[1] - times[0]).Should().BeGreaterThan(TimeSpan.FromMilliseconds(30));

        broken = true;   // khách sạn 2 không còn vào được bằng tài khoản job
        await scheduler.TickOnceAsync(T0.AddMinutes(1), default);
        await scheduler.TickOnceAsync(T0.AddMinutes(2), default);

        Warnings().Should().Be(1);
        registry.Verify(x => x.ReportResult(ChannelPushScheduler.JobKey, false, It.IsAny<string>(), It.IsAny<DateTime?>()), Times.Exactly(2));
    }

    // ── 9. Mọi loại bị từ chối cùng một câu ──

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MoiLoaiBiTuChoiCungMotCau_LaLoiChung_DungLuot(bool onRead)
    {
        using var rig = new ChannelSyncRig();
        var other = rig.AddType("SUP", 3);
        rig.Enqueue(rig.Type, 0, 14);
        rig.Enqueue(other, 0, 14);
        if (onRead)
        {
            rig.Link.RefusedOnGet.Add("DLX");
            rig.Link.RefusedOnGet.Add("SUP");
        }
        else
        {
            rig.Link.RefusedOnSave.Add("DLX");
            rig.Link.RefusedOnSave.Add("SUP");
            rig.Link.RefusalMessage = "Property suspended";
        }

        await Run(rig);

        rig.Queue("Status = 0 AND Attempts = 1 AND LastErrorCode = 'TAM_THOI'").Should().Be(2);
        rig.Queue("Status = 3").Should().Be(0);
        rig.Link.Gets.Should().HaveCount(onRead ? 3 : 1, "không hỏi lại từng loại ở đoạn sau");
        rig.Link.Saves.Should().HaveCount(onRead ? 0 : 3);
        rig.Logs("ErrorCode = 'TAM_THOI' AND Result = 2").Should().Be(1);
    }

    // ── 10, 11. Khoảng được đẩy ──

    [Fact]
    public async Task NgayHeThongTre_KhongGuiNgayDaQua()
    {
        using var rig = new ChannelSyncRig();
        rig.App.Now = ChannelSyncRig.Day(3).AddHours(1);
        rig.Sql("UPDATE \"ChannelConnection\" SET PushDays = 5");
        rig.Enqueue(rig.Type, 0, 40);
        rig.Enqueue(rig.Type, 0, 2);

        await Run(rig);

        rig.Link.Inventory.Keys.Select(x => x.Night).Order().Should().Equal(Enumerable.Range(3, 5).Select(ChannelSyncRig.Night));
        rig.Queue($"LastErrorCode = '{ChannelPushRules.CodePast}'").Should().Be(1);

        var board = (await rig.Side().Service.Board(new ChannelSyncRangeCommand { From = ChannelSyncRig.Day(0), Days = 3 })).Data!;
        (board.From, board.PushUntil).Should().Be((ChannelSyncRig.Day(3), ChannelSyncRig.Day(7)));
        (await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (2, 1)))).Message.Should().Be(ChannelSyncService.MsgPastDate);
    }

    [Fact]
    public async Task DayTay_NgoaiSoNgayDayTruoc_TuChoi()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnection\" SET PushDays = 10");
        var service = rig.Side().Service;

        var result = await service.Push(ChannelSyncRig.Cells(rig.Type, (10, 1)));

        (result.Status, result.Message).Should().Be((false, "Chỉ đẩy được tới 30/11/2026 theo Số ngày đẩy trước ở Cấu hình Hotel Link"));
        (await service.Push(ChannelSyncRig.Cells(rig.Type, (9, 1)))).Status.Should().BeTrue();
        (await service.Board(new ChannelSyncRangeCommand())).Data!.PushUntil.Should().Be(ChannelSyncRig.Day(9));
    }

    // ── 12. Khung giữ chỗ cộng trừ khớp ──

    [Fact]
    public async Task Holds_DonKenhChoChiNamOChannelHold()
    {
        using var rig = new ChannelSyncRig(defaults: false);
        await rig.Base.Pull(ChannelOrderRig.Booking("CH-1", arrivalOffset: 0, nights: 1, guest: "Web"));
        rig.Base.Rig.SeedBooking("BK-1");

        var holds = (await rig.Side().Service.Holds(new ChannelSyncHoldsCommand { RoomTypeId = rig.Type, Date = ChannelSyncRig.Day(0) })).Data!;

        (holds.Held, holds.ChannelHold).Should().Be((1, 1));
        (holds.Total - holds.Blocked - holds.Held - holds.ChannelHold).Should().Be(holds.Free);
        holds.Rows.Count(x => !x.ChannelOrder).Should().Be(holds.Held);
    }

    // ── 13. Giãn nhịp đọc, dòng kẹt không chặn dòng mới ──

    [Fact]
    public async Task ReadChannel_BamDon_PhaiDoi()
    {
        using var rig = new ChannelSyncRig();
        var command = new ChannelSyncRangeCommand { Days = 3 };
        (await rig.Side().Service.ReadChannel(command)).Status.Should().BeTrue();

        var again = await rig.Side().Service.ReadChannel(command);

        (again.Status, again.Message).Should().Be((false, ChannelPushRules.MsgReadTooSoon));
        rig.Link.Gets.Should().ContainSingle();
    }

    [Fact]
    public async Task DongThuLaiDonU_KhongChanDongMoi()
    {
        using var rig = new ChannelSyncRig();
        for (var i = 0; i < ChannelAutoPush.BatchSize; i++)
            rig.Enqueue(rig.Type, 0, 0);
        rig.Sql("UPDATE \"ChannelChange\" SET NextAttemptAt = '2026-06-01 00:00:00'");
        rig.Enqueue(rig.Type, 5, 5);

        await Run(rig);

        rig.Queue($"DateFrom = '{ChannelSyncRig.Night(5):yyyy-MM-dd}' AND Status = 2").Should().Be(1);
    }
}
