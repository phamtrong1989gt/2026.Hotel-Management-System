using System.Diagnostics;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Xunit.Abstractions;
using D = App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// ĐỔI 2026-12-04 theo dev (Reservation decisions #104 — «khách A trả muộn 15:00 ngày X, khách B muốn nhận sớm ngày X lúc 10:00 thì phòng đó chưa trả ⇒ 10 phòng chỉ còn 9»): Tồn theo
/// KHOẢNG THỜI GIAN (<see cref="ReservationStockTimeline"/>). (1) Mọi đơn đúng giờ chuẩn + đệm &lt; (giờ nhận chuẩn − giờ trả chuẩn) ⇒ Y HỆT Tồn theo đêm (<see cref="ReservationStockMath.Nightly"/>,
/// đã chứng minh = hàm cũ) — đối chiếu ngẫu nhiên cả Tồn khoảng, Tồn từng đêm và kiểm nhu cầu; (2) ví dụ của dev; (3) Checkin quá hạn giữ tới hết ngày hệ thống; (4) hành vi qua dịch vụ
/// (GetAvailability, HET_PHONG Tạo đơn, Sửa phòng-đơn trả muộn); (5) đo thời gian.
/// </summary>
public sealed class ReservationStockTimelineTests : IDisposable
{
    private static readonly DateTime Base = new(2026, 2, 1);
    private readonly ITestOutputHelper _output;
    private readonly ReservationRig _rig = new();

    public ReservationStockTimelineTests(ITestOutputHelper output) => _output = output;

    // ─────────── Sinh dữ liệu ĐÚNG GIỜ CHUẨN ───────────

    private sealed record Case(List<D.RoomType> Types, List<D.Room> Rooms, List<D.RoomBlock> Blocks, List<ReservationRoom> All, DateTime SystemDate, ReservationStockSettings Settings)
    {
        /// <summary>Giờ nghiệp vụ hiện tại (ngày hệ thống + giờ — decisions #107 mục 1); mặc định 00:00 ngày hệ thống.</summary>
        public DateTime BusinessNow { get; init; } = SystemDate;
    }

    private static Case Standard(int seed, bool overdue)
    {
        var rnd = new Random(seed);
        var stdIn = new TimeOnly(13 + rnd.Next(0, 3), rnd.Next(2) * 30);   // 13:00 … 15:30
        var stdOut = new TimeOnly(10 + rnd.Next(0, 3), rnd.Next(2) * 30);  // 10:00 … 12:30
        var gap = (int)(stdIn.ToTimeSpan() - stdOut.ToTimeSpan()).TotalMinutes;
        var settings = new ReservationStockSettings(stdIn, stdOut, rnd.Next(0, gap));   // đệm < giờ nhận − giờ trả
        var typeCount = rnd.Next(1, 5);
        var types = Enumerable.Range(1, typeCount).Select(i => new D.RoomType { Id = i, Name = "Loại " + i, Order = rnd.Next(0, 3), GuestNumber = 2, Status = true }).ToList();
        var rooms = Enumerable.Range(1, rnd.Next(0, 20)).Select(i => new D.Room { Id = 100 + i, RoomTypeId = rnd.Next(1, typeCount + 2), Status = true }).ToList();
        var blocks = Enumerable.Range(1, rnd.Next(0, 10)).Select(i =>
        {
            var start = Base.AddDays(rnd.Next(-8, 20));
            return new D.RoomBlock
            {
                Id = i, RoomId = 100 + rnd.Next(1, rooms.Count + 2), StartDate = start,
                PlannedEndDate = rnd.Next(3) == 0 ? null : start.AddDays(rnd.Next(-2, 9)),
                ActualEndDate = rnd.Next(4) == 0 ? start.AddDays(rnd.Next(-1, 6)) : null,
            };
        }).ToList();
        var systemDate = Base.AddDays(rnd.Next(-3, 10));
        var statuses = new[] { EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin, EReservationRoomStatus.Cancel, EReservationRoomStatus.Checkout };
        var all = Enumerable.Range(1, rnd.Next(0, 50)).Select(i =>
        {
            var a = Base.AddDays(rnd.Next(-10, 25));
            var b = a.AddDays(rnd.Next(1, 8));
            var status = statuses[rnd.Next(statuses.Length)];
            if (status == EReservationRoomStatus.Checkin && b <= systemDate && !overdue)
                status = EReservationRoomStatus.Booked;   // ca (A): không có Checkin quá hạn
            return new ReservationRoom
            {
                Id = i, RoomTypeId = rnd.Next(1, typeCount + 2), RoomId = rnd.Next(3) == 0 ? null : 100 + rnd.Next(1, rooms.Count + 2), Status = status,
                RentalType = rnd.Next(6) == 0 ? ERentalType.Hour : ERentalType.Day,
                CheckInTime = a + stdIn.ToTimeSpan(), CheckOutTime = b + stdOut.ToTimeSpan(),
            };
        }).ToList();
        // #107 mục 1: giờ nghiệp vụ ngẫu nhiên trong ngày hệ thống (rút SAU mọi giá trị cũ của hạt giống) ⇒ «trả hôm nay» khi quá hạn, khi chưa — đối chiếu vẫn phải Y HỆT.
        return new Case(types, rooms, blocks, all, systemDate, settings) { BusinessNow = systemDate.AddMinutes(rnd.Next(0, 24 * 60)) };
    }

    /// <summary>Tồn theo ĐÊM của khoảng [d0, d1) như GetByRoomTypeAsync (min theo đêm, đêm sớm nhất khi bằng) + từng đêm.</summary>
    private static List<ReservationAvailabilityDTO> ByNight(Case c, DateTime d0, DateTime d1)
    {
        var rows = ReservationStockMath.Nightly(c.Types, c.Rooms, c.Blocks, ReservationStockMathTests.QueryFilter(c.All, d0, d1, c.BusinessNow), d0, d1, c.BusinessNow);
        return [.. rows.GroupBy(x => x.RoomTypeId).Select(g =>
        {
            var worst = g.OrderBy(x => x.Available).First();
            return new ReservationAvailabilityDTO
            {
                RoomTypeId = worst.RoomTypeId, RoomTypeName = worst.RoomTypeName, GuestNumber = worst.GuestNumber, TotalRooms = worst.TotalRooms, HeldRooms = worst.HeldRooms, Available = worst.Available,
                Nights = [.. g.OrderBy(x => x.Night).Select(x => new ReservationStockNightDTO { Night = x.Night, TotalRooms = x.TotalRooms, Available = x.Available })],
            };
        })];
    }

    private static void ShouldMatchNightly(Case c, DateTime d0, DateTime d1, string because)
    {
        var expected = ByNight(c, d0, d1);
        var actual = ReservationStockTimeline.ByWindow(c.Types, c.Rooms, c.Blocks, c.All, d0 + c.Settings.StdIn.ToTimeSpan(), d1 + c.Settings.StdOut.ToTimeSpan(), c.BusinessNow, c.Settings);
        actual.Should().BeEquivalentTo(expected, o => o.WithStrictOrdering(), because);
    }

    [Fact]
    public void DungGioChuan_YHetTheoDem_KhongCheckinQuaHan_500Ca()
    {
        for (var seed = 1; seed <= 500; seed++)
        {
            var c = Standard(seed, overdue: false);
            var rnd = new Random(seed * 7);
            var d0 = Base.AddDays(rnd.Next(-5, 15));
            ShouldMatchNightly(c, d0, d0.AddDays(rnd.Next(1, 20)), $"hạt giống {seed}");
        }
    }

    [Fact]
    public void DungGioChuan_YHetTheoDem_CoCheckinQuaHan_KhoangTuNgayHeThong_300Ca()
    {
        for (var seed = 2001; seed <= 2300; seed++)
        {
            var c = Standard(seed, overdue: true);
            var rnd = new Random(seed * 7);
            var d0 = c.SystemDate.AddDays(rnd.Next(0, 6));   // đơn mới không trước ngày hệ thống
            ShouldMatchNightly(c, d0, d0.AddDays(rnd.Next(1, 15)), $"hạt giống {seed}");
        }
    }

    [Fact]
    public void KiemNhuCau_DungGioChuan_YHetSoTungDem_400Ca()
    {
        for (var seed = 3001; seed <= 3400; seed++)
        {
            var c = Standard(seed, overdue: true);
            var rnd = new Random(seed * 11);
            var type = c.Types[rnd.Next(c.Types.Count)];
            var lines = Enumerable.Range(0, rnd.Next(1, 4)).Select(_ =>
            {
                var a = c.SystemDate.AddDays(rnd.Next(0, 8));
                return (From: a, To: a.AddDays(rnd.Next(1, 6)), Count: rnd.Next(1, 4));
            }).ToList();

            // Theo đêm (luật #95 cũ): nhu cầu cộng dồn mỗi đêm so phòng trống của đêm đó.
            var lo = lines.Min(x => x.From);
            var hi = lines.Max(x => x.To);
            var free = ReservationStockMath.Nightly([type], c.Rooms, c.Blocks, ReservationStockMathTests.QueryFilter(c.All, lo, hi, c.BusinessNow), lo, hi, c.BusinessNow)
                .ToDictionary(x => x.Night, x => x.Available);
            var nights = lines.SelectMany(x => Enumerable.Range(0, (x.To - x.From).Days).Select(i => x.From.AddDays(i))).Distinct().Order().ToList();
            int Need(DateTime n) => lines.Where(x => x.From <= n && n < x.To).Sum(x => x.Count);
            var expectShort = nights.Any(n => Need(n) > free[n]);
            var expectFree = nights.Min(n => free[n]);

            var spans = lines.Select(x => new ReservationStockSpan(x.From + c.Settings.StdIn.ToTimeSpan(), x.To + c.Settings.StdOut.ToTimeSpan() + c.Settings.Buffer, x.Count)).ToList();
            var actual = ReservationStockTimeline.Demand(type, c.Rooms, c.Blocks, c.All, spans, c.BusinessNow, c.Settings);
            (actual.Short, actual.Available, actual.Requested).Should().Be((expectShort, expectFree, nights.Max(Need)), $"hạt giống {seed}");
        }
    }

    // ─────────── Ví dụ của dev ───────────

    private static (List<D.RoomType> Types, List<D.Room> Rooms) TenRooms()
        => ([new D.RoomType { Id = 1, Name = "Std", GuestNumber = 2, Status = true }], [.. Enumerable.Range(1, 10).Select(i => new D.Room { Id = 100 + i, RoomTypeId = 1, Status = true })]);

    [Theory]
    [InlineData(10, 0, 9)]    // B nhận sớm 10:00 ngày X — phòng của A chưa trả (15:00)
    [InlineData(16, 0, 10)]   // B nhận 16:00, đệm 60' ⇒ A trả 15:00 + 60' = 16:00 — vừa kịp
    [InlineData(15, 30, 9)]   // B nhận 15:30 < 16:00 ⇒ chưa dọn xong
    public void ViDuDev_10Phong_ATraMuon15h_BNhanSom(int hour, int minute, int expected)
    {
        var (types, rooms) = TenRooms();
        var x = Base.AddDays(5);   // ngày X (sau ngày hệ thống — A chưa quá hạn)
        var a = new ReservationRoom { Id = 1, RoomTypeId = 1, RoomId = 101, Status = EReservationRoomStatus.Booked, RentalType = ERentalType.Day, CheckInTime = x.AddDays(-2).AddHours(14), CheckOutTime = x.AddHours(15) };
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 60);
        var row = ReservationStockTimeline.ByWindow(types, rooms, [], [a], x.AddHours(hour).AddMinutes(minute), x.AddDays(1).AddHours(12), Base, settings).Single();
        row.Available.Should().Be(expected);
        ReservationStockTimeline.ByWindow(types, rooms, [], [a], x.AddHours(14), x.AddDays(1).AddHours(12), Base, new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 60)).Single().Available
            .Should().Be(9, "trả muộn 15:00 ⇒ đơn nhận 14:00 chuẩn cũng thiếu (theo đêm cũ: đủ 10)");
    }

    [Fact]
    public void CheckinQuaHan_GiuToiHetNgayHeThong_KhongSangSangHomSau()
    {
        var (types, rooms) = TenRooms();
        var sys = Base.AddDays(3);
        var late = new ReservationRoom { Id = 1, RoomTypeId = 1, RoomId = 101, Status = EReservationRoomStatus.Checkin, RentalType = ERentalType.Day, CheckInTime = sys.AddDays(-2).AddHours(14), CheckOutTime = sys.AddHours(12) };
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 30);
        // ĐỔI 2026-12-04 (#107 mục 1): trước truyền ngày hệ thống 00:00 (luật «ngày trả ≤ ngày hệ thống»); nay quá hạn theo GIỜ nghiệp vụ ⇒ ca «quá hạn» chạy lúc 13:00.
        var afternoon = sys.AddHours(13);
        ReservationStockTimeline.HeldSpan(late, afternoon, settings.Buffer).Should().Be((late.CheckInTime, sys.AddDays(1)), "13:00 ở quá hạn ⇒ tới 0:00 sau ngày hệ thống (#102 mục 2)");
        ReservationStockTimeline.ByWindow(types, rooms, [], [late], sys.AddHours(14), sys.AddDays(1).AddHours(12), afternoon, settings).Single().Available.Should().Be(9);
        ReservationStockTimeline.ByWindow(types, rooms, [], [late], sys.AddDays(1).AddHours(10), sys.AddDays(2).AddHours(12), afternoon, settings).Single().Available.Should().Be(10, "sáng hôm sau không giữ");
        late.Status = EReservationRoomStatus.Booked;
        ReservationStockTimeline.HeldSpan(late, afternoon, settings.Buffer).Should().Be((late.CheckInTime, sys.AddHours(12).AddMinutes(30)), "Booked không gia hạn tới cuối ngày");
    }

    [Fact]
    public void CheckinTraHomNay12h_8hChuaQuaHan_ChiemToiGioTraCongDem_13hQuaHan_ToiHetNgay()
    {
        // #107 mục 1: «quá hạn» ⇔ giờ trả dự kiến < giờ nghiệp vụ hiện tại. 08:00 khách còn hạn tới 12:00 ⇒ chiếm [nhận, 12:00 + đệm) như phòng-đơn thường ⇒ đơn nhận 14:00 hôm nay có đủ 10 phòng.
        var (types, rooms) = TenRooms();
        var sys = Base.AddDays(3);
        var stay = new ReservationRoom { Id = 1, RoomTypeId = 1, RoomId = 101, Status = EReservationRoomStatus.Checkin, RentalType = ERentalType.Day, CheckInTime = sys.AddDays(-2).AddHours(14), CheckOutTime = sys.AddHours(12) };
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 30);
        var morning = sys.AddHours(8);
        ReservationStockTimeline.HeldSpan(stay, morning, settings.Buffer).Should().Be((stay.CheckInTime, sys.AddHours(12).AddMinutes(30)));
        ReservationStockTimeline.HeldUntil(stay, morning, settings.Buffer).Should().Be(sys.AddHours(12).AddMinutes(30));
        ReservationStockTimeline.ByWindow(types, rooms, [], [stay], sys.AddHours(14), sys.AddDays(1).AddHours(12), morning, settings).Single().Available.Should().Be(10, "08:00: chưa quá hạn");
        ReservationStockTimeline.HoldsRoom(stay, sys.AddHours(14), sys.AddDays(1).AddHours(12), morning, 30).Should().BeFalse("phòng thật: đơn nhận 14:00 xếp được vào 101");
        ReservationStockTimeline.HoldsRoom(stay, sys.AddHours(12).AddMinutes(10), sys.AddDays(1).AddHours(12), morning, 30).Should().BeTrue("vẫn tôn trọng đệm dọn 30'");
        var afternoon = sys.AddHours(13);
        ReservationStockTimeline.ByWindow(types, rooms, [], [stay], sys.AddHours(14), sys.AddDays(1).AddHours(12), afternoon, settings).Single().Available.Should().Be(9, "13:00 quá hạn");
        ReservationStockTimeline.HoldsRoom(stay, sys.AddHours(14), sys.AddDays(1).AddHours(12), afternoon, 30).Should().BeTrue();
        ReservationStockTimeline.HoldsRoom(stay, sys.AddDays(1).AddHours(10), sys.AddDays(2).AddHours(12), afternoon, 30).Should().BeFalse("chỉ tới hết ngày hệ thống");
    }

    [Fact]
    public void ThueGioQuaGio_GiuPhongThat_KhongVaoTon()
    {
        // #107 mục 4: khách THUÊ GIỜ 11–13h ở 101, 15:00 chưa ra ⇒ PHÒNG THẬT giữ tới hết ngày hệ thống; Tồn vẫn không tính thuê giờ (#95.1).
        var (types, rooms) = TenRooms();
        var sys = Base.AddDays(3);
        var hour = new ReservationRoom { Id = 1, RoomTypeId = 1, RoomId = 101, Status = EReservationRoomStatus.Checkin, RentalType = ERentalType.Hour, CheckInTime = sys.AddHours(11), CheckOutTime = sys.AddHours(13) };
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 0);
        var at15 = sys.AddHours(15);
        ReservationStockTimeline.HoldsRoom(hour, sys.AddHours(16), sys.AddDays(1).AddHours(12), at15, 0).Should().BeTrue("quá giờ ⇒ phòng 101 bận tới hết ngày");
        ReservationStockTimeline.HoldsRoom(hour, sys.AddHours(16), sys.AddDays(1).AddHours(12), sys.AddHours(12), 0).Should().BeFalse("12:00 còn trong giờ thuê ⇒ chỉ chiếm tới 13:00");
        ReservationStockTimeline.HeldSpan(hour, at15, settings.Buffer).Should().BeNull("thuê giờ không vào Tồn");
        ReservationStockTimeline.ByWindow(types, rooms, [], [hour], sys.AddHours(16), sys.AddDays(1).AddHours(12), at15, settings).Single().Available.Should().Be(10);
    }

    [Fact]
    public void TonTungDem_DemDauTuGioNhanThat_DemCuoiToiGioTraThat()
    {
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 15);
        var (bounds, nights) = ReservationStockTimeline.NightBounds(Base.AddHours(10), Base.AddDays(3).AddHours(15), settings);
        bounds.Should().Equal([Base.AddHours(10), Base.AddDays(1).AddHours(14), Base.AddDays(2).AddHours(14), Base.AddDays(3).AddHours(15).AddMinutes(15)]);
        nights.Should().Equal([Base, Base.AddDays(1), Base.AddDays(2)]);
        ReservationStockTimeline.Subtract((Base.AddHours(14), Base.AddDays(2).AddHours(16)), (Base.AddHours(14), Base.AddDays(2).AddHours(12)))
            .Should().Equal([(Base.AddDays(2).AddHours(12), Base.AddDays(2).AddHours(16))], "trả muộn hơn ⇒ chỉ phần thêm");
    }

    // ─────────── Qua dịch vụ (rig: loại «Loai 1» hai phòng 101 / 102, ngày hệ thống 21/11) ───────────

    private void Seed(string reference, int roomId, DateTime checkIn, DateTime checkOut)
    {
        var (_, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: checkIn);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckOutTime = '{ReservationRig.Text(checkOut)}' WHERE Id = {room}");
    }

    [Fact]
    public async Task GetAvailability_TraMuonVaNhanSom_TheoKhoangThoiGian()
    {
        var x = ReservationRig.Today.AddDays(3);
        Seed("BK-2026-00201", _rig.Room101, x.AddDays(-2).AddHours(14), x.AddHours(15));   // A trả muộn 15:00 ngày X
        _rig.Base.Execute("UPDATE \"Hotel\" SET CleaningBufferMinutes = 60 WHERE Id = 1");
        var r = _rig.Request();
        async Task<int> Free(DateTime from) => (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = from, To = x.AddDays(1).AddHours(12) })).Data.Single().Available;

        (await Free(x.AddHours(10))).Should().Be(1, "B nhận 10:00 — phòng của A chưa trả");
        (await Free(x.AddHours(15).AddMinutes(30))).Should().Be(1, "15:30 < 15:00 + đệm 60'");
        (await Free(x.AddHours(16))).Should().Be(2, "16:00 = 15:00 + đệm — đủ");
        (await Free(x)).Should().Be(1, "chỉ ngày (00:00) ⇒ giờ nhận chuẩn 14:00 — vẫn trước 16:00");
    }

    [Fact]
    public async Task TaoDon_NhanSom_KhiHaiPhongChuaTra_HetPhong_NhanSauGioTra_Duoc()
    {
        var x = ReservationRig.Today.AddDays(3);
        Seed("BK-2026-00211", _rig.Room101, x.AddDays(-2).AddHours(14), x.AddHours(15));
        Seed("BK-2026-00212", _rig.Room102, x.AddDays(-2).AddHours(14), x.AddHours(12));
        var early = _rig.Create(rooms: 1, nights: 1, requestId: "tl-1");
        (early.CheckInTime, early.CheckOutTime) = (x.AddHours(10), x.AddDays(1).AddHours(12));
        var before = (_rig.Reservations(), _rig.ReservationRooms());

        var refused = await _rig.Request().Service.CreateReservation(early, true);

        refused.Status.Should().BeFalse("10:00 cả hai phòng còn khách (theo đêm cũ: đêm X trống 2 ⇒ tạo được)");
        refused.Data.ResultCode.Should().Be(ReservationRules.CodeNoRooms);
        refused.Field.Should().Be("Lines[0].Count");
        (_rig.Reservations(), _rig.ReservationRooms()).Should().Be(before);

        var later = _rig.Create(rooms: 1, nights: 1, requestId: "tl-2");
        (later.CheckInTime, later.CheckOutTime) = (x.AddHours(13), x.AddDays(1).AddHours(12));
        var r = _rig.Request();
        var ok = await r.Service.CreateReservation(later, true);
        ok.Status.Should().BeTrue(r.Errors + ok.Message + " — 13:00 phòng 102 đã trả 12:00");
    }

    [Fact]
    public async Task SuaPhongDon_TraMuonHon_ChamDonNhanSauGioChuan_HetPhong()
    {
        var x = ReservationRig.Today.AddDays(2);
        var (_, a) = _rig.SeedBooking("BK-2026-00221", roomId: _rig.Room101, checkIn: x.AddDays(-1).AddHours(14), days: 1);   // A trả X 12:00
        Seed("BK-2026-00222", _rig.Room102, x.AddHours(10), x.AddDays(1).AddHours(12));                                        // B nhận sớm X 10:00
        _rig.SeedBooking("BK-2026-00223", checkIn: x.AddHours(14), days: 1);                                                   // C nhận X 14:00 (chưa xếp)
        var r = _rig.Request();

        var result = await r.Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = a, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = "2026-11-21", CheckInTime = x.AddDays(-1).AddHours(14), CheckOutTime = x.AddHours(15),
            Adults = 1, Childrens = 0, Babies = 0, RequestId = "tl-e1",
        }, true);

        result.Status.Should().BeFalse("A trả 15:00 ⇒ 14:00 ngày X có A + B + C = 3 > 2 phòng (theo đêm cũ: không có đêm mới ⇒ cho qua)");
        result.Data.ResultCode.Should().Be(ReservationRules.CodeNoRooms);
        result.Field.Should().Be(nameof(EditReservationRoomCommand.CheckOutTime));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {a} AND CheckOutTime = '{ReservationRig.Text(x.AddHours(12))}'").Should().Be(1, "không ghi gì");
    }

    // ─────────── Đo thời gian ───────────

    [Fact]
    public void DoThoiGian_500PhongDon_90Dem_10Loai_TheoDem_VaTheoThoiGian()
    {
        var rnd = new Random(424242);
        var types = Enumerable.Range(1, 10).Select(i => new D.RoomType { Id = i, Name = "Loại " + i, GuestNumber = 2, Status = true }).ToList();
        var rooms = Enumerable.Range(1, 200).Select(i => new D.Room { Id = 100 + i, RoomTypeId = (i % 10) + 1, Status = true }).ToList();
        var blocks = Enumerable.Range(1, 40).Select(i => new D.RoomBlock { Id = i, RoomId = 100 + rnd.Next(1, 201), StartDate = Base.AddDays(rnd.Next(0, 80)), PlannedEndDate = Base.AddDays(rnd.Next(80, 95)) }).ToList();
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(12, 0), 60);
        var held = Enumerable.Range(1, 500).Select(i =>
        {
            var a = Base.AddDays(rnd.Next(0, 88));
            return new ReservationRoom
            {
                Id = i, RoomTypeId = rnd.Next(1, 11), RoomId = rnd.Next(3) == 0 ? null : 100 + rnd.Next(1, 201), Status = rnd.Next(2) == 0 ? EReservationRoomStatus.Booked : EReservationRoomStatus.Checkin,
                RentalType = ERentalType.Day, CheckInTime = a.AddHours(14), CheckOutTime = a.AddDays(rnd.Next(1, 8)).AddHours(12),
            };
        }).ToList();
        var sys = Base.AddDays(-1);
        var from = Base;
        var to = Base.AddDays(90);
        var filtered = ReservationStockMathTests.QueryFilter(held, from, to, sys);
        filtered.Should().HaveCount(500);

        var nightly = ByNight(new Case(types, rooms, blocks, held, sys, settings), from, to);
        var timeline = ReservationStockTimeline.ByWindow(types, rooms, blocks, held, from.AddHours(14), to.AddHours(12), sys, settings);
        timeline.Should().BeEquivalentTo(nightly, o => o.WithStrictOrdering(), "đúng giờ chuẩn ⇒ y hệt");

        double Measure(Action run)
        {
            run();
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < 5; i++) run();
            return watch.Elapsed.TotalMilliseconds / 5;
        }

        var oldMs = Measure(() => ReservationStockMathTests.OldNightly(types, rooms, blocks, filtered, from, to, sys));
        var nightMs = Measure(() => ReservationStockMath.Nightly(types, rooms, blocks, filtered, from, to, sys));
        var timeMs = Measure(() => ReservationStockTimeline.ByWindow(types, rooms, blocks, held, from.AddHours(14), to.AddHours(12), sys, settings));
        var demandMs = Measure(() => ReservationStockTimeline.Demand(types[0], rooms, blocks, held, [new ReservationStockSpan(from.AddHours(14), to.AddHours(13), 3)], sys, settings));
        _output.WriteLine($"VW-02 10 loại × 90 đêm, 200 phòng, 40 khoá, 500 phòng-đơn: đếm lồng cũ {oldMs:0.000} ms · cộng dồn theo đêm (#102) {nightMs:0.000} ms · quét theo thời điểm (#104, cả Tồn từng đêm) {timeMs:0.000} ms · kiểm nhu cầu một loại {demandMs:0.000} ms");
    }

    public void Dispose() => _rig.Dispose();
}
