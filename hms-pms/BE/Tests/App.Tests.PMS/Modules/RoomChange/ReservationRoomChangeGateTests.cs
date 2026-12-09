using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Reservation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Persistence;
using Rig = App.Tests.PMS.Modules.Reservation.ReservationRig;

namespace App.Tests.PMS.Modules.RoomChange;

/// <summary>
/// Bản THẬT của GATE-08 <see cref="ReservationRoomChangeGate"/> (R-06-03-18, dev 2026-12-09 «toàn vẹn danh mục»): Checkin ⇒ Chặn; Booked trùng khoảng xét ⇒ Cảnh báo gộp theo đơn; khoá phòng tính theo khoảng ngày khoá;
/// ngày theo NGÀY HỆ THỐNG của khách sạn (không đồng hồ máy); chỉ đọc dữ liệu của khách sạn đang mở; chưa có ngày hệ thống ⇒ ném lỗi (dịch vụ coi là Chặn). Dựng trên <see cref="ReservationRig"/> (ngày hệ thống 21/11/2026, phòng 101 / 102 của khách sạn 1, phòng 201 của khách sạn 2).
/// </summary>
public sealed class ReservationRoomChangeGateTests : IDisposable
{
    private static readonly DateTime D = Rig.Today;   // 2026-11-21 (ngày hệ thống khách sạn 1)

    private readonly Rig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    /// <inheritdoc />
    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    private ReservationRoomChangeGate GateOf(ReservationRequest request)
        => new(
            new ReservationRoomRepository(request.Db, _cache, request.Hotel),
            new ReservationRepository(request.Db, _cache, request.Hotel),
            new RoomRepository(request.Db, _cache, request.Hotel),
            new TimeSystemRepository(request.Db, _cache, request.Hotel));

    private ReservationRoomChangeGate Gate(int departmentId = Rig.Dept1) => GateOf(_rig.Request(departmentId));

    /// <summary>Gieo phòng-đơn thứ hai (hoặc thứ n) vào MỘT đơn đã có.</summary>
    private int AddStay(int reservationId, int roomId, DateTime checkIn, DateTime checkOut, int status = 1, int rental = 0, int hotelId = 1)
        => _rig.Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", _rig.Type), ("RoomId", roomId), ("Status", status), ("RentalType", rental),
            ("CheckInTime", Rig.Text(checkIn)), ("CheckOutTime", Rig.Text(checkOut)), ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    /// <summary>Gieo đơn có phòng-đơn ĐANG Ở (Checkin) trên phòng; ngày trả = ngày nhận + <paramref name="days"/>.</summary>
    private (int Reservation, int Stay) SeedCheckin(string reference, int roomId, DateTime checkIn, int days, int hotelId = 1)
    {
        var (reservation, stay) = _rig.SeedBooking(reference, roomId, hotelId: hotelId, checkIn: checkIn, days: days);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3 WHERE Id = {stay}");
        return (reservation, stay);
    }

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);

    // ───────────────────────── Đổi loại phòng / ngừng sử dụng ─────────────────────────

    [Theory]
    [InlineData(ERoomChangeKind.ChangeRoomType)]
    [InlineData(ERoomChangeKind.Deactivate)]
    public async Task CheckAsync_PhongDangCheckin_Chan_NeuMaPhongVaMaDatPhong(ERoomChangeKind kind)
    {
        SeedCheckin("BK-C1", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);

        var result = await Gate().CheckAsync([_rig.Room101, _rig.Room102], kind);

        var blocked = result.For(_rig.Room101);
        (blocked.Verdict, blocked.Message).Should().Be((ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-C1)"));
        result.For(_rig.Room102).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng không có phòng-đơn nào ⇒ Hợp lệ");
    }

    [Fact]
    public async Task CheckAsync_PhongDonCheckoutSom_KhongConLaCheckin_KhongChan()
    {
        var (_, stay) = SeedCheckin("BK-OUT", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE Id = {stay}");   // đã Check-out rời sớm

        (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Valid);
    }

    [Fact]
    public async Task CheckAsync_BookedTuNgayHeThong_CanhBao_GopMotDongMoiDon()
    {
        var (reservation, _) = _rig.SeedBooking("BK-M", _rig.Room102, checkIn: D.AddDays(1).AddHours(14), days: 2);   // 22/11 → 24/11
        AddStay(reservation, _rig.Room102, D.AddDays(4).AddHours(14), D.AddDays(6).AddHours(12));                       // 25/11 → 27/11, CÙNG đơn, cùng phòng
        _rig.SeedBooking("BK-Z", _rig.Room102, checkIn: D.AddDays(10).AddHours(14), days: 1);                           // đơn khác, xa hơn (vô hạn về sau ⇒ vẫn trùng)

        var item = (await Gate().CheckAsync([_rig.Room102], ERoomChangeKind.ChangeRoomType)).For(_rig.Room102);

        item.Verdict.Should().Be(ERoomGateVerdict.Warning);
        item.Message.Should().Be(
            $"Phòng 102 có đơn BK-M từ {Day(D.AddDays(1))} đến {Day(D.AddDays(6))} trùng khoảng xét; Phòng 102 có đơn BK-Z từ {Day(D.AddDays(10))} đến {Day(D.AddDays(11))} trùng khoảng xét",
            "hai phòng-đơn của CÙNG đơn BK-M trên cùng phòng gộp MỘT dòng (ngày nhận nhỏ nhất → ngày trả lớn nhất)");
    }

    [Fact]
    public async Task CheckAsync_BookedKetThucTruocHoacDungNgayHeThong_BoQua()
    {
        _rig.SeedBooking("BK-OLD", _rig.Room101, checkIn: D.AddDays(-3).AddHours(14), days: 3);   // trả đúng ngày hệ thống ⇒ không còn «ngày trả sau ngày hệ thống»
        _rig.SeedBooking("BK-OLDER", _rig.Room101, checkIn: D.AddDays(-9).AddHours(14), days: 2);

        (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Valid);
    }

    [Fact]
    public async Task CheckAsync_PhongDonThueGio_ChiemDungNgayNhan()
    {
        var (_, stay) = _rig.SeedBooking("BK-H", _rig.Room101, checkIn: D.AddDays(2).AddHours(9), days: 1);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RentalType = 1, CheckOutTime = '{Rig.Text(D.AddDays(2).AddHours(12))}' WHERE Id = {stay}");

        var item = (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101);

        (item.Verdict, item.Message).Should().Be((ERoomGateVerdict.Warning, $"Phòng 101 có đơn BK-H từ {Day(D.AddDays(2))} đến {Day(D.AddDays(2))} trùng khoảng xét"));
    }

    [Fact]
    public async Task CheckAsync_NgayTheoNgayHeThongCuaKhachSan_KhongTheoDongHoMay()
    {
        // Ngày hệ thống 21/11/2026 (quá khứ so với đồng hồ máy): đơn 20/11 → 22/11 còn «ngày trả sau ngày hệ thống» ⇒ Cảnh báo. Nếu cổng dùng đồng hồ máy thì đơn này đã trôi qua ⇒ Hợp lệ.
        _rig.SeedBooking("BK-CLK", _rig.Room101, checkIn: D.AddDays(-1).AddHours(14), days: 2);
        (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Warning);

        // Dời ngày hệ thống sang 23/11: cùng đơn đó trả 21/11 ⇒ không còn xét.
        _rig.Base.Execute($"UPDATE \"TimeSystem\" SET Date = '{Rig.Text(D.AddDays(2))}' WHERE HotelId = 1");
        (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Valid);
    }

    [Fact]
    public async Task CheckAsync_KhachSanChuaCoNgayHeThong_NemLoi_DeDichVuCoiLaChan()
    {
        var gate = Gate(Rig.Dept2);   // khách sạn 2 chưa có dòng TimeSystem

        var act = async () => await gate.CheckAsync([_rig.OtherRoom], ERoomChangeKind.Deactivate);

        await act.Should().ThrowAsync<InvalidOperationException>("không có ngày hệ thống ⇒ không kiểm tra được ⇒ dịch vụ coi MỌI phòng là Chặn «Không kiểm tra được phòng này; hãy thử lại»");
    }

    [Fact]
    public async Task CheckAsync_ChiDocDuLieuKhachSanDangMo_PhongDonVaPhongCuaKhachSanKhacKhongVaoKetQua()
    {
        _rig.Base.SeedRaw("TimeSystem", ("HotelId", 2), ("Date", Rig.Text(D.AddDays(30))));   // khách sạn 2 có ngày hệ thống RIÊNG
        SeedCheckin("BK-H2", _rig.OtherRoom, D.AddDays(-1).AddHours(14), days: 3, hotelId: 2);   // đang ở, khách sạn 2
        // Dữ liệu LỆCH: phòng-đơn của khách sạn 2 trỏ vào phòng 101 của khách sạn 1 — KHÔNG được tính cho khách sạn 1.
        var (stray, _) = _rig.SeedBooking("BK-STRAY", null, hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2, checkIn: D.AddHours(14), days: 2);
        AddStay(stray, _rig.Room101, D.AddHours(14), D.AddDays(2).AddHours(12), status: 3, hotelId: 2);

        var hotel1 = await Gate().CheckAsync([_rig.Room101, _rig.OtherRoom], ERoomChangeKind.Deactivate);
        hotel1.For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng-đơn khách sạn 2 không ảnh hưởng khách sạn 1");
        hotel1.For(_rig.OtherRoom).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng của khách sạn khác không thuộc phạm vi ⇒ không có mục nào");
        hotel1.Items.Should().BeEmpty();

        var hotel2 = await Gate(Rig.Dept2).CheckAsync([_rig.OtherRoom], ERoomChangeKind.Deactivate);
        (hotel2.For(_rig.OtherRoom).Verdict, hotel2.For(_rig.OtherRoom).Message).Should().Be((ERoomGateVerdict.Blocked, "Phòng 201 đang có khách (đơn BK-H2)"));
    }

    [Fact]
    public async Task CheckAsync_TapPhongRong_HopLe_KhongDocGi()
    {
        (await Gate().CheckAsync([], ERoomChangeKind.Deactivate)).Items.Should().BeEmpty();
    }

    // ───────────────────────── Khoá phòng ─────────────────────────

    [Fact]
    public async Task CheckBlockAsync_CheckinMaKhoaBatDauTruocNgayTra_Chan()
    {
        SeedCheckin("BK-C2", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);   // trả 23/11

        var item = (await Gate().CheckBlockAsync([_rig.Room101], D.AddDays(1), D.AddDays(5))).For(_rig.Room101);   // khoá từ 22/11, trước ngày trả

        (item.Verdict, item.Message).Should().Be((ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-C2)"));
    }

    [Fact]
    public async Task CheckBlockAsync_CheckinMaKhoaBatDauTuNgayTra_CanhBaoNeuNgayTra()
    {
        SeedCheckin("BK-C3", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);   // trả 23/11

        var item = (await Gate().CheckBlockAsync([_rig.Room101], D.AddDays(2), D.AddDays(5))).For(_rig.Room101);   // khoá từ đúng ngày trả

        item.Verdict.Should().Be(ERoomGateVerdict.Warning);
        item.Orders.Should().ContainSingle().Which.Should().Be(new RoomBlockOrderWarning("BK-C3", D.AddDays(-1), D.AddDays(2), $"Phòng 101 đang có khách, dự kiến trả ngày {Day(D.AddDays(2))} (đơn BK-C3)"));
    }

    [Fact]
    public async Task CheckBlockAsync_CheckinQuaHanTra_KhoaBatDauHomNay_CanhBaoKhongChan()
    {
        SeedCheckin("BK-LATE", _rig.Room101, D.AddDays(-4).AddHours(14), days: 2);   // dự kiến trả 19/11 — đã quá hạn, khách vẫn ở

        var item = (await Gate().CheckBlockAsync([_rig.Room101], D, D.AddDays(2))).For(_rig.Room101);

        item.Verdict.Should().Be(ERoomGateVerdict.Warning, "ngày trả là ngày của giờ trả dự kiến, kể cả khi quá hạn (R-06-03-18 mục 3): khoá bắt đầu từ ngày trả trở đi ⇒ Cảnh báo");
        item.Orders!.Single().Message.Should().Be($"Phòng 101 đang có khách, dự kiến trả ngày {Day(D.AddDays(-2))} (đơn BK-LATE)");
    }

    [Fact]
    public async Task CheckBlockAsync_BookedTrungKhoangKhoa_CanhBaoMoiDonMotDong_NuaMoCuoiKhoangLaNgayCuoiCongMotNgay()
    {
        _rig.SeedBooking("BK-B1", _rig.Room102, checkIn: D.AddDays(3).AddHours(14), days: 2);   // 24/11 → 26/11
        var (reservation, _) = _rig.SeedBooking("BK-B2", _rig.Room102, checkIn: D.AddDays(4).AddHours(14), days: 1);   // 25/11 → 26/11
        AddStay(reservation, _rig.Room102, D.AddDays(8).AddHours(14), D.AddDays(9).AddHours(12));   // CÙNG đơn BK-B2: 29/11 → 30/11

        // Khoá 24/11 → ngày cuối dự kiến 25/11 (tính cả ngày 25 ⇒ nửa mở tới 26/11): trùng BK-B1 (24/11) và BK-B2 (25/11); phòng-đơn 29/11 của BK-B2 ngoài khoảng nhưng cùng đơn ⇒ KHÔNG gộp ngoài khoảng.
        var item = (await Gate().CheckBlockAsync([_rig.Room102], D.AddDays(3), D.AddDays(4))).For(_rig.Room102);

        item.Verdict.Should().Be(ERoomGateVerdict.Warning);
        item.Orders!.Select(o => (o.ReservationCode, o.FromDate, o.ToDate)).Should().Equal(
            ("BK-B1", D.AddDays(3), D.AddDays(5)),
            ("BK-B2", D.AddDays(4), D.AddDays(5)));
        item.Orders![0].Message.Should().Be($"Phòng 102 có đơn BK-B1 từ {Day(D.AddDays(3))} đến {Day(D.AddDays(5))} trùng khoảng xét");
    }

    [Fact]
    public async Task CheckBlockAsync_BookedNamNgoaiKhoangKhoa_HopLe()
    {
        _rig.SeedBooking("BK-FAR", _rig.Room102, checkIn: D.AddDays(3).AddHours(14), days: 2);   // 24/11 → 26/11

        var before = (await Gate().CheckBlockAsync([_rig.Room102], D, D.AddDays(2))).For(_rig.Room102);   // 21/11 → 23/11 (nửa mở tới 24/11): phòng-đơn bắt đầu 24/11 ⇒ KHÔNG giao
        var after = (await Gate().CheckBlockAsync([_rig.Room102], D.AddDays(5), D.AddDays(7))).For(_rig.Room102);   // từ 26/11: phòng-đơn trả 26/11 ⇒ KHÔNG giao

        before.Verdict.Should().Be(ERoomGateVerdict.Valid);
        after.Verdict.Should().Be(ERoomGateVerdict.Valid);
    }

    [Fact]
    public async Task CheckBlockAsync_KhoaDaiHanKhongNgayCuoi_VoHanVeSau()
    {
        _rig.SeedBooking("BK-LONG", _rig.Room102, checkIn: D.AddDays(60).AddHours(14), days: 2);

        var item = (await Gate().CheckBlockAsync([_rig.Room102], D, null)).For(_rig.Room102);

        item.Verdict.Should().Be(ERoomGateVerdict.Warning);
        item.Orders.Should().ContainSingle().Which.ReservationCode.Should().Be("BK-LONG");
    }

    [Fact]
    public async Task CheckBlockAsync_CoCaCheckinChanVaBooked_ChanThangVaChiNeuDongChan()
    {
        SeedCheckin("BK-IN", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);   // trả 23/11
        _rig.SeedBooking("BK-NEXT", _rig.Room101, checkIn: D.AddDays(3).AddHours(14), days: 2);

        var item = (await Gate().CheckBlockAsync([_rig.Room101], D, D.AddDays(10))).For(_rig.Room101);

        (item.Verdict, item.Message).Should().Be((ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-IN)"));
        item.Orders.Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task CheckBlockAsync_NhieuPhong_MotKetQuaGopTheoTungPhong_VaChiDocKhachSanDangMo()
    {
        SeedCheckin("BK-1", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        _rig.SeedBooking("BK-2", _rig.Room102, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.Base.SeedRaw("TimeSystem", ("HotelId", 2), ("Date", Rig.Text(D)));
        SeedCheckin("BK-OTHER", _rig.OtherRoom, D.AddDays(-1).AddHours(14), days: 3, hotelId: 2);

        var result = await Gate().CheckBlockAsync([_rig.Room101, _rig.Room102, _rig.OtherRoom], D.AddDays(1), D.AddDays(3));

        result.For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Blocked);
        result.For(_rig.Room102).Verdict.Should().Be(ERoomGateVerdict.Warning);
        result.For(_rig.OtherRoom).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng của khách sạn khác không thuộc phạm vi của yêu cầu");
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task CheckBlockAsync_KhachSanChuaCoNgayHeThong_NemLoi()
    {
        var act = async () => await Gate(Rig.Dept2).CheckBlockAsync([_rig.OtherRoom], D, D.AddDays(1));

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // ───────────────────────── Đăng ký DI ─────────────────────────

    [Fact]
    public async Task DangKyModule_GateThatThayBanChoQua_DungDuocQuaDI_VaChanPhongDangCoKhach()
    {
        SeedCheckin("BK-DI", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        var request = _rig.Request(Rig.Dept1);
        var services = new ServiceCollection().AddPmsModule();

        var registrations = services.Where(x => x.ServiceType == typeof(IRoomChangeGate)).ToList();
        registrations.Should().ContainSingle("đăng ký DUY NHẤT — không còn bản «cho qua» làm mặc định").Which.ImplementationType.Should().Be(typeof(ReservationRoomChangeGate));
        registrations.Single().Lifetime.Should().Be(ServiceLifetime.Scoped);

        services.AddLogging();
        services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        services.AddScoped<DbContext>(_ => request.Db);
        services.AddScoped<IHotelContext>(_ => request.Hotel);
        services.AddSingleton<IMapper>(PTCoreMapping.CreateMapper(new PmsMappingProfile()));
        services.AddSingleton(new Mock<ICurrentUserService>().Object);
        services.AddSingleton<IUserMappingService>(new NoOpUserMappingService());
        services.AddSingleton(new Mock<IUserRepository>().Object);
        services.AddSingleton(new Mock<IUserRoleDepartmentRepository>().Object);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var gate = scope.ServiceProvider.GetRequiredService<IRoomChangeGate>();

        gate.Should().BeOfType<ReservationRoomChangeGate>();
        var item = (await gate.CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101);
        (item.Verdict, item.Message).Should().Be((ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-DI)"));
    }
}
