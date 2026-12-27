using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// ĐỔI 2026-12-04 theo dev (Reservation decisions #107, review lần 2 của #106) — «QUÁ HẠN» theo GIỜ NGHIỆP VỤ: phòng-đơn Checkin quá hạn ⇔ giờ trả dự kiến &lt; giờ nghiệp vụ hiện tại
/// (ngày hệ thống + giờ đồng hồ — <see cref="IReservationAvailability.BusinessNow"/>), thay «ngày trả ≤ ngày hệ thống» (#102 / #104 / #106 mục 5). Đồng hồ được TIÊM vào VW-02 của rig
/// (<see cref="ReservationRig.Request"/> tham số <c>clock</c>) ⇒ test điều khiển được giờ. Rig: loại «Loai 1» hai phòng 101 / 102, ngày hệ thống X = 21/11/2026, giờ chuẩn 14:00 / 12:00.
/// Mục 1 (a)–(d): Phòng trống / Xếp phòng / Tồn theo đêm / gia hạn; mục 2: hoàn tác Check-out kiểm INV-15 trên khoảng SẼ chiếm; mục 3: hoàn tác Check-out kiểm Tồn (HET_PHONG);
/// mục 4: khách thuê GIỜ ở quá giờ giữ PHÒNG THẬT, Tồn không đổi. Đột biến chạy trên BẢN SAO ngoài cây git (scratchpad) — xem báo cáo đợt #107.
/// </summary>
public sealed class ReservationOverdueBusinessTimeTests : IDisposable
{
    private const string Today = "2026-11-21";
    private static readonly DateTime X = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public ReservationOverdueBusinessTimeTests() => _rig.Base.Execute("UPDATE \"Hotel\" SET CleaningBufferMinutes = 30 WHERE Id = 1");

    /// <summary>Đồng hồ cố định: ngày X lúc <paramref name="hour"/>:<paramref name="minute"/> ⇒ giờ nghiệp vụ = X + giờ đó (ngày đồng hồ = ngày hệ thống).</summary>
    private static Func<DateTime> At(int hour, int minute = 0) => () => X.AddHours(hour).AddMinutes(minute);

    /// <summary>Phòng-đơn Checkin ở <paramref name="roomId"/> từ <paramref name="checkIn"/> tới giờ trả DỰ KIẾN <paramref name="checkOut"/> (chưa Check-out). Trả Id phòng-đơn.</summary>
    private int CheckedIn(string reference, int roomId, DateTime checkIn, DateTime checkOut, ERentalType rental = ERentalType.Day)
    {
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: checkIn);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, RentalType = {(int)rental}, ActualCheckInTime = '{ReservationRig.Text(checkIn)}', StatusDateSystem = '{checkIn:yyyy-MM-dd}', "
            + $"CheckOutTime = '{ReservationRig.Text(checkOut)}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3, RentalType = {(int)rental} WHERE Id = {reservation}");
        return room;
    }

    /// <summary>Phòng-đơn Booked (chưa / đã xếp phòng) [<paramref name="checkIn"/>, <paramref name="checkOut"/>). Trả Id phòng-đơn.</summary>
    private int Booked(string reference, int? roomId, DateTime checkIn, DateTime checkOut)
    {
        var (_, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: checkIn);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckOutTime = '{ReservationRig.Text(checkOut)}' WHERE Id = {room}");
        return room;
    }

    /// <summary>Phòng-đơn ĐÃ Check-out HÔM NAY ở <paramref name="roomId"/> (giờ trả dự kiến X 12:00, rời thực X 08:30) — đối tượng của hoàn tác Check-out.</summary>
    private int CheckedOutToday(string reference, int roomId)
    {
        var start = X.AddDays(-1).AddHours(14);
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: start, days: 1);   // trả dự kiến X 12:00
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4, StatusDateSystem = '{Today}', PrevStatusDateSystem = '2026-11-20', StatusChangedAt = '{ReservationRig.Text(AppClock.Now.AddMinutes(-5))}', "
            + $"ActualCheckInTime = '{ReservationRig.Text(start)}', ActualCheckOutTime = '{ReservationRig.Text(X.AddHours(8).AddMinutes(30))}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 4 WHERE Id = {reservation}");
        for (var night = start.Date; night < X; night = night.AddDays(1))
            _rig.SeedPrice(room, night, 0, physicalRoom: roomId, status: 4);
        return room;
    }

    private static UndoReservationRoomCommand UndoOut(int room, int roomId, string requestId) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkout, ExpectedRoomId = roomId, ExpectedDate = Today, Reason = "khách quay lại", RequestId = requestId,
    };

    private async Task<int> HeldNightX(Func<DateTime> clock)
        => (await _rig.Request(clock: clock).Availability.GetNightlyAsync(_rig.Type, X, X.AddDays(1))).Single().HeldRooms;

    private long Status(int room) => _rig.Base.Count($"SELECT Status FROM \"ReservationRoom\" WHERE Id = {room}");

    // ─────────────── Mục 1 (a): 08:00 — khách trả HÔM NAY 12:00 chưa quá hạn ───────────────

    [Fact]
    public async Task A_Luc8h_KhachTraHomNay12h_ChuaQuaHan_PhongTrongCo101_XepDuoc_TonDemXTinh101Trong()
    {
        CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));   // A ở 101, trả dự kiến X 12:00

        (await HeldNightX(At(8))).Should().Be(0, "08:00 A chưa quá hạn ⇒ đêm X: 101 trống (bán được cho đêm nay) — RoomPlan / dashboard / báo cáo đọc cùng hàm");

        var c = Booked("BK-2026-00002", null, X.AddHours(14), X.AddDays(1).AddHours(12));   // C nhận X 14:00 (sau 12:00 + đệm 30')
        var r = _rig.Request(clock: At(8));
        var empty = await r.Service.GetEmptyRooms(c);
        empty.Status.Should().BeTrue(empty.Message);
        empty.Data.Rooms.Select(x => x.Code).Should().Contain("101", "A chiếm [nhận, 12:00 + đệm) như phòng của đơn thường (#107 mục 1)");

        var assign = await r.Service.AssignRoom(new AssignRoomCommand { ReservationRoomId = c, RoomId = _rig.Room101, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "ov-a" });
        assign.Status.Should().BeTrue(r.Errors + assign.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {c} AND RoomId = {_rig.Room101}").Should().Be(1);
    }

    // ─────────────── Mục 1 (b): 13:00 — đã quá giờ trả, chưa Check-out ───────────────

    [Fact]
    public async Task B_Luc13h_ChuaCheckout_QuaHan_101BanToiHetNgay_XepErrRoom_TonDemXTru101()
    {
        CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));

        (await HeldNightX(At(13))).Should().Be(1, "13:00 A quá hạn ⇒ giữ đêm X (#102 mục 2 — giữ hành vi)");

        var c = Booked("BK-2026-00002", null, X.AddHours(14), X.AddDays(1).AddHours(12));
        var r = _rig.Request(clock: At(13));
        (await r.Service.GetEmptyRooms(c)).Data.Rooms.Select(x => x.Code).Should().Equal(["102"], "101 bận tới hết ngày hệ thống");

        var assign = await r.Service.AssignRoom(new AssignRoomCommand { ReservationRoomId = c, RoomId = _rig.Room101, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "ov-b" });
        assign.Data.ResultCode.Should().Be(ReservationRules.CodeErrRoom);
        assign.Message.Should().Contain("BK-2026-00001");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {c} AND RoomId IS NULL").Should().Be(1, "không ghi");
    }

    // ─────────────── Mục 1 (c): khách đã xếp sẵn vào phòng đó vẫn gia hạn được ───────────────

    [Fact]
    public async Task C_Luc8h_KhachDaXep101TuHomQua_GiaHanNgayTra_ThanhCong_Luc13hThiBiChanTheoLuatQuaHan()
    {
        CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));
        var b = Booked("BK-2026-00002", _rig.Room101, X.AddHours(14), X.AddDays(1).AddHours(12));   // B xếp 101 từ hôm qua, nhận X 14:00
        EditReservationRoomCommand Extend(string requestId) => new()
        {
            ReservationRoomId = b, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, CheckInTime = X.AddHours(14), CheckOutTime = X.AddDays(2).AddHours(12),
            Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false, RoomId = _rig.Room101, RequestId = requestId,
        };

        // 13:00 (A quá hạn giữ 101 tới 0:00 X+1, chồng B từ 14:00) ⇒ INV-15 chặn — chạy TRƯỚC để ca 08:00 không bị lưu trùng RequestId
        var late = await _rig.Request(clock: At(13)).Service.EditRoom(Extend("ov-c13"), false);
        late.Data.ResultCode.Should().Be(ReservationRules.CodeErrRoom, "luật mục 1 áp đồng nhất: 13:00 phòng 101 còn khách quá hạn");

        var r = _rig.Request(clock: At(8));
        var ok = await r.Service.EditRoom(Extend("ov-c8"), false);
        ok.Status.Should().BeTrue(r.Errors + ok.Message + " — 08:00 A chưa quá hạn (trước #107: A «trả hôm nay» bị coi là quá hạn ⇒ ERR-ROOM)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {b} AND CheckOutTime = '{ReservationRig.Text(X.AddDays(2).AddHours(12))}'").Should().Be(1);
    }

    // ─────────────── Mục 1 (d): ngày trả < ngày hệ thống ⇒ như (b) dù mới 08:00 ───────────────

    [Fact]
    public async Task D_NgayTraTruocNgayHeThong_Luc8h_VanQuaHan_NhuLuc13h()
    {
        CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-2).AddHours(14), X.AddDays(-1).AddHours(12));   // trả dự kiến X−1 12:00

        (await HeldNightX(At(8))).Should().Be(1);
        var c = Booked("BK-2026-00002", null, X.AddHours(14), X.AddDays(1).AddHours(12));
        var r = _rig.Request(clock: At(8));
        (await r.Service.GetEmptyRooms(c)).Data.Rooms.Select(x => x.Code).Should().Equal(["102"]);
        (await r.Service.AssignRoom(new AssignRoomCommand { ReservationRoomId = c, RoomId = _rig.Room101, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "ov-d" }))
            .Data.ResultCode.Should().Be(ReservationRules.CodeErrRoom);
    }

    // ─────────────── Mục 2: hoàn tác Check-out — INV-15 trên khoảng SẼ chiếm sau hoàn tác ───────────────

    [Fact]
    public async Task HoanTacCheckout_Luc13h_SeQuaHan_ChongKhachNhan14h_Chan_Luc9hThiDuoc()
    {
        var a = CheckedOutToday("BK-2026-00001", _rig.Room101);
        Booked("BK-2026-00002", _rig.Room101, X.AddHours(14), X.AddDays(1).AddHours(12));   // B xếp 101 nhận X 14:00

        var blocked = await _rig.Request(clock: At(13)).Service.UndoCheckOut(UndoOut(a, _rig.Room101, "uo-13"));
        // Mã của điều kiện (3) R-06-14-5 là GATE_BLOCKED (ERR-ROOM chỉ khi vỡ chỉ mục duy nhất — R-06-14-9); câu nêu đơn đang giữ.
        blocked.Data.ResultCode.Should().Be("GATE_BLOCKED");
        blocked.Message.Should().Be(ReservationUndoRules.MsgRoomHeld("101", "BK-2026-00002"), "13:00 > 12:00 ⇒ A quay lại sẽ QUÁ HẠN, giữ 101 tới 0:00 X+1, chồng B (trước #107: kiểm [nhận, 12:00) ⇒ lọt)");
        Status(a).Should().Be((long)EReservationRoomStatus.Checkout);
        (await _rig.Request(clock: At(13)).Service.GetUndoPrecheck(a)).Data.BlockCode.Should().Be("GATE_BLOCKED", "hộp xem trước cùng luật");

        var r = _rig.Request(clock: At(9));
        var ok = await r.Service.UndoCheckOut(UndoOut(a, _rig.Room101, "uo-9"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message + " — 09:00 chưa quá hạn: A chiếm tới 12:00 + 30' < 14:00");
        Status(a).Should().Be((long)EReservationRoomStatus.Checkin);
    }

    // ─────────────── Mục 3: hoàn tác Check-out — Tồn (HET_PHONG) ───────────────

    [Fact]
    public async Task HoanTacCheckout_Luc13h_LoaiHetPhongDemX_HetPhong_KhongGhi_KhoaTonTruocKhiDoc()
    {
        var a = CheckedOutToday("BK-2026-00001", _rig.Room101);
        CheckedIn("BK-2026-00003", _rig.Room102, X.AddDays(-1).AddHours(14), X.AddDays(2).AddHours(12));   // D ở 102 qua đêm X
        Booked("BK-2026-00002", null, X.AddHours(14), X.AddDays(1).AddHours(12));                          // C đã mua phòng CÒN LẠI của đêm X (chưa xếp ⇒ không vướng INV-15)
        var before = (_rig.Logs(), _rig.Requests(), _rig.Prices());

        var r = _rig.Request(clock: At(13));
        var result = await r.Service.UndoCheckOut(UndoOut(a, _rig.Room101, "uo-s13"));

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be(ReservationRules.CodeNoRooms, "A quay lại sẽ quá hạn ⇒ giữ đêm X ⇒ 3 phòng / 2 phòng lúc 14:00");
        result.Field.Should().BeNull("hoàn tác không có ô gắn lỗi");
        Status(a).Should().Be((long)EReservationRoomStatus.Checkout);
        (_rig.Logs(), _rig.Requests(), _rig.Prices()).Should().Be(before, "không ghi gì, không lưu theo RequestId");
        var lockAt = r.Journal.FindIndex(x => x.StartsWith("availability:", StringComparison.Ordinal));
        lockAt.Should().BeGreaterThan(-1, "applock tồn (A-109)");
        lockAt.Should().BeLessThan(r.Journal.IndexOf("stock-read"), "khoá tồn TRƯỚC khi đọc Tồn");
        (await _rig.Request(clock: At(13)).Service.GetUndoPrecheck(a)).Data.BlockCode.Should().Be(ReservationRules.CodeNoRooms, "hộp xem trước cùng luật");

        var morning = _rig.Request(clock: At(9));
        var ok = await morning.Service.UndoCheckOut(UndoOut(a, _rig.Room101, "uo-s9"));
        ok.Status.Should().BeTrue(morning.Errors + ok.Message + " — 09:00: A chỉ chiếm tới 12:30, C nhận 14:00 ⇒ đủ phòng");
    }

    // ─────────────── Mục 4: thuê GIỜ ở quá giờ giữ PHÒNG THẬT, Tồn không đổi ───────────────

    [Fact]
    public async Task ThueGio_11h13h_Luc15hChuaRa_PhongTrongKhongCo101_XepErrRoom_TonLoaiKhongDoi()
    {
        CheckedIn("BK-2026-00001", _rig.Room101, X.AddHours(11), X.AddHours(13), ERentalType.Hour);   // A thuê giờ 11–13h ở 101
        var c = Booked("BK-2026-00002", null, X.AddHours(16), X.AddDays(1).AddHours(12));              // C nhận X 16:00

        var noon = await _rig.Request(clock: At(12)).Service.GetEmptyRooms(c);
        noon.Data.Rooms.Select(x => x.Code).Should().Contain("101", "12:00 còn trong giờ thuê ⇒ A chỉ chiếm tới 13:00 + đệm");

        var r = _rig.Request(clock: At(15));
        var late = await r.Service.GetEmptyRooms(c);
        late.Data.Rooms.Select(x => x.Code).Should().Equal(["102"], "15:00 A chưa ra (quá giờ) ⇒ 101 bận tới hết ngày hệ thống (#107 mục 4 — trước: thuê giờ quá giờ coi như phòng trống)");
        late.Data.Available.Should().Be(noon.Data.Available, "Tồn loại KHÔNG đổi — thuê giờ không chiếm Tồn (#95.1)");
        (await HeldNightX(At(15))).Should().Be(await HeldNightX(At(12)), "Tồn theo đêm không đổi");
        (await r.Service.AssignRoom(new AssignRoomCommand { ReservationRoomId = c, RoomId = _rig.Room101, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "ov-h" }))
            .Data.ResultCode.Should().Be(ReservationRules.CodeErrRoom);
    }

    // ─────────────── Review lần 3 (đợt #107, decisions #108): EditRoom đọc giờ nghiệp vụ MỘT lần ───────────────

    [Fact]
    public async Task GiaHan_DongHoNhayQuaGioTraGiuaHaiLanDoc_KhongHetPhongOan()
    {
        // A ở 101, dự kiến trả X 12:00; D ở 102 qua nhiều đêm (giữ phòng còn lại của loại). Gia hạn A tới X+1 12:00 ⇒ phần THÊM [X 12:30, X+1 12:30) chỉ cần lại chính phòng của A ⇒ đủ.
        // Đồng hồ giả: lần đọc ĐẦU 11:59 (A chưa quá hạn), MỌI lần sau 12:01 (A quá hạn). Trước khi sửa: phần cũ (HeldSpan) đọc 11:59 ⇒ A giữ tới 12:30, còn quét Tồn đọc LẠI 12:01 ⇒ A giữ
        // tới 0:00 X+1 ⇒ lúc 12:30 đếm A + D + nhu cầu = 3 > 2 phòng ⇒ HET_PHONG oan. Sau khi sửa: một mốc cho cả hai ⇒ đủ phòng ở cả mốc 11:59 lẫn 12:01.
        var a = CheckedIn("BK-2026-00001", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));
        CheckedIn("BK-2026-00003", _rig.Room102, X.AddDays(-1).AddHours(14), X.AddDays(3).AddHours(12));
        var reads = 0;
        DateTime Flip() => reads++ == 0 ? X.AddHours(11).AddMinutes(59) : X.AddHours(12).AddMinutes(1);
        var r = _rig.Request(clock: Flip);

        var result = await r.Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = a, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedDate = Today, CheckInTime = X.AddDays(-1).AddHours(14), CheckOutTime = X.AddDays(1).AddHours(12),
            Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false, RoomId = _rig.Room101, RequestId = "ov-flip",
        }, false);

        result.Status.Should().BeTrue(r.Errors + result.Message + " — phần cũ của A và quét Tồn phải cùng MỘT mốc giờ nghiệp vụ");
        result.Data.ResultCode.Should().NotBe(ReservationRules.CodeNoRooms);
        reads.Should().Be(1, "EditRoom đọc đồng hồ của VW-02 đúng MỘT lần — phần cũ (HeldSpan) và quét Tồn cùng mốc (review lần 4, decisions #109 B1)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {a} AND CheckOutTime = '{ReservationRig.Text(X.AddDays(1).AddHours(12))}'").Should().Be(1);
    }

    // ─────────────── Review lần 4 (đợt #108, decisions #109 W5): UndoCheckOut đọc giờ nghiệp vụ MỘT lần ───────────────

    [Fact]
    public async Task HoanTacCheckout_DongHoNhayQuaGioTraGiuaHaiLanDoc_MotMoc_KhongHetPhongOan()
    {
        // A đã Check-out sớm hôm nay ở 101 (giờ trả DỰ KIẾN X 15:00 ⇒ hoàn tác không quá hạn ở cả 11:59 lẫn 12:01); D ở 102 dự kiến trả X 12:00 (chưa Check-out);
        // C mua phòng còn lại từ X 13:00 (chưa xếp ⇒ không vướng INV-15). Loại có 2 phòng. Đồng hồ giả: lần đọc ĐẦU 11:59, MỌI lần sau 12:01.
        // Một mốc 11:59 cho cả khoảng SẼ chiếm và quét Tồn: D giữ tới 12:30 ⇒ lúc 13:00 chỉ A + C = 2 ⇒ đủ. Trước khi sửa: quét Tồn đọc LẠI 12:01 ⇒ D quá hạn, giữ tới 0:00 X+1
        // ⇒ lúc 13:00 đếm A + D + C = 3 > 2 ⇒ HET_PHONG trên một quyết định trộn hai mốc (khoảng của A theo 11:59, Tồn theo 12:01).
        var a = CheckedOutToday("BK-2026-00001", _rig.Room101);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckOutTime = '{ReservationRig.Text(X.AddHours(15))}' WHERE Id = {a}");
        CheckedIn("BK-2026-00003", _rig.Room102, X.AddDays(-1).AddHours(14), X.AddHours(12));
        Booked("BK-2026-00002", null, X.AddHours(13), X.AddDays(1).AddHours(12));
        var reads = 0;
        DateTime Flip() => reads++ == 0 ? X.AddHours(11).AddMinutes(59) : X.AddHours(12).AddMinutes(1);
        var r = _rig.Request(clock: Flip);

        var result = await r.Service.UndoCheckOut(UndoOut(a, _rig.Room101, "uo-flip"));

        result.Status.Should().BeTrue(r.Errors + result.Message + " — khoảng sẽ chiếm của A và quét Tồn phải cùng MỘT mốc giờ nghiệp vụ");
        result.Data.ResultCode.Should().NotBe(ReservationRules.CodeNoRooms);
        reads.Should().Be(1, "UndoCheckOut đọc đồng hồ của VW-02 đúng MỘT lần (khoảng sẽ chiếm + quét Tồn dùng chung mốc)");
        Status(a).Should().Be((long)EReservationRoomStatus.Checkin);
    }

    // ─────────────── Review lần 5 (đợt #109, decisions #110 C3): XEM TRƯỚC hoàn tác Check-out (GetUndoPrecheck) cũng đọc giờ nghiệp vụ MỘT lần ───────────────

    [Fact]
    public async Task XemTruocHoanTacCheckout_DongHoNhayQuaGioTraGiuaHaiLanDoc_MotMoc_KhongBaoHetPhongOan()
    {
        // CÙNG bối cảnh ca HoanTacCheckout_DongHoNhayQuaGioTraGiuaHaiLanDoc_MotMoc_KhongHetPhongOan: A Check-out sớm hôm nay ở 101 (giờ trả dự kiến X 15:00), D ở 102 dự kiến trả X 12:00,
        // C mua phòng còn lại từ X 13:00 (chưa xếp); loại có 2 phòng. Đồng hồ giả: lần đọc ĐẦU 11:59, MỌI lần sau 12:01. Hộp xem trước phải ra CÙNG kết luận với lệnh: một mốc 11:59
        // cho khoảng sẽ chiếm + quét Tồn ⇒ không chặn. Đọc giờ hai lần (khoảng theo 11:59, Tồn theo 12:01 ⇒ D quá hạn giữ tới 0:00 X+1) ⇒ hộp báo HET_PHONG oan trong khi lệnh vẫn qua.
        var a = CheckedOutToday("BK-2026-00001", _rig.Room101);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckOutTime = '{ReservationRig.Text(X.AddHours(15))}' WHERE Id = {a}");
        CheckedIn("BK-2026-00003", _rig.Room102, X.AddDays(-1).AddHours(14), X.AddHours(12));
        Booked("BK-2026-00002", null, X.AddHours(13), X.AddDays(1).AddHours(12));
        var reads = 0;
        DateTime Flip() => reads++ == 0 ? X.AddHours(11).AddMinutes(59) : X.AddHours(12).AddMinutes(1);
        var r = _rig.Request(clock: Flip);

        var precheck = await r.Service.GetUndoPrecheck(a);

        precheck.Status.Should().BeTrue(r.Errors + precheck.Message);
        precheck.Data.BlockCode.Should().NotBe(ReservationRules.CodeNoRooms, precheck.Data.BlockMessage + " — khoảng sẽ chiếm của A và quét Tồn phải cùng MỘT mốc giờ nghiệp vụ");
        precheck.Data.BlockCode.Should().BeNull(precheck.Data.BlockMessage + " — xem trước cùng kết luận với lệnh UndoCheckOut (cùng bối cảnh, lệnh qua)");
        reads.Should().Be(1, "GetUndoPrecheck đọc đồng hồ của VW-02 đúng MỘT lần (#109 W5 — như lệnh)");
    }

    // ─────────────── Review lần 6 (đợt #116 W3): INV-15 (FindConflictAsync) của hoàn tác dùng CÙNG mốc giờ nghiệp vụ nơi gọi đã đọc ───────────────

    /// <summary>
    /// Bối cảnh W3: A (đã Check-out hôm nay ở 101) dựng giờ nhận X 14:00 → trả dự kiến X+1 12:00 (hoàn tác không quá hạn ở cả 11:59 lẫn 12:01); E Checkin ở CÙNG phòng 101
    /// trả dự kiến X 12:00 (chưa Check-out). Mốc 11:59: E giữ 101 tới 12:30 ⇒ không chồng A từ 14:00. Mốc 12:01: E quá hạn, giữ 101 tới 0:00 X+1 ⇒ chồng A.
    /// Bối cảnh dựng tay (A nhận sau giờ trả của E) để lộ đường đọc đồng hồ LẦN HAI trong FindConflictAsync. Hai phòng-đơn Checkin cùng phòng là điều chỉ mục duy nhất (RoomId, Checkin)
    /// chặn ở lần GHI — nên ca LỆNH chỉ đo phần KIỂM (một mốc, không GATE_BLOCKED oan); ca XEM TRƯỚC đo trọn kết luận.
    /// </summary>
    private int CheckedOutBehindCheckin()
    {
        var a = CheckedOutToday("BK-2026-00001", _rig.Room101);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckInTime = '{ReservationRig.Text(X.AddHours(14))}', CheckOutTime = '{ReservationRig.Text(X.AddDays(1).AddHours(12))}' WHERE Id = {a}");
        CheckedIn("BK-2026-00003", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));
        return a;
    }

    [Fact]
    public async Task W3_XemTruocHoanTacCheckout_DongHoNhayGiuaHaiLanDoc_Inv15CungMoc_KhongChanOan()
    {
        // Đồng hồ giả: lần đọc ĐẦU 11:59, MỌI lần sau 12:01. Trước #116: precheckNow = 11:59 (khoảng sẽ chiếm + Tồn) nhưng FindConflictAsync đọc LẠI 12:01 ⇒ E quá hạn ⇒ GATE_BLOCKED oan.
        var a = CheckedOutBehindCheckin();
        var reads = 0;
        DateTime Flip() => reads++ == 0 ? X.AddHours(11).AddMinutes(59) : X.AddHours(12).AddMinutes(1);
        var r = _rig.Request(clock: Flip);

        var precheck = await r.Service.GetUndoPrecheck(a);

        precheck.Status.Should().BeTrue(r.Errors + precheck.Message);
        precheck.Data.BlockCode.Should().BeNull(precheck.Data.BlockMessage + " — INV-15 phải dùng CÙNG mốc precheckNow với khoảng sẽ chiếm và quét Tồn");
        reads.Should().Be(1, "GetUndoPrecheck (UndoCheckOut) đọc đồng hồ của VW-02 đúng MỘT lần — kể cả INV-15 (#116 W3)");
    }

    [Fact]
    public async Task W3_HoanTacCheckout_DongHoNhayGiuaHaiLanDoc_Inv15CungMoc_KhongChanOan()
    {
        var a = CheckedOutBehindCheckin();
        var reads = 0;
        DateTime Flip() => reads++ == 0 ? X.AddHours(11).AddMinutes(59) : X.AddHours(12).AddMinutes(1);
        var r = _rig.Request(clock: Flip);

        var result = await r.Service.UndoCheckOut(UndoOut(a, _rig.Room101, "uo-w3"));

        // Trước #116: businessNow = 11:59 (khoảng sẽ chiếm + Tồn) nhưng FindConflictAsync đọc LẠI 12:01 ⇒ E quá hạn ⇒ GATE_BLOCKED MsgRoomHeld (hai mốc trong một lệnh).
        // Sau #116: INV-15 cùng mốc 11:59 ⇒ qua kiểm; lần ghi gặp chỉ mục duy nhất Checkin của phòng (chốt cuối R-06-14-9 — do bối cảnh dựng tay, không phải điều đang đo).
        (result.Data?.ResultCode).Should().NotBe(ReservationUndoRules.CodeGateBlocked, result.Message + " — INV-15 phải dùng CÙNG mốc businessNow với khoảng sẽ chiếm và quét Tồn");
        result.Message.Should().NotContain("phòng của đơn khác giữ", "không phải câu MsgRoomHeld của INV-15");
        reads.Should().Be(1, "UndoCheckOut đọc đồng hồ của VW-02 đúng MỘT lần — kể cả INV-15 (#116 W3)");
    }

    [Fact]
    public async Task W3_HoanTacHuy_XemTruocVaLenh_MotMoc_KhongCanhBaoBoGanOan()
    {
        // A Huỷ hôm nay ở 101 [X 14:00, X+1 12:00); E Checkin ở 101 trả dự kiến X 12:00. Một mốc 11:59 ⇒ E giữ 101 tới 12:30 ⇒ A giữ lại 101, không cảnh báo bỏ gán.
        // Trước #116: quét Tồn đọc 11:59, FindConflictAsync đọc LẠI 12:01 ⇒ E quá hạn ⇒ cảnh báo + bỏ gán phòng oan (hai mốc trong một quyết định).
        var (reservation, a) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101, checkIn: X.AddHours(14), days: 1);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2, StatusDateSystem = '{Today}', StatusChangedAt = '{ReservationRig.Text(AppClock.Now.AddMinutes(-5))}' WHERE Id = {a}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 2 WHERE Id = {reservation}");
        CheckedIn("BK-2026-00003", _rig.Room101, X.AddDays(-1).AddHours(14), X.AddHours(12));
        var reads = 0;
        DateTime Flip() => reads++ == 0 ? X.AddHours(11).AddMinutes(59) : X.AddHours(12).AddMinutes(1);

        var precheck = await _rig.Request(clock: Flip).Service.GetUndoPrecheck(a);
        precheck.Status.Should().BeTrue(precheck.Message);
        precheck.Data.BlockCode.Should().BeNull(precheck.Data.BlockMessage);
        precheck.Data.Warnings.Should().BeEmpty("một mốc 11:59 ⇒ phòng 101 không bị giữ");
        reads.Should().Be(1, "GetUndoPrecheck (UndoCancel) đọc đồng hồ đúng MỘT lần (#116 W3)");

        reads = 0;
        var r = _rig.Request(clock: Flip);
        var result = await r.Service.UndoCancel(new UndoReservationRoomCommand
        {
            ReservationRoomId = a, ExpectedStatus = EReservationRoomStatus.Cancel, ExpectedDate = Today, Reason = "khách đổi ý", RequestId = "uc-w3",
        });
        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.Warnings.Should().BeEmpty("một mốc ⇒ không bỏ gán phòng oan");
        result.Data.RoomId.Should().Be(_rig.Room101);
        reads.Should().Be(1, "UndoCancel đọc đồng hồ đúng MỘT lần (#116 W3)");
    }

    public void Dispose() => _rig.Dispose();
}
