using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Đổi phòng K06 sang phòng KHÁC LOẠI phải kiểm Tồn THẬT của loại ĐÍCH (R-06-06-34, Reservation decisions #169 — review độc lập 2026-12-25 mục A1-2; cùng luật «không đủ phòng thì không cho» #95).
/// Trước bản sửa: lệnh chỉ kiểm phòng đích trống THẬT ⇒ đổi khách đang ở sang một loại mà các phòng-đơn Booked CHƯA xếp phòng đã giữ hết chỗ vẫn qua ⇒ đặt vượt (một khách đến không còn phòng).
/// Rig: «Loai 1» hai phòng 101 / 102; test gieo thêm «Suite» hai phòng 901 / 902; ngày hệ thống X = 21/11/2026, giờ chuẩn 14:00 / 12:00, đệm dọn 0; đồng hồ TIÊM vào VW-02 (<see cref="ReservationRig.Request"/>).
/// Đột biến chạy trên BẢN SAO ngoài cây git — xem dòng FIX 2026-12-25 ở <c>_session/history.md</c>.
/// </summary>
public sealed class ReservationMoveStockTests : IDisposable
{
    private static readonly DateTime X = ReservationRig.Today;
    private readonly ReservationRig _rig = new();
    private readonly int _suite;
    private readonly int _room901;
    private readonly int _room902;

    public ReservationMoveStockTests()
    {
        _suite = _rig.Base.SeedRoomType(1, "SU", "Suite");
        _room901 = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _suite, "901");
        _room902 = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _suite, "902");
    }

    /// <summary>Đồng hồ cố định: ngày X lúc <paramref name="hour"/> giờ ⇒ giờ nghiệp vụ = X + giờ đó.</summary>
    private static Func<DateTime> At(int hour) => () => X.AddHours(hour);

    /// <summary>Phòng-đơn Checkin ở <paramref name="roomId"/> từ <paramref name="checkIn"/> tới giờ trả DỰ KIẾN <paramref name="checkOut"/>. Trả Id phòng-đơn.</summary>
    private int CheckedIn(string reference, int roomId, DateTime checkIn, DateTime checkOut, int typeId = 0, ERentalType rental = ERentalType.Day)
    {
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, typeId: typeId, checkIn: checkIn);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, RentalType = {(int)rental}, ActualCheckInTime = '{ReservationRig.Text(checkIn)}', StatusDateSystem = '{checkIn:yyyy-MM-dd}', "
            + $"CheckOutTime = '{ReservationRig.Text(checkOut)}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3, RentalType = {(int)rental} WHERE Id = {reservation}");
        return room;
    }

    /// <summary>Phòng-đơn Booked loại Suite CHƯA xếp phòng [<paramref name="checkIn"/>, <paramref name="checkOut"/>).</summary>
    private int BookedSuite(string reference, DateTime checkIn, DateTime checkOut)
    {
        var (_, room) = _rig.SeedBooking(reference, typeId: _suite, checkIn: checkIn);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckOutTime = '{ReservationRig.Text(checkOut)}' WHERE Id = {room}");
        return room;
    }

    private static ChangeRoomCommand Move(int stay, int from, int to, string requestId, int? priceMode = 0) => new()
    {
        ReservationRoomId = stay, RoomId = to, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = from, PriceMode = priceMode, Reason = "điều hoà hỏng", RequestId = requestId,
    };

    private (long Moves, long Requests, long Logs, long Prices) Counts() => (_rig.Moves(), _rig.Requests(), _rig.Logs(), _rig.Prices());

    private long StayAt(int stay, int roomId, int typeId) => _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {stay} AND RoomId = {roomId} AND RoomTypeId = {typeId} AND Status = 3");

    // ─────────────── Lệnh ghi ───────────────

    [Fact]
    public async Task DoiPhong_SangLoaiKhac_LoaiDichDaBiDonChuaXepGiuHet_HetPhong_KhongGhiGi()
    {
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));
        var before = Counts();
        var r = _rig.Request(clock: At(15));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Status.Should().BeFalse("901 trống thật nhưng hai phòng của đơn Suite chưa xếp đã giữ hết hai phòng Suite");
        result.Data.ResultCode.Should().Be(ReservationRules.CodeNoRooms).And.Be("HET_PHONG");
        result.Field.Should().Be(nameof(ChangeRoomCommand.RoomId), "lỗi gắn dưới ô Phòng mới");
        result.Message.Should().Be("Loại Suite chỉ còn 0 phòng trống từ 21/11 đến 23/11");
        Counts().Should().Be(before, "HET_PHONG trả về TRƯỚC lần ghi đầu, không lưu theo RequestId (lessons #26)");
        StayAt(stay, _rig.Room101, _rig.Type).Should().Be(1, "phòng của đơn giữ nguyên phòng và loại");
        r.Events.Published.Should().BeEmpty();
        var lockAt = r.Journal.FindIndex(x => x.StartsWith("availability:", StringComparison.Ordinal));
        lockAt.Should().BeGreaterThanOrEqualTo(0);
        r.Journal.IndexOf("stock-read").Should().BeGreaterThan(lockAt, "Tồn của loại đích đọc DƯỚI khoá tồn của lệnh (A-109)");
    }

    [Fact]
    public async Task DoiPhong_SangLoaiKhac_ConDungMotCho_Qua_KhachThuHaiBiChan()
    {
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        var first = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));
        var second = CheckedIn("BK-2026-00002", _rig.Room102, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));

        var r = _rig.Request(clock: At(15));
        var ok = await r.Service.ChangeRoom(Move(first, _rig.Room101, _room901, "mv-1"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        StayAt(first, _room901, _suite).Should().Be(1, "Suite 2 phòng: 1 đơn chưa xếp + khách vừa đổi = vừa đủ");

        var blocked = await _rig.Request(clock: At(15)).Service.ChangeRoom(Move(second, _rig.Room102, _room902, "mv-2"));
        blocked.Data.ResultCode.Should().Be("HET_PHONG", "902 còn trống thật nhưng là phòng của đơn chưa xếp");
        StayAt(second, _rig.Room102, _rig.Type).Should().Be(1);
        _rig.Moves().Should().Be(1);
    }

    [Fact]
    public async Task DoiPhong_CungLoaiDangDuocDem_DuLoaiDaHetCho_VanQua()
    {
        var (_, booked) = _rig.SeedBooking("BK-2026-00011");   // Loai 1, chưa xếp: cùng khách đang ở giữ hết hai phòng của loại
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));
        var r = _rig.Request(clock: At(15));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _rig.Room102, "mv-1", priceMode: null));

        result.Status.Should().BeTrue("đổi trong CÙNG loại không làm loại nào giữ thêm phòng của đơn ⇒ không kiểm Tồn — " + r.Errors + result.Message);
        StayAt(stay, _rig.Room102, _rig.Type).Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {booked} AND Status = 1").Should().Be(1);
    }

    [Fact]
    public async Task DoiPhong_ThueGio_SangLoaiKhacDaHetCho_KhongKiemTon()
    {
        BookedSuite("BK-2026-00011", X.AddHours(8), X.AddDays(2).AddHours(12));   // giữ chỗ TRÙM khoảng khách thuê giờ đang ở ⇒ nếu thuê giờ bị kiểm Tồn thì chắc chắn thiếu
        BookedSuite("BK-2026-00012", X.AddHours(8), X.AddDays(2).AddHours(12));   // giữ chỗ TRÙM khoảng khách thuê giờ đang ở ⇒ nếu thuê giờ bị kiểm Tồn thì chắc chắn thiếu
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddHours(9), X.AddHours(12), rental: ERentalType.Hour);
        var r = _rig.Request(clock: At(10));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1", priceMode: null));

        result.Status.Should().BeTrue("thuê giờ không chiếm Tồn (#95.1) ⇒ không HET_PHONG; phòng thật 901 đang trống — " + r.Errors + result.Message);
        StayAt(stay, _room901, _suite).Should().Be(1);
    }

    /// <summary>Suite 902 có khách tới 23/11, một đơn Suite chưa xếp nhận 14:00 hôm nay; khách cần đổi ở 101, trả dự kiến 12:00 HÔM NAY. Trả Id phòng-đơn của khách cần đổi.</summary>
    private int LeavingAtNoon()
    {
        CheckedIn("BK-2026-00021", _room902, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12), typeId: _suite);
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        return CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));
    }

    [Fact]
    public async Task DoiPhong_ChuaQuaGioTra_ChiCanChoToiGioTra_KhongChongDonNhanSau_Qua()
    {
        var stay = LeavingAtNoon();
        var r = _rig.Request(clock: At(9));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Status.Should().BeTrue("09:00, trả 12:00 ⇒ chỉ cần Suite tới 12:00; đơn chưa xếp nhận 14:00 không chồng — " + r.Errors + result.Message);
        StayAt(stay, _room901, _suite).Should().Be(1);
    }

    [Fact]
    public async Task DoiPhong_DaQuaGioTra_GiuToiHetNgayHeThong_ChongDonNhanChieu_HetPhong()
    {
        var stay = LeavingAtNoon();

        var result = await _rig.Request(clock: At(13)).Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Data.ResultCode.Should().Be("HET_PHONG", "13:00 đã qua giờ trả 12:00 ⇒ ở quá hạn, giữ tới hết ngày hệ thống ⇒ chồng đơn chưa xếp nhận 14:00");
        result.Message.Should().Be("Loại Suite chỉ còn 0 phòng trống từ 21/11 đến 22/11", "quá hạn ⇒ «đến» ngày sau ngày hệ thống");
        StayAt(stay, _rig.Room101, _rig.Type).Should().Be(1);
        _rig.Moves().Should().Be(0);
    }

    [Fact]
    public async Task DoiPhong_ChoDaQuaCuaDonKhongDen_KhongChan()
    {
        // Hai đơn Suite chưa xếp của HÔM QUA, hết chỗ giữ lúc 08:00 hôm nay (khách không đến, chưa đánh NoShow): phần đã qua không chặn lệnh đổi lúc 10:00.
        BookedSuite("BK-2026-00011", X.AddDays(-1).AddHours(14), X.AddHours(8));
        BookedSuite("BK-2026-00012", X.AddDays(-1).AddHours(14), X.AddHours(8));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));
        var r = _rig.Request(clock: At(10));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Status.Should().BeTrue("khoảng kiểm bắt đầu từ giờ nghiệp vụ hiện tại, không từ giờ nhận của phòng của đơn — " + r.Errors + result.Message);
        StayAt(stay, _room901, _suite).Should().Be(1);
    }

    [Fact]
    public async Task DoiPhong_HetCho_BaoHetPhongTruocKhiHoiCachTinhGia()
    {
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));

        var result = await _rig.Request(clock: At(15)).Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1", priceMode: null));

        result.Data.ResultCode.Should().Be("HET_PHONG", "hết chỗ thì báo hết chỗ, không bắt chọn «Cách tính giá» cho một phòng không đổi sang được");
        result.Message.Should().NotBe("Chọn cách tính giá");
    }

    [Fact]
    public async Task DoiPhong_DemDon_KeoDaiKhoangChiem_ChongDonNhanSatGioTra_HetPhong()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET CleaningBufferMinutes = 120 WHERE Id = 1");
        CheckedIn("BK-2026-00021", _room902, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12), typeId: _suite);
        BookedSuite("BK-2026-00011", X.AddHours(13), X.AddDays(2).AddHours(12));   // nhận 13:00: SAU giờ trả 12:00 của khách cần đổi nhưng TRONG hai tiếng đệm dọn
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));

        var result = await _rig.Request(clock: At(9)).Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Data.ResultCode.Should().Be("HET_PHONG", "khoảng chiếm gồm đệm dọn CF-17: 12:00 + 2 giờ = 14:00, chồng đơn nhận 13:00");
        _rig.Moves().Should().Be(0);
    }

    [Fact]
    public async Task DoiPhong_PhongDangONgoaiTapTon_DemTheoLoaiDaDat_CungLoaiDichThiKhongKiem()
    {
        // Phòng 101 đã Ngừng (ngoài tập phòng của Tồn) ⇒ Tồn đếm khách theo loại ĐÃ ĐẶT (Suite). Sang 901 (Suite) không làm Suite giữ thêm ⇒ không kiểm, dù Suite đang kín.
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12), typeId: _suite);
        _rig.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {_rig.Room101}");
        var r = _rig.Request(clock: At(15));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1", priceMode: null));

        result.Status.Should().BeTrue("loại Tồn đang đếm = loại đã đặt khi phòng đang ở không thuộc tập Tồn — " + r.Errors + result.Message);
        StayAt(stay, _room901, _suite).Should().Be(1);
    }

    // ─────────────── Loại mà Tồn đang đếm phòng-đơn (phòng thật lệch loại đã đặt) ───────────────

    [Fact]
    public async Task DoiPhong_PhongDangOLaLoaiDich_DuLoaiDaDatKhac_KhongDemHaiLan()
    {
        // Phòng 101 đã bị đổi sang Suite trong lúc có khách (loại đã đặt của phòng-đơn vẫn «Loai 1») ⇒ Tồn đang đếm khách này ở Suite. Suite = 101 + 901 + 902, đã giữ: khách này + hai đơn chưa xếp = hết.
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));
        _rig.Base.Execute($"UPDATE \"Room\" SET RoomTypeId = {_suite} WHERE Id = {_rig.Room101}");
        var r = _rig.Request(clock: At(15));

        var result = await r.Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Status.Should().BeTrue("khách đã được đếm ở Suite ⇒ sang 901 không làm Suite giữ thêm; kiểm thì thành đếm hai lần — " + r.Errors + result.Message);
        StayAt(stay, _room901, _suite).Should().Be(1);
    }

    [Fact]
    public async Task DoiPhong_LoaiDaDatTrungLoaiDich_NhungPhongDangOKhacLoai_VanKiemTon()
    {
        // Loại đã đặt của phòng-đơn là Suite nhưng khách đang ở 101 («Loai 1») ⇒ Tồn đang đếm khách này ở «Loai 1»; sang 901 thì Suite giữ THÊM một phòng-đơn.
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12), typeId: _suite);

        var result = await _rig.Request(clock: At(15)).Service.ChangeRoom(Move(stay, _rig.Room101, _room901, "mv-1"));

        result.Data.ResultCode.Should().Be("HET_PHONG", "so loại đã đặt với loại đích thì lọt (hai loại trùng nhau), phải so loại Tồn đang đếm");
        StayAt(stay, _rig.Room101, _suite).Should().Be(1);
        _rig.Moves().Should().Be(0);
    }

    // ─────────────── Danh sách phòng đổi được ───────────────

    [Fact]
    public async Task PhongDoiDuoc_AnPhongCuaLoaiDaHetCho_GiuPhongCungLoai_ConChoThiHien()
    {
        var first = BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));

        var full = await _rig.Request(clock: At(15)).Service.GetMoveRooms(stay);
        full.Data!.Rooms.Select(x => x.Code).Should().Equal(["102"], "901 / 902 trống thật nhưng Suite đã hết chỗ ⇒ không mời (cùng luật lệnh ghi)");

        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE Id = {first}");   // một đơn Suite huỷ ⇒ Suite còn một chỗ
        var open = await _rig.Request(clock: At(15)).Service.GetMoveRooms(stay);
        open.Data!.Rooms.Select(x => x.Code).Should().BeEquivalentTo(["102", "901", "902"]);
    }

    [Fact]
    public async Task PhongDoiDuoc_ThueGio_KhongLocTheoTon()
    {
        BookedSuite("BK-2026-00011", X.AddHours(8), X.AddDays(2).AddHours(12));   // giữ chỗ TRÙM khoảng khách thuê giờ đang ở ⇒ nếu thuê giờ bị kiểm Tồn thì chắc chắn thiếu
        BookedSuite("BK-2026-00012", X.AddHours(8), X.AddDays(2).AddHours(12));   // giữ chỗ TRÙM khoảng khách thuê giờ đang ở ⇒ nếu thuê giờ bị kiểm Tồn thì chắc chắn thiếu
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddHours(9), X.AddHours(12), rental: ERentalType.Hour);

        var result = await _rig.Request(clock: At(10)).Service.GetMoveRooms(stay);

        result.Data!.Rooms.Select(x => x.Code).Should().BeEquivalentTo(["102", "901", "902"], "thuê giờ không chiếm Tồn ⇒ danh sách không lọc theo Tồn");
    }

    [Fact]
    public async Task PhongDoiDuoc_LoaiDangDemDaKin_PhongCungLoaiVanHien()
    {
        _rig.SeedBooking("BK-2026-00011");   // Loai 1, chưa xếp: cùng khách đang ở giữ hết hai phòng của loại
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));

        var result = await _rig.Request(clock: At(15)).Service.GetMoveRooms(stay);

        result.Data!.Rooms.Select(x => x.Code).Should().Contain("102", "đổi trong cùng loại đang đếm không làm loại giữ thêm ⇒ danh sách KHÔNG lọc loại đó (lệnh ghi cũng cho đổi)");
    }

    [Fact]
    public async Task PhongDoiDuoc_NhieuLoaiKhac_ChiAnLoaiHetCho_RongViTonThiBaoCauRieng()
    {
        var deluxe = _rig.Base.SeedRoomType(1, "DL", "Deluxe");
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, deluxe, "801");
        BookedSuite("BK-2026-00011", X.AddHours(14), X.AddDays(2).AddHours(12));
        BookedSuite("BK-2026-00012", X.AddHours(14), X.AddDays(2).AddHours(12));
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));

        var mixed = await _rig.Request(clock: At(15)).Service.GetMoveRooms(stay);
        mixed.Data!.Rooms.Select(x => x.Code).Should().BeEquivalentTo(["102", "801"], "Suite hết chỗ bị ẩn; Deluxe còn chỗ và phòng cùng loại vẫn hiện");
        mixed.Data.Message.Should().BeNull();

        // Chỉ còn phòng trống của loại đã hết chỗ ⇒ danh sách rỗng VÌ Tồn: câu riêng, không nói «không còn phòng trống»
        _rig.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Code IN ('102', '801') AND HotelId = 1");
        var empty = await _rig.Request(clock: At(15)).Service.GetMoveRooms(stay);
        empty.Data!.Rooms.Should().BeEmpty();
        empty.Data.Message.Should().Be(ReservationEditRules.MsgMoveTypesSoldOut);
    }

    [Fact]
    public async Task PhongDoiDuoc_DemDon_TinhDungMotLan()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET CleaningBufferMinutes = 120 WHERE Id = 1");
        CheckedIn("BK-2026-00021", _room902, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12), typeId: _suite);
        var booked = BookedSuite("BK-2026-00011", X.AddHours(15), X.AddDays(2).AddHours(12));   // nhận 15:00: SAU 12:00 + 2 giờ đệm ⇒ không chồng
        var stay = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));

        var free = await _rig.Request(clock: At(9)).Service.GetMoveRooms(stay);
        free.Data!.Rooms.Select(x => x.Code).Should().Contain("901", "khoảng chiếm tới 14:00 (đệm cộng MỘT lần); cộng hai lần thành 16:00 thì chồng đơn nhận 15:00 và ẩn oan");

        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckInTime = '{ReservationRig.Text(X.AddHours(13))}' WHERE Id = {booked}");   // nhận 13:00: trong phần đệm
        var held = await _rig.Request(clock: At(9)).Service.GetMoveRooms(stay);
        held.Data!.Rooms.Select(x => x.Code).Should().NotContain("901", "đơn nhận 13:00 nằm trong phần đệm dọn của khách cần đổi");
    }

    public void Dispose() => _rig.Dispose();
}
