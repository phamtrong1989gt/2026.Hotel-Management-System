using System.Diagnostics;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Xunit.Abstractions;
using D = App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// ĐỔI 2026-12-04 theo dev (Reservation decisions #102 mục 2, 3): VW-02 tính bằng CỘNG DỒN THEO MỐC (<see cref="ReservationStockMath.Nightly"/>) thay đếm lồng «loại × đêm × phòng-đơn»;
/// phòng-đơn ĐANG Ở quá hạn (ngày trả dự kiến ≤ ngày hệ thống) giữ thêm đêm NGÀY HỆ THỐNG (chỉ đêm đó). Chuẩn so sánh = hàm CŨ (chép nguyên <see cref="OldNightly"/>, cộng đúng một mệnh đề quá hạn)
/// trên dữ liệu NGẪU NHIÊN nhiều ca (hạt giống cố định) — kết quả phải Y HỆT. Đo thời gian 500 phòng-đơn × 90 đêm × 10 loại (in ra đầu ra của test).
/// Đột biến (bản sao ngoài git — lessons #3): xem phần «Đột biến» của báo cáo đợt #102.
/// ĐỔI 2026-12-04 theo dev (decisions #107 mục 1): «quá hạn» ⇔ giờ trả dự kiến &lt; GIỜ NGHIỆP VỤ HIỆN TẠI (ngày hệ thống + giờ đồng hồ) — hàm nhận <c>businessNow</c> thay ngày hệ thống;
/// mệnh đề quá hạn của chuẩn so sánh đổi theo (<c>CheckOutTime &lt; businessNow</c>, đêm = ngày của businessNow); dữ liệu ngẫu nhiên thêm GIỜ nghiệp vụ ngẫu nhiên trong ngày hệ thống
/// (rút SAU mọi giá trị cũ của hạt giống — dữ liệu cũ giữ nguyên). Ca tay đổi giờ: «trả hôm nay 12:00» quá hạn lúc 13:00, CHƯA quá hạn lúc 08:00.
/// </summary>
public sealed class ReservationStockMathTests
{
    private static readonly DateTime Base = new(2026, 2, 1);
    private readonly ITestOutputHelper _output;

    public ReservationStockMathTests(ITestOutputHelper output) => _output = output;

    // ─────────── Chuẩn so sánh: hàm cũ (đếm lồng) + mệnh đề quá hạn #102 ───────────

    /// <summary>Lọc như truy vấn của <c>ReservationAvailability.GetNightlyAsync</c> (Booked / Checkin, thuê ngày, chồng khoảng HOẶC Checkin quá hạn khi đêm ngày hệ thống nằm trong khoảng).</summary>
    internal static List<ReservationRoom> QueryFilter(IEnumerable<ReservationRoom> all, DateTime from, DateTime to, DateTime systemDate)
    {
        var fromDay = from.Date;
        var toNext = to.Date.AddDays(1);
        var sysDay = systemDate.Date;
        var sysInRange = sysDay >= fromDay && sysDay < fromDay.AddDays(Math.Max((to.Date - fromDay).Days, 1));
        return all.Where(x => (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin) && x.RentalType != ERentalType.Hour
            && ((x.CheckInTime < toNext && x.CheckOutTime >= fromDay) || (sysInRange && x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < sysDay.AddDays(1)))).ToList();
    }

    /// <summary>Hàm CŨ của GetNightlyAsync (trước 2026-12-04) — giữ làm chuẩn; chỉ thêm mệnh đề «Checkin quá hạn giữ đêm ngày hệ thống» (#102 mục 2), quá hạn theo GIỜ nghiệp vụ (#107 mục 1).</summary>
    internal static List<ReservationNightAvailabilityDTO> OldNightly(List<D.RoomType> types, List<D.Room> rooms, List<D.RoomBlock> allBlocks, List<ReservationRoom> held, DateTime from, DateTime to, DateTime businessNow)
    {
        var systemDate = businessNow.Date;
        var roomIds = rooms.Select(x => x.Id).ToList();
        var blocks = allBlocks.Where(x => roomIds.Contains(x.RoomId)).Where(x => IsEffectiveOver(x, from, to, systemDate)).ToList();
        var roomType = rooms.ToDictionary(x => x.Id, x => x.RoomTypeId);
        var nights = Enumerable.Range(0, Math.Max((to.Date - from.Date).Days, 1)).Select(i => from.Date.AddDays(i)).ToList();
        var result = new List<ReservationNightAvailabilityDTO>();
        foreach (var type in types.OrderBy(x => x.Order).ThenBy(x => x.Name))
            foreach (var night in nights)
            {
                var next = night.AddDays(1);
                var total = rooms.Count(r => r.RoomTypeId == type.Id && !blocks.Any(b => b.RoomId == r.Id && IsEffectiveOver(b, night, next, systemDate)));
                var count = held.Count(h => (h.RoomId is { } id && roomType.TryGetValue(id, out var actual) ? actual : h.RoomTypeId) == type.Id
                    && (HeldCovers(h, night, next) || (h.Status == EReservationRoomStatus.Checkin && h.CheckOutTime < businessNow && night == systemDate)));
                result.Add(new ReservationNightAvailabilityDTO { RoomTypeId = type.Id, RoomTypeName = type.Name, GuestNumber = type.GuestNumber, Night = night, TotalRooms = total, HeldRooms = count, Available = total - count });
            }

        return result;
    }

    private static bool IsEffectiveOver(D.RoomBlock block, DateTime from, DateTime to, DateTime systemDate)
    {
        var effFrom = RoomBlockRules.EffectiveFrom(block.StartDate);
        var effTo = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        if (effTo is { } end && end <= effFrom)
            return false;
        return effFrom < to && (effTo is null || from < effTo);
    }

    private static bool HeldCovers(ReservationRoom room, DateTime night, DateTime next)
        => room.CheckInTime.Date == room.CheckOutTime.Date ? room.CheckInTime.Date == night : room.CheckInTime < next && room.CheckOutTime.Date > night;

    // ─────────── Sinh dữ liệu ngẫu nhiên ───────────

    /// <summary>Ca ngẫu nhiên; <c>BusinessNow</c> = giờ nghiệp vụ hiện tại (ngày hệ thống + giờ — #107 mục 1).</summary>
    private sealed record Scenario(List<D.RoomType> Types, List<D.Room> Rooms, List<D.RoomBlock> Blocks, List<ReservationRoom> All, DateTime From, DateTime To, DateTime BusinessNow);

    private static DateTime Day(Random rnd, int min, int max) => Base.AddDays(rnd.Next(min, max + 1));

    private static DateTime Stamp(Random rnd, int min, int max) => Day(rnd, min, max).AddMinutes(rnd.Next(4) == 0 ? 0 : rnd.Next(0, 24 * 60));

    private static Scenario Random(int seed, int types = 0, int rooms = 0, int blocks = 0, int held = 0, int nights = 0)
    {
        var rnd = new Random(seed);
        var typeCount = types > 0 ? types : rnd.Next(1, 6);
        var typeList = Enumerable.Range(1, typeCount).Select(i => new D.RoomType { Id = i, Name = "Loại " + (char)('A' + rnd.Next(0, 6)), Order = rnd.Next(0, 3), GuestNumber = rnd.Next(1, 5), Status = true }).ToList();
        var roomCount = rooms > 0 ? rooms : rnd.Next(0, 26);
        var roomList = Enumerable.Range(1, roomCount).Select(i => new D.Room { Id = 100 + i, RoomTypeId = rnd.Next(1, typeCount + 2), Status = true }).ToList();   // loại ngoài tập (typeCount + 1) ⇒ bỏ qua
        var blockCount = blocks > 0 ? blocks : rnd.Next(0, 16);
        var blockList = Enumerable.Range(1, blockCount).Select(i =>
        {
            var start = Stamp(rnd, -12, 25);
            return new D.RoomBlock
            {
                Id = i, RoomId = 100 + rnd.Next(1, roomCount + 3),   // vài khoá thuộc phòng ngoài tập
                StartDate = start,
                PlannedEndDate = rnd.Next(3) == 0 ? null : start.AddDays(rnd.Next(-3, 12)).AddMinutes(rnd.Next(2) == 0 ? 0 : rnd.Next(0, 1440)),
                ActualEndDate = rnd.Next(4) == 0 ? start.AddDays(rnd.Next(-2, 8)).AddMinutes(rnd.Next(0, 1440)) : null,
            };
        }).ToList();
        var heldCount = held > 0 ? held : rnd.Next(0, 61);
        var statuses = new[] { EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin, EReservationRoomStatus.Checkin, EReservationRoomStatus.Cancel, EReservationRoomStatus.Checkout, EReservationRoomStatus.NoShow };
        var all = Enumerable.Range(1, heldCount).Select(i =>
        {
            var checkIn = Stamp(rnd, -15, 30);
            var checkOut = checkIn.Date.AddDays(rnd.Next(0, 11)).AddMinutes(rnd.Next(0, 1440));
            return new ReservationRoom
            {
                Id = i, RoomTypeId = rnd.Next(1, typeCount + 2), RoomId = rnd.Next(3) == 0 ? null : 100 + rnd.Next(1, roomCount + 3),
                Status = statuses[rnd.Next(statuses.Length)], RentalType = rnd.Next(5) == 0 ? ERentalType.Hour : ERentalType.Day, CheckInTime = checkIn, CheckOutTime = checkOut,
            };
        }).ToList();
        var from = Stamp(rnd, -5, 10);
        var to = nights > 0 ? from.Date.AddDays(nights) : rnd.Next(12) == 0 ? from.Date.AddDays(-rnd.Next(0, 3)) : from.Date.AddDays(rnd.Next(0, 31)).AddMinutes(rnd.Next(0, 1440));
        var systemDate = Day(rnd, -6, 20);
        var businessNow = systemDate.AddMinutes(rnd.Next(0, 24 * 60));   // #107: giờ nghiệp vụ ngẫu nhiên trong ngày hệ thống (rút SAU — giá trị cũ của hạt giống giữ nguyên)
        return new Scenario(typeList, roomList, blockList, all, from, to, businessNow);
    }

    private static void ShouldMatchOld(Scenario s, string because)
    {
        var held = QueryFilter(s.All, s.From, s.To, s.BusinessNow);
        var expected = OldNightly(s.Types, s.Rooms, s.Blocks, held, s.From, s.To, s.BusinessNow);
        var actual = ReservationStockMath.Nightly(s.Types, s.Rooms, s.Blocks.Where(b => s.Rooms.Any(r => r.Id == b.RoomId)), held, s.From, s.To, s.BusinessNow);
        actual.Should().BeEquivalentTo(expected, o => o.WithStrictOrdering(), because);
    }

    [Fact]
    public void CongDonTheoMoc_YHetCachCu_TrenDuLieuNgauNhien_600Ca()
    {
        for (var seed = 1; seed <= 600; seed++)
            ShouldMatchOld(Random(seed), $"hạt giống {seed}");
    }

    [Fact]
    public void CongDonTheoMoc_NhanCaKhoaPhongNgoaiTap_VaPhongDonChuaLoc_VanYHet()
    {
        // Nơi gọi có thể đưa khoá của phòng ngoài tập và phòng-đơn chưa lọc trạng thái / kiểu thuê — hàm tự bỏ; khoảng chồng dùng chung tập đã lọc của truy vấn.
        for (var seed = 1001; seed <= 1200; seed++)
        {
            var s = Random(seed);
            if (s.To.Date < s.From.Date)
                continue;   // khoảng ngược chỉ đúng khi qua bộ lọc của truy vấn (ca trên)
            var expected = OldNightly(s.Types, s.Rooms, s.Blocks, QueryFilter(s.All, s.From, s.To, s.BusinessNow), s.From, s.To, s.BusinessNow);
            ReservationStockMath.Nightly(s.Types, s.Rooms, s.Blocks, s.All, s.From, s.To, s.BusinessNow).Should().BeEquivalentTo(expected, o => o.WithStrictOrdering(), $"hạt giống {seed}");
        }
    }

    [Fact]
    public void PhongCoNhieuKhoaChongNhau_ChiTruMotLan()
    {
        var types = new List<D.RoomType> { new() { Id = 1, Name = "Std", GuestNumber = 2, Status = true } };
        var rooms = new List<D.Room> { new() { Id = 101, RoomTypeId = 1, Status = true }, new() { Id = 102, RoomTypeId = 1, Status = true } };
        var blocks = new List<D.RoomBlock>
        {
            new() { Id = 1, RoomId = 101, StartDate = Base, PlannedEndDate = Base.AddDays(3) },          // 01–04/02
            new() { Id = 2, RoomId = 101, StartDate = Base.AddDays(2), PlannedEndDate = Base.AddDays(5) }, // 03–06/02 (chồng)
        };
        var rows = ReservationStockMath.Nightly(types, rooms, blocks, [], Base, Base.AddDays(7), Base);
        rows.Select(x => x.TotalRooms).Should().Equal([1, 1, 1, 1, 1, 1, 2], "phòng 101 bị khoá 01–06/02, hai khoá chồng chỉ trừ MỘT phòng");
        ShouldMatchOld(new Scenario(types, rooms, blocks, [], Base, Base.AddDays(7), Base), "ca tay");
    }

    // ─────────── #102 mục 2: Checkin quá hạn giữ đêm NGÀY HỆ THỐNG ───────────

    private static ReservationRoom Stay(int id, EReservationRoomStatus status, DateTime checkIn, DateTime checkOut, ERentalType rental = ERentalType.Day, int? roomId = null)
        => new() { Id = id, RoomTypeId = 1, RoomId = roomId, Status = status, RentalType = rental, CheckInTime = checkIn, CheckOutTime = checkOut };

    private static List<int> Held(IEnumerable<ReservationRoom> held, DateTime from, int nights, DateTime businessNow)
    {
        var types = new List<D.RoomType> { new() { Id = 1, Name = "Std", GuestNumber = 2, Status = true } };
        var rooms = Enumerable.Range(1, 5).Select(i => new D.Room { Id = 100 + i, RoomTypeId = 1, Status = true }).ToList();
        return ReservationStockMath.Nightly(types, rooms, [], held, from, from.AddDays(nights), businessNow).Select(x => x.HeldRooms).ToList();
    }

    [Fact]
    public void CheckinQuaHan_TraHomNay_GiuDemNgayHeThong_KhongGiuDemSau()
    {
        // ĐỔI 2026-12-04 (#107 mục 1): trước truyền ngày hệ thống 00:00 và «trả hôm nay» luôn quá hạn (≤); nay quá hạn chỉ khi QUA giờ trả ⇒ ca này đặt giờ nghiệp vụ 13:00.
        var sys = Base.AddDays(3);   // 04/02
        var due = Stay(1, EReservationRoomStatus.Checkin, Base.AddDays(1).AddHours(14), sys.AddHours(12));   // nhận 02/02, trả dự kiến 04/02 12:00 — chưa Check-out
        Held([due], Base, 6, sys.AddHours(13)).Should().Equal([0, 1, 1, 1, 0, 0], "13:00: đêm 02, 03 (khoảng ở) + đêm 04 = ngày hệ thống (ở quá hạn); đêm 05 trở đi KHÔNG");
    }

    [Theory]
    [InlineData(8, 0, false)]    // 08:00 < 12:00 ⇒ CHƯA quá hạn: đêm 04 trống (bán được cho đêm nay)
    [InlineData(12, 0, false)]   // đúng 12:00 ⇒ chưa QUA giờ trả
    [InlineData(12, 1, true)]    // 12:01 ⇒ quá hạn
    [InlineData(23, 59, true)]
    public void TraHomNay12h_QuaHanTheoGioNghiepVu_KhongTheoNgay(int hour, int minute, bool overdue)
    {
        // #107 mục 1: «quá hạn» ⇔ giờ trả dự kiến < giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ).
        var sys = Base.AddDays(3);
        var due = Stay(1, EReservationRoomStatus.Checkin, Base.AddDays(1).AddHours(14), sys.AddHours(12));
        var now = sys.AddHours(hour).AddMinutes(minute);
        ReservationStockMath.IsOverdueStay(due, now).Should().Be(overdue);
        Held([due], Base, 6, now).Should().Equal(overdue ? [0, 1, 1, 1, 0, 0] : [0, 1, 1, 0, 0, 0]);
    }

    [Fact]
    public void CheckinQuaHanNhieuNgay_ChiThemDemNgayHeThong_KhongLapDemGiua()
    {
        var sys = Base.AddDays(5);   // 06/02
        var late = Stay(1, EReservationRoomStatus.Checkin, Base.AddHours(14), Base.AddDays(2).AddHours(12));   // nhận 01/02, trả dự kiến 03/02
        Held([late], Base, 8, sys).Should().Equal([1, 1, 0, 0, 0, 1, 0, 0], "giữ đêm 01–02 + CHỈ đêm 06 (ngày hệ thống); đêm 03–05 (quá khứ giữa) và sau ngày hệ thống không tính");
    }

    [Fact]
    public void QuaHan_KhongApCho_Booked_ThueGio_HoacTraSauNgayHeThong()
    {
        var sys = Base.AddDays(3);
        var booked = Stay(1, EReservationRoomStatus.Booked, Base.AddDays(1).AddHours(14), sys.AddHours(12));
        var hour = Stay(2, EReservationRoomStatus.Checkin, Base.AddDays(1).AddHours(9), Base.AddDays(1).AddHours(12), ERentalType.Hour);
        var future = Stay(3, EReservationRoomStatus.Checkin, Base.AddDays(1).AddHours(14), sys.AddDays(1).AddHours(12));
        Held([booked], Base, 6, sys).Should().Equal([0, 1, 1, 0, 0, 0], "Booked quá hạn KHÔNG giữ thêm (NoShow / nhả theo luật hiện có)");
        Held([hour], Base, 6, sys).Should().Equal([0, 0, 0, 0, 0, 0], "thuê GIỜ không chiếm Tồn (#95.1)");
        Held([future], Base, 6, sys.AddHours(23)).Should().Equal([0, 1, 1, 1, 0, 0], "trả SAU ngày hệ thống ⇒ khoảng thường, không cộng hai lần");
        ReservationStockMath.IsOverdueStay(future, sys.AddHours(23).AddMinutes(59)).Should().BeFalse("trả ngày sau ngày hệ thống ⇒ không bao giờ quá hạn");
        // ĐỔI 2026-12-04 (#107 mục 1): trước so «ngày trả ≤ ngày hệ thống» (00:00 đã true); nay so GIỜ — 13:00 quá hạn, 08:00 chưa.
        ReservationStockMath.IsOverdueStay(Stay(4, EReservationRoomStatus.Checkin, Base, sys.AddHours(12)), sys.AddHours(13)).Should().BeTrue();
        ReservationStockMath.IsOverdueStay(Stay(4, EReservationRoomStatus.Checkin, Base, sys.AddHours(12)), sys.AddHours(8)).Should().BeFalse();
        // #107 mục 4: khách thuê GIỜ ở quá giờ là «quá hạn» (giữ PHÒNG THẬT) nhưng Tồn vẫn KHÔNG tính (#95.1).
        ReservationStockMath.IsOverdueStay(hour, sys.AddHours(13)).Should().BeTrue();
        Held([hour], Base, 6, sys.AddHours(13)).Should().Equal([0, 0, 0, 0, 0, 0], "thuê giờ quá giờ vẫn không vào Tồn");
    }

    [Fact]
    public void CheckinCungNgay_QuaHan_KhongDemHaiLan()
    {
        // ĐỔI 2026-12-04 (#107 mục 1): giờ nghiệp vụ 12:00 (> giờ trả 11:00) để ca vẫn là «quá hạn» (00:00 nay là chưa quá hạn).
        var sys = Base.AddDays(2);
        var sameDay = Stay(1, EReservationRoomStatus.Checkin, sys.AddHours(8), sys.AddHours(11));   // 0 đêm (Ra trong ngày) chưa Check-out — đêm ngày nhận đã tính
        Held([sameDay], Base, 4, sys.AddHours(12)).Should().Equal([0, 0, 1, 0]);
    }

    // ─────────── #102 mục 3: đo thời gian ───────────

    [Fact]
    public void DoThoiGian_500PhongDon_90Dem_10Loai_KetQuaYHet()
    {
        var rnd = new Random(424242);
        var shape = Random(424242, types: 10, rooms: 200, blocks: 40, held: 1, nights: 90);
        var from = Base;
        var all = Enumerable.Range(1, 500).Select(i =>
        {
            var checkIn = from.AddDays(rnd.Next(0, 88)).AddHours(14);
            return new ReservationRoom
            {
                Id = i, RoomTypeId = rnd.Next(1, 11), RoomId = rnd.Next(3) == 0 ? null : 100 + rnd.Next(1, 201), Status = rnd.Next(2) == 0 ? EReservationRoomStatus.Booked : EReservationRoomStatus.Checkin,
                RentalType = ERentalType.Day, CheckInTime = checkIn, CheckOutTime = checkIn.Date.AddDays(rnd.Next(1, 8)).AddHours(12),
            };
        }).ToList();
        var s = shape with { All = all, From = from, To = from.AddDays(90), BusinessNow = from.AddDays(10).AddHours(13) };
        var held = QueryFilter(s.All, s.From, s.To, s.BusinessNow);
        held.Should().HaveCount(500, "đủ 500 phòng-đơn trong khoảng");
        var blocks = s.Blocks.Where(b => s.Rooms.Any(r => r.Id == b.RoomId)).ToList();
        var expected = OldNightly(s.Types, s.Rooms, s.Blocks, held, s.From, s.To, s.BusinessNow);   // khởi động JIT
        var actual = ReservationStockMath.Nightly(s.Types, s.Rooms, blocks, held, s.From, s.To, s.BusinessNow);
        actual.Should().BeEquivalentTo(expected, o => o.WithStrictOrdering());

        const int runs = 5;
        var oldWatch = Stopwatch.StartNew();
        for (var i = 0; i < runs; i++)
            OldNightly(s.Types, s.Rooms, s.Blocks, held, s.From, s.To, s.BusinessNow);
        oldWatch.Stop();
        var newWatch = Stopwatch.StartNew();
        for (var i = 0; i < runs; i++)
            ReservationStockMath.Nightly(s.Types, s.Rooms, blocks, held, s.From, s.To, s.BusinessNow);
        newWatch.Stop();
        var oldMs = oldWatch.Elapsed.TotalMilliseconds / runs;
        var newMs = newWatch.Elapsed.TotalMilliseconds / runs;
        _output.WriteLine($"VW-02 {s.Types.Count} loại × {actual.Count / s.Types.Count} đêm, {s.Rooms.Count} phòng, {blocks.Count} khoá, {held.Count}/{s.All.Count} phòng-đơn trong khoảng: cũ {oldMs:0.000} ms · mới {newMs:0.000} ms · ×{oldMs / Math.Max(newMs, 0.0001):0.0}");
        expected.Should().HaveCount(10 * 90);
    }
}
