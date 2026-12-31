using System.Security.Claims;
using App.Api.PMS.Persistence;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Reservation;
using App.Tests.PMS.Modules.Room;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Application;

namespace App.Tests.PMS.Modules.ChannelChange;

/// <summary>
/// MOD-16 (A-212) — đối soát 3 mức: 0–7 đêm mỗi 15 phút, 8–30 mỗi giờ, từ 31 tới hết «Số ngày đẩy trước» mỗi đêm. Job chỉ XẾP hàng đợi, chỉ cho khách sạn đang bật kênh bán,
/// và ghi trong ngữ cảnh khách sạn dựng từ tài khoản chạy job.
/// </summary>
public sealed class ChannelReconcileTests : IDisposable
{
    private const int JobUser = 7;
    private const string JobRole = "job";

    private readonly ReservationRig _rig = new();
    private readonly List<IDisposable> _owned = [];
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    private static DateOnly Day(int offset = 0) => DateOnly.FromDateTime(ReservationRig.Today).AddDays(offset);
    private static DateTime At(int day, int hour, int minute = 0) => new DateTime(2026, 11, day, hour, minute, 0);

    private static ChannelReconcileTier Near => ChannelReconcileRules.Tiers[0];
    private static ChannelReconcileTier Mid => ChannelReconcileRules.Tiers[1];
    private static ChannelReconcileTier Far => ChannelReconcileRules.Tiers[2];

    // ── luật thuần ──

    [Theory]
    [InlineData(365, 364)]
    [InlineData(32, 31)]
    [InlineData(100000, ChannelChangeRules.WindowDays - 1)]
    public void BaMuc_NoiNhauKhongChong_PhuKinSoNgayDayTruoc(int pushDays, int lastOffset)
    {
        var windows = ChannelReconcileRules.Tiers.Select(t => ChannelReconcileRules.Window(t, Day(), pushDays)).ToList();

        windows.Should().Equal((Day(0), Day(7)), (Day(8), Day(30)), (Day(31), Day(lastOffset)));
    }

    [Theory]
    [InlineData(10, 9)]
    [InlineData(5, 4)]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    public void SoNgayDayTruocNgan_MucNgoaiCuaSo_BiBo(int pushDays, int lastOffset)
    {
        var windows = ChannelReconcileRules.Tiers.Select(t => ChannelReconcileRules.Window(t, Day(), pushDays)).Where(w => w is not null).Select(w => w!.Value).ToList();

        windows[0].From.Should().Be(Day());
        windows[^1].To.Should().Be(Day(lastOffset));
        windows.Should().HaveCount(lastOffset > 7 ? 2 : 1);
    }

    [Fact]
    public void DenHan_TheoChuKyVaMoiDem()
    {
        ChannelReconcileRules.IsDue(Near, null, At(21, 10)).Should().BeTrue("chưa chạy lần nào");
        ChannelReconcileRules.IsDue(Near, At(21, 10), At(21, 10, 14)).Should().BeFalse();
        ChannelReconcileRules.IsDue(Near, At(21, 10), At(21, 10, 15)).Should().BeTrue();
        ChannelReconcileRules.IsDue(Mid, At(21, 10), At(21, 10, 59)).Should().BeFalse();
        ChannelReconcileRules.IsDue(Mid, At(21, 10), At(21, 11)).Should().BeTrue();

        ChannelReconcileRules.IsDue(Far, At(21, 2), At(21, 23, 59)).Should().BeFalse();
        ChannelReconcileRules.IsDue(Far, At(21, 2), At(22, 1, 59)).Should().BeFalse("đêm mới bắt đầu lúc 2 giờ, không phải 0 giờ");
        ChannelReconcileRules.IsDue(Far, At(21, 2), At(22, 2)).Should().BeTrue();
        ChannelReconcileRules.IsDue(Far, At(21, 1), At(21, 2)).Should().BeTrue("lần chạy 1 giờ sáng còn thuộc đêm trước");
    }

    // ── xếp hàng đợi ──

    private OperationalContext Db(IHotelContext hotel)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_rig.Base.Connection).Options) { Ambient = hotel };
        _owned.Add(db);
        return db;
    }

    private ChannelReconcileRunner Runner(IHotelContext hotel)
    {
        var db = Db(hotel);
        return new ChannelReconcileRunner(new ChannelChangeRepository(db, _cache, hotel), new RoomTypeRepository(db, _cache, hotel), new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel));
    }

    private async Task<IHotelContext> HotelAsync()
    {
        // Người đọc kiểm kết quả: resolver riêng, không bị ca test thu hẹp quyền của tài khoản job ảnh hưởng.
        var hotel = new HotelContext(new FakeCurrentUserService(ReservationRig.Dept1), new FakeAuthorizedUserResolver(), _rig.Base.Resolver, NullLogger<HotelContext>.Instance);
        await hotel.PrefetchAsync();
        return hotel;
    }

    private async Task<List<App.Modules.PMS.Domain.ChannelChange>> RowsAsync()
        => await Db(await HotelAsync()).Set<App.Modules.PMS.Domain.ChannelChange>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    private static List<(DateOnly, DateOnly)> Spans(IEnumerable<App.Modules.PMS.Domain.ChannelChange> rows, int typeId)
        => rows.Where(x => x.RoomTypeId == typeId).Select(x => (x.DateFrom, x.DateTo)).ToList();

    [Fact]
    public async Task XepMoiLoaiPhongKeCaDaNgung_ChayLaiKhongGhiThem_DayXongThiXepLai()
    {
        var stopped = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "OFF"), ("Name", "Đã ngừng"), ("GuestNumber", 2), ("Order", 2), ("Status", 0), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

        (await Runner(await HotelAsync()).EnqueueAsync(ChannelReconcileRules.Tiers, 365)).Should().Be(6);

        var rows = await RowsAsync();
        rows.Should().OnlyContain(x => x.HotelId == 1 && x.SourceEventCode == ChannelReconcileRules.SourceCode && x.Status == EChannelChangeStatus.Pending);
        Spans(rows, _rig.Type).Should().Equal((Day(0), Day(7)), (Day(8), Day(30)), (Day(31), Day(364)));
        Spans(rows, stopped).Should().HaveCount(3);

        (await Runner(await HotelAsync()).EnqueueAsync(ChannelReconcileRules.Tiers, 365)).Should().Be(0, "dòng đang chờ đã phủ");

        _rig.Base.Execute($"UPDATE \"ChannelChange\" SET Status = {(int)EChannelChangeStatus.Done} WHERE Id = {rows[0].Id}");
        (await Runner(await HotelAsync()).EnqueueAsync(ChannelReconcileRules.Tiers, 365)).Should().Be(1, "chỉ dòng đã đẩy xong mới được xếp lại");
    }

    [Fact]
    public async Task DongSuKienDangChoPhuTronKhoang_KhongXepThem_PhuMotPhanThiVanXep()
    {
        await Db(await HotelAsync()).Database.ExecuteSqlRawAsync("DELETE FROM \"ChannelChange\"");
        _rig.Base.SeedRaw("ChannelChange", ("HotelId", 1), ("RoomTypeId", _rig.Type), ("DateFrom", Day(0).ToString("yyyy-MM-dd")), ("DateTo", Day(20).ToString("yyyy-MM-dd")),
            ("SourceEventCode", "EV-01"), ("Status", 0), ("Attempts", 0), ("NextAttemptAt", "2026-11-21 00:00:00"), ("CreatedDate", "2026-11-21 00:00:00"));

        (await Runner(await HotelAsync()).EnqueueAsync(ChannelReconcileRules.Tiers, 365)).Should().Be(2);

        Spans((await RowsAsync()).Where(x => x.SourceEventCode == ChannelReconcileRules.SourceCode), _rig.Type).Should().Equal((Day(8), Day(30)), (Day(31), Day(364)));
    }

    // ── job ──

    private ServiceProvider Services()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddScoped<IHotelRepository>(_ => new HotelRepository(Db(new HotelContext(new FakeCurrentUserService(0), _rig.Base.Users, _rig.Base.Resolver, NullLogger<HotelContext>.Instance)), _cache));
        // Đọc đúng HttpContext job dựng tay: tài khoản ở claim «sid», đơn vị ở header RoleCode «{vai trò}-{đơn vị}».
        services.AddScoped<IHotelContext>(sp =>
        {
            var http = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!;
            var header = http.Request.Headers["RoleCode"].ToString().Split('-');
            var user = new FakeCurrentUserService(int.Parse(header[1])) { UserId = int.Parse(http.User.FindFirstValue("sid")!), RoleCode = header[0] };
            return new HotelContext(user, _rig.Base.Users, _rig.Base.Resolver, NullLogger<HotelContext>.Instance);
        });
        services.AddScoped<IChannelReconcileRunner>(sp => Runner(sp.GetRequiredService<IHotelContext>()));
        services.AddScoped<IChannelConnectionRepository>(sp => new ChannelConnectionRepository(Db(sp.GetRequiredService<IHotelContext>()), _cache, sp.GetRequiredService<IHotelContext>()));
        var provider = services.BuildServiceProvider();
        _owned.Add(provider);
        return provider;
    }

    private ChannelReconcileScheduler Job(int runAsUserId = JobUser)
    {
        var provider = Services();
        return new ChannelReconcileScheduler(provider.GetRequiredService<IServiceScopeFactory>(), provider, Options.Create(new ChannelReconcileOptions()),
            Options.Create(new NotificationSchedulerOptions { RunAsUserId = runAsUserId, RunAsRoleCode = JobRole }), NullLogger<ChannelReconcileScheduler>.Instance);
    }

    private void Switch(bool on) => _rig.Base.Execute($"UPDATE \"Hotel\" SET ChannelSyncEnabled = {(on ? 1 : 0)} WHERE Id = 1");
    private void MarkDone() => _rig.Base.Execute($"UPDATE \"ChannelChange\" SET Status = {(int)EChannelChangeStatus.Done}");

    [Fact]
    public async Task Job_ChiKhachSanBatKenh_NhoMocTungMuc_BatLaiThiSoatToanCuaSo()
    {
        _rig.Base.Users.OnlyHolds((JobUser, JobRole, ReservationRig.Dept1), (JobUser, JobRole, ReservationRig.Dept2));
        var job = Job();

        (await job.TickOnceAsync(At(21, 10), default)).Should().Be(0, "chưa khách sạn nào bật");

        Switch(true);
        Connect(EChannelMode.Live);
        (await job.TickOnceAsync(At(21, 10, 1), default)).Should().Be(3);
        (await RowsAsync()).Should().OnlyContain(x => x.HotelId == 1);

        MarkDone();
        (await job.TickOnceAsync(At(21, 10, 2), default)).Should().Be(0, "chưa mức nào tới hạn");
        (await job.TickOnceAsync(At(21, 10, 16), default)).Should().Be(1, "chỉ mức gần");
        (await RowsAsync())[^1].DateTo.Should().Be(Day(7));

        MarkDone();
        (await job.TickOnceAsync(At(21, 11, 1), default)).Should().Be(2, "mức gần và mức giữa");

        MarkDone();
        Switch(false);
        (await job.TickOnceAsync(At(21, 11, 2), default)).Should().Be(0);
        Switch(true);
        (await job.TickOnceAsync(At(21, 11, 3), default)).Should().Be(3, "vừa bật lại ⇒ soát toàn cửa sổ");
    }

    [Fact]
    public async Task Job_ChuaCauHinhHoacTaiKhoanKhongGiuVaiTro_KhongGhi_CapQuyenXongThiChay()
    {
        Switch(true);
        Connect(EChannelMode.Live);
        (await Job(runAsUserId: 0).TickOnceAsync(At(21, 10), default)).Should().Be(0);

        _rig.Base.Users.OnlyHolds((JobUser, JobRole, ReservationRig.Dept2));
        var job = Job();
        (await job.TickOnceAsync(At(21, 10), default)).Should().Be(0);
        (await RowsAsync()).Should().BeEmpty();

        _rig.Base.Users.OnlyHolds((JobUser, JobRole, ReservationRig.Dept1));
        (await job.TickOnceAsync(At(21, 10, 1), default)).Should().Be(3, "lượt bị bỏ qua không được tính là đã soát");
    }

    /// <summary>R-16-04-10: chỉ khách sạn Chạy thật mới được xếp, và khoảng theo «Số ngày đẩy trước» của khách sạn.</summary>
    [Fact]
    public async Task Job_ChuaChayThatThiKhongXep_ChayThatThiTheoSoNgayDayTruocCuaKhachSan()
    {
        _rig.Base.Users.OnlyHolds((JobUser, JobRole, ReservationRig.Dept1));
        Switch(true);
        var job = Job();
        (await job.TickOnceAsync(At(21, 10), default)).Should().Be(0, "chưa lưu cấu hình");

        Connect(EChannelMode.Test, pushDays: 20);
        (await job.TickOnceAsync(At(21, 10, 1), default)).Should().Be(0, "đang Chạy thử");
        (await RowsAsync()).Should().BeEmpty();

        _rig.Base.Execute($"UPDATE \"ChannelConnection\" SET Mode = {(int)EChannelMode.Live}");
        (await job.TickOnceAsync(At(21, 10, 2), default)).Should().Be(2, "mức xa nằm ngoài 20 ngày");
        (await RowsAsync()).Max(x => x.DateTo).Should().Be(Day(19));
    }

    private void Connect(EChannelMode mode, int pushDays = 365)
        => _rig.Base.SeedRaw("ChannelConnection", ("HotelId", 1), ("ProviderCode", "HOTELLINK"), ("Mode", (int)mode), ("PushEnabled", 1), ("PushIntervalMinutes", 5), ("PushDays", pushDays),
            ("PullEnabled", 1), ("PullIntervalMinutes", 1), ("PullLookbackDays", 3), ("WebhookKey", "khoa-webhook-thu-nghiem-du-ba-muoi-hai-ky-tu"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    [Fact]
    public void DangKy_JobTrongApiVaBoXepHangDoi()
    {
        var module = new ServiceCollection().AddPmsModule();

        module.Should().Contain(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(ChannelReconcileScheduler));
        module.Should().Contain(d => d.ServiceType == typeof(IChannelReconcileRunner) && d.ImplementationType == typeof(ChannelReconcileRunner) && d.Lifetime == ServiceLifetime.Scoped);
        foreach (var dependency in typeof(ChannelReconcileRunner).GetConstructors().Single().GetParameters())
            module.Should().Contain(d => d.ServiceType == dependency.ParameterType, $"thiếu đăng ký {dependency.ParameterType.Name}");
    }

    public void Dispose()
    {
        foreach (var owned in _owned)
            owned.Dispose();
        _cache.Dispose();
        _rig.Dispose();
    }
}
