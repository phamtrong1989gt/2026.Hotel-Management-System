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
using Dom = App.Modules.PMS.Domain;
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
            new TimeSystemRepository(request.Db, _cache, request.Hotel),
            request.Availability,
            new HotelRepository(request.Db, _cache),
            request.Hotel);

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
        result.For(_rig.Room102).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng không có phòng của đơn nào ⇒ Hợp lệ");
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
            "hai phòng của đơn của CÙNG đơn BK-M trên cùng phòng gộp MỘT dòng (ngày nhận nhỏ nhất → ngày trả lớn nhất)");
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
        hotel1.For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng của đơn khách sạn 2 không ảnh hưởng khách sạn 1");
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
        item.Orders.Should().ContainSingle().Which.Should().Be(new RoomBlockOrderWarning("BK-C3", D.AddDays(-1), D.AddDays(2), $"Phòng 101 đang có khách, dự kiến trả ngày {Day(D.AddDays(2))} (đơn BK-C3)", IsDeparting: true),
            "khách trả đúng ngày khoá bắt đầu ⇒ không phải đơn trùng, hộp M5 không nhắc xếp lại phòng");
    }

    [Fact]
    public async Task CheckBlockAsync_CheckinQuaHanTra_KhoaBatDauHomNay_CanhBaoKhongChan()
    {
        SeedCheckin("BK-LATE", _rig.Room101, D.AddDays(-4).AddHours(14), days: 2);   // dự kiến trả 19/11 — đã quá hạn, khách vẫn ở

        var item = (await Gate().CheckBlockAsync([_rig.Room101], D, D.AddDays(2))).For(_rig.Room101);

        item.Verdict.Should().Be(ERoomGateVerdict.Warning, "ngày trả là ngày của giờ trả dự kiến, kể cả khi quá hạn (R-06-03-18 mục 3): khoá bắt đầu từ ngày trả trở đi ⇒ Cảnh báo");
        item.Orders!.Single().Message.Should().Be($"Phòng 101 đang có khách, dự kiến trả ngày {Day(D.AddDays(-2))} (đơn BK-LATE)");
        item.Orders!.Single().IsDeparting.Should().BeTrue();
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
        item.Orders![0].Message.Should().Be($"Phòng 102 có đơn BK-B1 từ {Day(D.AddDays(3))} đến {Day(D.AddDays(5))} trùng với thời gian khoá");
        item.Orders!.Should().OnlyContain(o => !o.IsDeparting, "đơn đặt trước trùng thời gian khoá phải được đếm là đơn trùng");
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

    // ───────────────────────── Tồn THEO LOẠI PHÒNG (đề bài «tồn phòng» 2026-12-26; R-02-05-10, R-02-06-13, R-06-03-18 mục d) ─────────────────────────

    private static string SupplyLine(string typeName, int by, DateTime from) => $"Loại phòng {typeName} không còn đủ phòng cho các đơn đã đặt: thiếu {by} phòng từ ngày {Day(from)}";

    private static string SupplyNote(string typeName, int by, DateTime from) => $"Sau khi khoá, loại phòng {typeName} thiếu {by} phòng từ ngày {Day(from)} cho các đơn đã đặt";

    /// <summary>Hai đơn Booked CHƯA xếp phòng, đêm 23/11 (D+2) ⇒ loại 1 (2 phòng 101 / 102) kín hoàn toàn đêm đó.</summary>
    private void SeedTwoUnassigned()
    {
        _rig.SeedBooking("BK-U1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.SeedBooking("BK-U2", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
    }

    /// <summary>Gieo loại phòng thứ hai + một phòng 301 của khách sạn 1 (khu vực / tầng của loại 1).</summary>
    private int SeedOtherTypeRoom()
    {
        var type2 = _rig.Base.SeedRoomType(1, "LP2", "Loai 2");
        return _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, type2, "301");
    }

    [Theory]
    [InlineData(ERoomChangeKind.Deactivate)]
    [InlineData(ERoomChangeKind.ChangeRoomType)]
    public async Task CheckAsync_TonLoaiThieu_MoiPhongCuaLoaiTrongTapBiChan_DungCau_PhongLoaiKhacKhongDinh(ERoomChangeKind kind)
    {
        SeedTwoUnassigned();
        var other = SeedOtherTypeRoom();

        var result = await Gate().CheckAsync([_rig.Room101, _rig.Room102, other], kind);

        foreach (var room in new[] { _rig.Room101, _rig.Room102 })
            (result.For(room).Verdict, result.For(room).Message).Should().Be((ERoomGateVerdict.Blocked, SupplyLine("Loai 1", 2, D.AddDays(2).AddHours(14))), "MỌI phòng của loại thiếu trong tập đều bị chặn, kèm số thiếu + ngày thiếu đầu tiên");
        result.For(other).Verdict.Should().Be(ERoomGateVerdict.Valid, "phòng của loại khác không dính");
    }

    [Fact]
    public async Task CheckAsync_TonConDu_CanhBaoCuGiuNguyen()
    {
        _rig.SeedBooking("BK-W", _rig.Room101, checkIn: D.AddDays(2).AddHours(14), days: 1);   // MỘT đơn xếp vào 101: bớt 101 thì đơn rơi về loại 1, còn 102 ⇒ đủ

        var item = (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101);

        (item.Verdict, item.Message).Should().Be((ERoomGateVerdict.Warning, $"Phòng 101 có đơn BK-W từ {Day(D.AddDays(2))} đến {Day(D.AddDays(3))} trùng khoảng xét"), "không thiếu tồn ⇒ cảnh báo từng phòng như trước");
    }

    [Fact]
    public async Task CheckAsync_NgungSuDungChanThayCanhBao_DoiLoaiThiDonDiTheoPhong_VanChiCanhBao()
    {
        _rig.SeedBooking("BK-A", _rig.Room101, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.SeedBooking("BK-B", _rig.Room102, checkIn: D.AddDays(2).AddHours(14), days: 1);

        var stop = (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101);
        var retype = (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.ChangeRoomType)).For(_rig.Room101);

        (stop.Verdict, stop.Message).Should().Be((ERoomGateVerdict.Blocked, SupplyLine("Loai 1", 1, D.AddDays(2).AddHours(14))), "ngừng 101 ⇒ đơn BK-A rơi về loại 1: 2 đơn / 1 phòng ⇒ chặn, thay cả dòng Cảnh báo");
        retype.Verdict.Should().Be(ERoomGateVerdict.Warning, "đổi loại 101 ⇒ đơn BK-A đi theo phòng sang loại khác ⇒ loại 1 vẫn đủ (1 đơn / 1 phòng)");
        retype.Message.Should().Contain("BK-A");
    }

    [Fact]
    public async Task CheckAsync_NgungPhongLoaiKhac_DangCoDonDatLoaiThieu_BiChanTheoLoaiDaDat_DoiLoaiThiChiCanhBao()
    {
        SeedTwoUnassigned();                                                                         // loại 1 (101 / 102) kín đêm 23/11
        var other = SeedOtherTypeRoom();                                                             // phòng 301 loại 2
        _rig.SeedBooking("BK-UP", other, checkIn: D.AddDays(2).AddHours(14), days: 1);               // đơn ĐẶT loại 1 nhưng xếp ở 301 (loại 2) ⇒ đang tính vào loại 2

        var stop = (await Gate().CheckAsync([other], ERoomChangeKind.Deactivate)).For(other);
        var retype = (await Gate().CheckAsync([other], ERoomChangeKind.ChangeRoomType)).For(other);

        (stop.Verdict, stop.Message).Should().Be((ERoomGateVerdict.Blocked, SupplyLine("Loai 1", 1, D.AddDays(2).AddHours(14))),
            "ngừng 301 ⇒ đơn BK-UP rơi về loại ĐÃ ĐẶT (loại 1): 3 đơn / 2 phòng ⇒ chặn phòng 301 dù nó thuộc loại 2");
        retype.Verdict.Should().Be(ERoomGateVerdict.Warning, "đổi loại 301 ⇒ đơn đi theo phòng, loại 1 không nhận thêm đơn ⇒ chỉ còn cảnh báo «phòng có đơn»");
    }

    [Fact]
    public async Task CheckAsync_PhongDangCheckinKhongVaoTapTinh_KhongTinhDonPhongDoNhuMotPhongDuocBot()
    {
        SeedCheckin("BK-IN", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);                       // 101 đang có khách tới 23/11 12:00
        _rig.SeedBooking("BK-LATER", null, checkIn: D.AddDays(3).AddHours(14), days: 1);                // một đơn chưa xếp từ 24/11

        var result = await Gate().CheckAsync([_rig.Room101, _rig.Room102], ERoomChangeKind.Deactivate);

        result.For(_rig.Room101).Message.Should().Be("Phòng 101 đang có khách (đơn BK-IN)", "luật từng phòng đứng trước: Checkin ⇒ Chặn bằng câu cũ");
        result.For(_rig.Room102).Verdict.Should().Be(ERoomGateVerdict.Valid, "101 không bị bớt (đang có khách) nên vẫn là phòng bán của loại 1: bớt riêng 102 thì 1 đơn / 1 phòng ⇒ đủ. Nếu 101 bị tính như bị bớt thì loại 1 hết phòng ⇒ 102 bị chặn oan");
    }

    [Fact]
    public async Task CheckAsync_PhongDaNgung_KhongThuocTapBan_KhongBiChanOanKhiPhongKhacLamThieu()
    {
        SeedTwoUnassigned();
        _rig.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {_rig.Room102}");   // 102 đã Ngừng sử dụng

        var result = await Gate().CheckAsync([_rig.Room101, _rig.Room102], ERoomChangeKind.ChangeRoomType);

        result.For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Blocked, "bớt 101 khỏi tập bán (chỉ còn mình nó) thì thiếu 2");
        result.For(_rig.Room102).Verdict.Should().Be(ERoomGateVerdict.Valid, "102 đã Ngừng sử dụng, không nằm trong tập bán ⇒ đổi loại nó không làm giảm phòng bán, không bị chặn lây");
    }

    [Fact]
    public async Task CheckBlockAsync_TonLoaiThieu_CanhBaoKemGhiChuDungCau_KhoaNgoaiKhoangCoNhuCauKhongCanhBao()
    {
        SeedTwoUnassigned();
        var gate = Gate();

        var item = (await gate.CheckBlockAsync([_rig.Room101], D.AddDays(2), D.AddDays(2))).For(_rig.Room101);
        var far = (await gate.CheckBlockAsync([_rig.Room101], D.AddDays(20), D.AddDays(21))).For(_rig.Room101);

        item.Verdict.Should().Be(ERoomGateVerdict.Warning, "khoá VẪN ghi được (phòng hỏng thật vẫn phải khoá) — chỉ cảnh báo");
        item.Notes.Should().Equal([SupplyNote("Loai 1", 1, D.AddDays(2).AddHours(14))]);
        item.Orders.Should().BeNull("ghi chú thiếu tồn không gắn đơn nào");
        far.Verdict.Should().Be(ERoomGateVerdict.Valid, "khoá rơi vào những đêm không có nhu cầu");
    }

    [Fact]
    public async Task CheckBlockAsync_CanhBaoDonTrungVaGhiChuTon_CungMotMuc_MoiPhongCuaLoaiDeuCoGhiChu()
    {
        _rig.SeedBooking("BK-W", _rig.Room101, checkIn: D.AddDays(2).AddHours(14), days: 1);   // đơn đã xếp vào 101
        _rig.SeedBooking("BK-U", null, checkIn: D.AddDays(2).AddHours(14), days: 1);            // đơn chưa xếp: 2 đơn / 2 phòng

        var result = await Gate().CheckBlockAsync([_rig.Room101, _rig.Room102], D.AddDays(2), D.AddDays(2));

        var first = result.For(_rig.Room101);
        first.Verdict.Should().Be(ERoomGateVerdict.Warning);
        first.Orders.Should().ContainSingle().Which.ReservationCode.Should().Be("BK-W", "cảnh báo từng đơn giữ nguyên");
        first.Notes.Should().Equal([SupplyNote("Loai 1", 2, D.AddDays(2).AddHours(14))], "khoá cả hai phòng ⇒ loại 1 thiếu 2; ghi chú cùng một mục với dòng đơn");
        var second = result.For(_rig.Room102);
        second.Verdict.Should().Be(ERoomGateVerdict.Warning);
        second.Notes.Should().Equal(first.Notes!, "mọi phòng của loại trong tập cùng được ghi chú");
        second.Orders.Should().BeNull();
    }

    [Fact]
    public async Task CheckBlockAsync_PhongDangCheckinBiChan_KhongGhiChuTon()
    {
        SeedCheckin("BK-IN", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        SeedTwoUnassigned();

        var item = (await Gate().CheckBlockAsync([_rig.Room101], D.AddDays(1), D.AddDays(5))).For(_rig.Room101);

        (item.Verdict, item.Message, item.Notes).Should().Be((ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-IN)", (IReadOnlyList<string>?)null), "phòng bị Chặn theo luật từng phòng không vào tập tính tồn");
    }

    // ───────────────────────── Cách cổng dựng thay đổi cho hàm kiểm tồn (VW-02 giả có kịch bản) ─────────────────────────

    private (ReservationRoomChangeGate Gate, List<ReservationSupplyChange> Changes) GateWithScriptedSupply(Func<ReservationSupplyChange, List<ReservationSupplyShortage>> script)
    {
        var request = _rig.Request(Rig.Dept1);
        var changes = new List<ReservationSupplyChange>();
        var availability = new Mock<IReservationAvailability>(MockBehavior.Strict);
        availability.Setup(x => x.CheckSupplyCutAsync(It.IsAny<ReservationSupplyChange>(), It.IsAny<ReservationStockSettings>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReservationSupplyChange change, ReservationStockSettings _, CancellationToken _) =>
            {
                changes.Add(change);
                return script(change);
            });
        var gate = new ReservationRoomChangeGate(
            new ReservationRoomRepository(request.Db, _cache, request.Hotel), new ReservationRepository(request.Db, _cache, request.Hotel), new RoomRepository(request.Db, _cache, request.Hotel),
            new TimeSystemRepository(request.Db, _cache, request.Hotel), availability.Object, new HotelRepository(request.Db, _cache), request.Hotel);
        return (gate, changes);
    }

    [Fact]
    public async Task CheckAsync_DungThayDoiChoHamTon_NgungSuDungLaRemoved_DoiLoaiLaRetyped_BoPhongDangCheckin()
    {
        SeedCheckin("BK-IN", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        var other = SeedOtherTypeRoom();
        var (gate, changes) = GateWithScriptedSupply(_ => []);

        await gate.CheckAsync([_rig.Room101, _rig.Room102, other], ERoomChangeKind.Deactivate);
        await gate.CheckAsync([_rig.Room101, _rig.Room102, other], ERoomChangeKind.ChangeRoomType);

        changes.Should().HaveCount(2);
        changes[0].RemovedRoomIds.Order().Should().Equal(new[] { _rig.Room102, other }.Order());
        changes[0].RetypedRoomIds.Should().BeEmpty("Ngừng sử dụng ⇒ chỉ RemovedRoomIds");
        changes[0].AddedBlocks.Should().BeEmpty();
        changes[1].RetypedRoomIds.Order().Should().Equal(new[] { _rig.Room102, other }.Order());
        changes[1].RemovedRoomIds.Should().BeEmpty("Đổi loại ⇒ chỉ RetypedRoomIds; phòng đang In-house (101) không vào tập");
    }

    [Fact]
    public async Task CheckBlockAsync_DungThayDoiChoHamTon_MoiPhongMotKhoaGia_CungKhoangNgayVaKhongDong()
    {
        var (gate, changes) = GateWithScriptedSupply(_ => []);

        await gate.CheckBlockAsync([_rig.Room101, _rig.Room102], D.AddDays(2).AddHours(9), D.AddDays(4));
        await gate.CheckBlockAsync([_rig.Room101], D.AddDays(2), null);

        changes.Should().HaveCount(2);
        changes[0].AddedBlocks.Select(b => (b.RoomId, b.StartDate, b.PlannedEndDate, b.ActualEndDate)).Should().BeEquivalentTo(
            [(_rig.Room101, D.AddDays(2).AddHours(9), (DateTime?)D.AddDays(4), (DateTime?)null), (_rig.Room102, D.AddDays(2).AddHours(9), (DateTime?)D.AddDays(4), (DateTime?)null)], "mỗi phòng một khoá giả chưa đóng");
        changes[0].RemovedRoomIds.Should().BeEmpty();
        changes[0].RetypedRoomIds.Should().BeEmpty();
        changes[1].AddedBlocks.Single().PlannedEndDate.Should().BeNull("OutOfService không biết ngày cuối ⇒ khoá mở");
    }

    [Fact]
    public async Task CheckAsync_HamTonTraLoaiThieu_ChiPhongCuaLoaiDoVaChuaBiChanBiChan_DungNgayVaSoThieu()
    {
        SeedCheckin("BK-IN", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        var other = SeedOtherTypeRoom();
        var (gate, _) = GateWithScriptedSupply(_ => [new ReservationSupplyShortage(_rig.Type, "Loai 1", new DateTime(2026, 12, 7, 14, 0, 0), 3)]);

        var result = await gate.CheckAsync([_rig.Room101, _rig.Room102, other], ERoomChangeKind.Deactivate);

        result.For(_rig.Room101).Message.Should().Be("Phòng 101 đang có khách (đơn BK-IN)", "phòng đã Chặn theo luật từng phòng giữ nguyên câu cũ");
        result.For(_rig.Room102).Message.Should().Be("Loại phòng Loai 1 không còn đủ phòng cho các đơn đã đặt: thiếu 3 phòng từ ngày 07/12/2026", "câu đúng nguyên văn, ngày dd/MM/yyyy");
        result.For(other).Verdict.Should().Be(ERoomGateVerdict.Valid);
    }

    [Fact]
    public async Task CheckAsync_HamTonNemLoi_LoiNoiLen_DeDichVuCoiMoiPhongLaChan()
    {
        var (gate, _) = GateWithScriptedSupply(_ => throw new InvalidOperationException("tồn hỏng"));

        var act = async () => await gate.CheckAsync([_rig.Room102], ERoomChangeKind.Deactivate);
        var actBlock = async () => await gate.CheckBlockAsync([_rig.Room102], D.AddDays(2), D.AddDays(3));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("tồn hỏng");
        await actBlock.Should().ThrowAsync<InvalidOperationException>().WithMessage("tồn hỏng");
    }

    [Fact]
    public async Task CheckAsync_KhongCoPhongNaoCanTinhTon_KhongGoiHamTon()
    {
        SeedCheckin("BK-IN", _rig.Room101, D.AddDays(-1).AddHours(14), days: 3);
        var (gate, changes) = GateWithScriptedSupply(_ => throw new InvalidOperationException("không được gọi"));

        var result = await gate.CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate);

        result.For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Blocked);
        changes.Should().BeEmpty("mọi phòng đã Chặn theo luật từng phòng ⇒ không còn gì để kiểm tồn");
    }


    // ───────────────────────── Cấu hình khách sạn của phép quét Tồn (CF-17 đệm dọn, CF-07 giờ chuẩn) ─────────────────────────

    [Fact]
    public async Task CheckAsync_DemDonPhongCuaKhachSan_HaiDonNoiTiepNhauChongLenNhauNhoDem_ThieuTuLucDon2NhanPhong()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET CleaningBufferMinutes = 180 WHERE Id = 1");   // CF-17: đệm dọn 3 giờ
        _rig.SeedBooking("BK-E1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);   // nhận 23/11, trả 24/11 12:00 ⇒ giữ phòng tới 12:00 + 3 giờ = 15:00 ngày 24/11
        _rig.SeedBooking("BK-E2", null, checkIn: D.AddDays(3).AddHours(14), days: 1);   // nhận 14:00 ngày 24/11, trả 25/11

        var item = (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101);

        (item.Verdict, item.Message).Should().Be((ERoomGateVerdict.Blocked, SupplyLine("Loai 1", 1, D.AddDays(3).AddHours(14))),
            "đệm 3 giờ làm đơn 1 còn giữ phòng tới 15:00 ngày trả, chồng lên đơn 2 nhận 14:00 cùng ngày ⇒ 2 đơn / 1 phòng trong giờ đó; nếu cổng bỏ cấu hình khách sạn (đệm 0) thì không thiếu");
    }

    [Fact]
    public async Task CheckAsync_KhachSanDemDonBang0_CungHaiDonDo_KhongThieu_DoiChungDoiChieuVoiCaTrenDem180()
    {
        _rig.SeedBooking("BK-E1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.SeedBooking("BK-E2", null, checkIn: D.AddDays(3).AddHours(14), days: 1);

        (await Gate().CheckAsync([_rig.Room101], ERoomChangeKind.Deactivate)).For(_rig.Room101).Verdict.Should().Be(ERoomGateVerdict.Valid, "đệm 0 ⇒ đơn 1 trả 12:00, đơn 2 nhận 14:00 ⇒ không chồng");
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
