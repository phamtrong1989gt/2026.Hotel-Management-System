using App.Api.PMS.Persistence;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Reservation;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.ChannelChange;

/// <summary>
/// MOD-16 · M16-F04 (A-211) — bên nhận ghi hàng đợi đẩy kênh bán. Chạy trên SQLite của rig đặt phòng: lệnh THẬT phát sự kiện (bộ phát giả ghi lại), rồi đưa đúng sự kiện đó vào bên nhận.
/// Canh: công tắc «Kết nối kênh bán» tắt ⇒ không ghi; loại phòng + khoảng đêm của từng thao tác; thuê giờ / đổi đối tác / chuyển phòng cùng loại ⇒ không ghi; cửa sổ 720 đêm.
/// </summary>
public sealed class ChannelChangeHandlerTests : IDisposable
{
    private readonly ReservationRig _rig = new();
    private readonly List<IDisposable> _owned = [];
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    private static DateTime Today => ReservationRig.Today;
    private static DateOnly Day(int offset = 0) => DateOnly.FromDateTime(ReservationRig.Today).AddDays(offset);

    private void TurnOn() => _rig.Base.Execute("UPDATE \"Hotel\" SET ChannelSyncEnabled = 1 WHERE Id = 1");

    private async Task<(ChannelChangeEventHandler Handler, OperationalContext Db)> HandlerAsync()
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_rig.Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(ReservationRig.Dept1), _rig.Base.Users, _rig.Base.Resolver, NullLogger<HotelContext>.Instance);
        await hotel.PrefetchAsync();
        db.Ambient = hotel;
        var handler = new ChannelChangeEventHandler(
            new ChannelChangeRepository(db, _cache, hotel), new HotelRepository(db, _cache), new ReservationRoomRepository(db, _cache, hotel), new ReservationRoomPriceRepository(db, _cache, hotel),
            new RoomRepository(db, _cache, hotel), new RoomTypeRepository(db, _cache, hotel), new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel));
        return (handler, db);
    }

    /// <summary>Đưa các sự kiện lệnh vừa phát vào bên nhận, mỗi sự kiện đúng overload của kiểu nó.</summary>
    private async Task FeedAsync(params object[] events)
    {
        var (handler, _) = await HandlerAsync();
        foreach (var e in events)
        {
            await (e switch
            {
                ReservationCreatedEvent x => handler.HandleAsync(x),
                ReservationChangedEvent x => handler.HandleAsync(x),
                ReservationRoomCancelledEvent x => handler.HandleAsync(x),
                ReservationRoomCancelUndoneEvent x => handler.HandleAsync(x),
                ReservationRoomCheckedOutEvent x => handler.HandleAsync(x),
                ReservationRoomCheckOutUndoneEvent x => handler.HandleAsync(x),
                ReservationRoomMovedEvent x => handler.HandleAsync(x),
                RoomBlockChangedEvent x => handler.HandleAsync(x),
                RoomChangedEvent x => handler.HandleAsync(x),
                _ => Task.CompletedTask,
            });
        }
    }

    private async Task<List<App.Modules.PMS.Domain.ChannelChange>> RowsAsync()
    {
        var (_, db) = await HandlerAsync();
        return await db.Set<App.Modules.PMS.Domain.ChannelChange>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    }

    private async Task<object[]> CreateAsync(int rooms = 2, int nights = 2)
    {
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(_rig.Create(rooms, nights), false);
        result.Status.Should().BeTrue(r.Errors + result.Message);
        return r.Events.Published.Select(x => x.Event).ToArray();
    }

    [Fact]
    public async Task CongTacTat_KhongGhiDongNao()
    {
        await FeedAsync(await CreateAsync());

        (await RowsAsync()).Should().BeEmpty("khách sạn chưa bật Kết nối kênh bán (NULL đọc là Tắt)");
    }

    [Fact]
    public async Task TaoDon_HaiPhongCungLoaiCungNgay_GhiMotDong_DungKhoangDem()
    {
        TurnOn();

        await FeedAsync(await CreateAsync(rooms: 2, nights: 2));

        var row = (await RowsAsync()).Should().ContainSingle("hai phòng cùng loại, cùng khoảng gộp trong một sự kiện").Subject;
        row.HotelId.Should().Be(1);
        row.RoomTypeId.Should().Be(_rig.Type);
        row.DateFrom.Should().Be(Day());
        row.DateTo.Should().Be(Day(1), "trả ngày T+2 ⇒ đêm cuối là T+1");
        row.SourceEventCode.Should().Be("EV-01");
        row.Status.Should().Be(EChannelChangeStatus.Pending);
        row.Attempts.Should().Be(0);
    }

    [Fact]
    public async Task TraSom_NhaTuNgayHeThongToiDemCuoiDaGiu_DuNgayTraDaBiGhiDe()
    {
        TurnOn();
        var start = Today.AddDays(-1).AddHours(14);
        var (reservation, room) = _rig.SeedBooking("BK-2026-00031", roomId: _rig.Room101, checkIn: start, days: 3);   // đêm T-1, T, T+1
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '2026-11-20' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        for (var night = start.Date; night < start.Date.AddDays(3); night = night.AddDays(1))
            _rig.SeedPrice(room, night, 0, physicalRoom: _rig.Room101, status: 3);
        var r = _rig.Request();

        var result = await r.Service.CheckOut(new CheckOutCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, ExpectedDate = "2026-11-21", EarlyDepartureReason = "khách về sớm", RequestId = "co-1",
        }, true);
        result.Status.Should().BeTrue(r.Errors + result.Message);
        await FeedAsync(r.Events.Published.Select(x => x.Event).ToArray());

        var row = (await RowsAsync()).Should().ContainSingle().Subject;
        row.SourceEventCode.Should().Be("EV-08");
        row.RoomTypeId.Should().Be(_rig.Type);
        row.DateFrom.Should().Be(Day(), "đêm trước ngày hệ thống không đẩy");
        row.DateTo.Should().Be(Day(1), "đêm T+1 bị cắt khi trả sớm vẫn phải nhả lên kênh");
    }

    [Fact]
    public async Task Huy_GhiDongEv09_KemMaLanThaoTac()
    {
        TurnOn();
        var (_, room) = _rig.SeedBooking("BK-2026-00032", checkIn: Today.AddDays(3).AddHours(14), days: 2);

        await FeedAsync(new ReservationRoomCancelledEvent(1, 1, room, EReservationRoomStatus.Cancel, "khách huỷ", "c-9"));

        var row = (await RowsAsync()).Should().ContainSingle().Subject;
        (row.SourceEventCode, row.SourceEventId, row.DateFrom, row.DateTo).Should().Be(("EV-09", "c-9", Day(3), Day(4)));
    }

    [Fact]
    public async Task HoanTacTraPhongVaHoanTacHuy_GhiLaiTuNgayHeThong()
    {
        TurnOn();
        var (_, room) = _rig.SeedBooking("BK-2026-00036", checkIn: Today.AddDays(-1).AddHours(14), days: 3);   // đêm T-1, T, T+1

        await FeedAsync(
            new ReservationRoomCheckOutUndoneEvent(1, 1, room, _rig.Room101, Today, Today, null, "nhầm", "u-1"),
            new ReservationRoomCancelUndoneEvent(1, 1, room, EReservationRoomStatus.Cancel, "nhầm", Today, null, "u-2"));

        (await RowsAsync()).Select(x => (x.SourceEventCode, x.SourceEventId, x.DateFrom, x.DateTo)).Should().Equal(("EV-27", "u-1", Day(), Day(1)), ("EV-28", "u-2", Day(), Day(1)));
    }

    [Fact]
    public async Task PhongDonThueGio_KhongGhi()
    {
        TurnOn();
        var room = _rig.SeedRoom(1, roomId: _rig.Room101, checkIn: Today.AddHours(9), rental: (int)ERentalType.Hour);

        await FeedAsync(new ReservationRoomCancelledEvent(1, 1, room, EReservationRoomStatus.Cancel, null, "c-1"));

        (await RowsAsync()).Should().BeEmpty("thuê giờ không chiếm số phòng trống");
    }

    [Fact]
    public async Task SuaNgay_HopKhoangCuVaMoi()
    {
        TurnOn();
        var (_, room) = _rig.SeedBooking("BK-2026-00033", checkIn: Today.AddDays(5).AddHours(14), days: 2);

        await FeedAsync(new ReservationChangedEvent(1, 1, room, ReservationEditRules.KindDates,
            Today.AddDays(2), Today.AddDays(4), Today.AddDays(5), Today.AddDays(7), "e-1"));

        var row = (await RowsAsync()).Should().ContainSingle().Subject;
        (row.DateFrom, row.DateTo).Should().Be((Day(2), Day(6)));
    }

    [Fact]
    public async Task DoiLoaiPhong_GhiMoiLoaiDangSuDung_DoiDoiTac_KhongGhi()
    {
        TurnOn();
        var other = _rig.Base.SeedRoomType(1, "VIP", "Phòng VIP");
        var (_, room) = _rig.SeedBooking("BK-2026-00034", days: 1);

        await FeedAsync(new ReservationChangedEvent(1, 1, room, ReservationEditRules.KindPartner, Today, Today.AddDays(1), Today, Today.AddDays(1), "e-2"));
        (await RowsAsync()).Should().BeEmpty("đổi đối tác không đổi số phòng trống");

        await FeedAsync(new ReservationChangedEvent(1, 1, room, ReservationEditRules.KindRoomType, Today, Today.AddDays(1), Today, Today.AddDays(1), "e-3"));
        (await RowsAsync()).Select(x => x.RoomTypeId).Should().BeEquivalentTo([_rig.Type, other], "sự kiện không mang loại cũ (BR-M16-061)");
    }

    [Fact]
    public async Task ChuyenPhong_CungLoaiKhongGhi_KhacLoaiGhiCaHaiLoai()
    {
        TurnOn();
        var other = _rig.Base.SeedRoomType(1, "VIP", "Phòng VIP");
        var (_, room) = _rig.SeedBooking("BK-2026-00035", roomId: _rig.Room101, checkIn: Today.AddHours(14), days: 3);

        await FeedAsync(new ReservationRoomMovedEvent(1, 1, room, _rig.Room101, _rig.Room102, _rig.Type, _rig.Type, Today));
        (await RowsAsync()).Should().BeEmpty();

        await FeedAsync(new ReservationRoomMovedEvent(1, 1, room, _rig.Room101, _rig.Room102, _rig.Type, other, Today));
        var rows = await RowsAsync();
        rows.Select(x => x.RoomTypeId).Should().BeEquivalentTo([_rig.Type, other]);
        rows.Should().OnlyContain(x => x.DateFrom == Day() && x.DateTo == Day(2));
    }

    [Fact]
    public async Task KhoaPhong_CoNgayCuoiThiToiNgayDo_KhongCoHoacQuaHanThiToiHetCuaSo()
    {
        TurnOn();
        var end = Day(ChannelChangeRules.WindowDays - 1);

        await FeedAsync(
            new RoomBlockChangedEvent(1, 1, _rig.Room101, default, Today.AddDays(1), Today.AddDays(2), null, "sửa ngắn", RoomBlockChangedEvent.Added),
            new RoomBlockChangedEvent(1, 2, _rig.Room101, default, Today.AddDays(3), null, null, "sửa dài", RoomBlockChangedEvent.Added),
            new RoomBlockChangedEvent(1, 3, _rig.Room101, default, Today.AddDays(-9), Today.AddDays(-5), Today, "đóng khoá quá hạn", RoomBlockChangedEvent.Closed));

        var rows = await RowsAsync();
        rows.Should().OnlyContain(x => x.RoomTypeId == _rig.Type && x.SourceEventCode == "EV-21");
        rows.Select(x => (x.DateFrom, x.DateTo)).Should().Equal((Day(1), Day(2)), (Day(3), end), (Day(), end));
    }

    [Fact]
    public async Task GiaHanKhoa_GhiToiHetCuaSo_ViKhoaCuQuaHanDangChiemMoiDemVeSau()
    {
        TurnOn();

        // Khoá cũ quá hạn chiếm mọi đêm; gia hạn tới Day(3) ⇒ từ Day(4) phòng trống lại, hàng đợi phải phủ cả các đêm đó.
        await FeedAsync(new RoomBlockChangedEvent(1, 5, _rig.Room101, default, Today, Today.AddDays(3), null, "gia hạn", RoomBlockChangedEvent.Extended, PreviousBlockId: 4));

        (await RowsAsync()).Select(x => (x.DateFrom, x.DateTo)).Should().Equal((Day(), Day(ChannelChangeRules.WindowDays - 1)));
    }

    [Fact]
    public async Task DoiLoaiCuaPhong_GhiCaLoaiCuVaMoi_TuNgayHeThongToiHetCuaSo()
    {
        TurnOn();
        var other = _rig.Base.SeedRoomType(1, "VIP", "Phòng VIP");

        await FeedAsync(new RoomChangedEvent(1, _rig.Room101, other, _rig.Type, RoomChangedEvent.RoomTypeChanged, null, null));

        var rows = await RowsAsync();
        rows.Select(x => x.RoomTypeId).Should().BeEquivalentTo([_rig.Type, other]);
        rows.Should().OnlyContain(x => x.DateFrom == Day() && x.DateTo == Day(ChannelChangeRules.WindowDays - 1) && x.SourceEventCode == "EV-31");
    }

    [Fact]
    public void LuatDem_TraCungNgayLaMotDem_NgoaiCuaSoBiCat()
    {
        ChannelChangeRules.Nights(Today.AddHours(9), Today.AddHours(20)).Should().Be((Day(), Day()));
        ChannelChangeRules.Clip(Day(-3), Day(-1), Day()).Should().BeNull();
        ChannelChangeRules.Clip(Day(-3), DateOnly.MaxValue, Day()).Should().Be((Day(), Day(ChannelChangeRules.WindowDays - 1)));
    }

    [Fact]
    public void DangKyDuChinSuKien_TheoVaiTroOperational_VaDuPhuThuoc()
    {
        var module = new ServiceCollection().AddPmsModule();
        Type[] events =
        [
            typeof(ReservationCreatedEvent), typeof(ReservationChangedEvent), typeof(ReservationRoomCancelledEvent), typeof(ReservationRoomCancelUndoneEvent), typeof(ReservationRoomCheckedOutEvent),
            typeof(ReservationRoomCheckOutUndoneEvent), typeof(ReservationRoomMovedEvent), typeof(RoomBlockChangedEvent), typeof(RoomChangedEvent),
        ];
        var registered = module.Select(d => d.ImplementationInstance).OfType<RoleServiceRegistration>()
            .Where(r => r.ImplementationType == typeof(ChannelChangeEventHandler)).ToList();

        registered.Should().OnlyContain(r => r.Role == RepositoryRole.Operational, "dùng chung DbContext / giao dịch của nơi phát");
        registered.Select(r => r.ServiceType).Should().BeEquivalentTo(events.Select(e => typeof(IEventHandler<>).MakeGenericType(e)));
        typeof(ChannelChangeEventHandler).GetInterfaces().Should().HaveCount(events.Length, "thêm interface mà quên đăng ký thì sự kiện rơi im lặng");
        foreach (var dependency in typeof(ChannelChangeEventHandler).GetConstructors().Single().GetParameters())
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
