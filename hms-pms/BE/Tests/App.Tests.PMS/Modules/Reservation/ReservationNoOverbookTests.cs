using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// DEV CHỐT 2026-12-04 — KHÔNG CHO ĐẶT VƯỢT («phòng nào không đủ thì KHÔNG THỂ tạo đơn được»; decisions #95, R-06-02-8 / R-06-04-12 / -15 / -20 / R-06-15-8 ĐỔI): số phòng mỗi (loại phòng, đêm) cộng dồn
/// mọi dòng KHÔNG vượt Tồn THẬT ở BẤT KỲ đêm nào, kiểm DƯỚI khoá tồn; thiếu ⇒ <c>HET_PHONG</c> theo dòng (ô + câu «Loại [tên] chỉ còn n phòng trống từ dd/MM đến dd/MM»), KHÔNG ghi gì; CF-16 không còn nới.
/// Rig: loại «Loai 1» có HAI phòng (101, 102) ở khách sạn 1, ngày hệ thống 21/11/2026.
/// Đột biến đã chạy 2026-12-04 trên BẢN SAO ngoài cây git (lessons #3), 6 / 6 ĐỎ: (M1) bỏ chặn ở Tạo đơn (<c>shortages.Count &lt; 0</c>) ⇒ 12 ca đỏ gồm <c>TaoDon_*</c>, <c>CF16_*</c> ×4, <c>HaiLenhDua…</c>,
/// <c>TaoDonTheoPhong…</c>, ReviewFix <c>HaiDongCungLoai…</c> / <c>MotDong…</c>; (M2) StockCheckAsync luôn null ⇒ 8 ca: <c>ThemPhong…</c>, <c>GiaHan…</c> ×3, <c>DoiLoaiPhong…</c>, Undo ×3;
/// (M3) lấy khoá tồn SAU khi đọc Tồn ở Tạo đơn ⇒ <c>HaiLenhDua…</c> + ReviewFix <c>KhoaTruocKhiDocTon…</c>; (M4) chỉ so đêm ĐẦU ⇒ <c>TaoDon_ThieuOMotDemGiua…</c>;
/// (M5) đổi ngày chỉ kiểm phòng-đơn CHƯA có phòng (luật cũ) ⇒ <c>GiaHan_PhongDaXep…</c> + <c>GiaHan_Checkin…</c>; (M6) hoàn tác Huỷ chỉ kiểm phòng-đơn chưa có phòng ⇒ Undo <c>UndoCancel_CoPhong…</c>.
/// #95.1 (dev 2026-12-04: thuê GIỜ không chiếm Tồn) — 2 / 2 ĐỎ: (M7) VW-02 đếm lại phòng-đơn thuê giờ ⇒ <c>ThueGio_BookedVaCheckin…</c>, <c>ThueNgay_DungHetTon…</c>, ReviewFix <c>TonTheoDem…</c>, RoomPlan
/// <c>KhoiChuaGanPhong…</c>; (M8) StockNights không bỏ thuê giờ ⇒ <c>TaoDonThueGio…</c>, <c>ThemPhongThueGio…</c>.
/// </summary>
public sealed class ReservationNoOverbookTests : IDisposable
{
    private const string Today = "2026-11-21";
    private readonly ReservationRig _rig = new();

    /// <summary>Không có dòng nào được ghi bởi lệnh bị chặn (so với số đếm trước lệnh).</summary>
    private void NothingWritten((long Reservations, long Rooms, long Prices, long Requests, long Logs, long Transactions) before)
    {
        _rig.Reservations().Should().Be(before.Reservations, "HET_PHONG trả về TRƯỚC lần ghi đầu (lessons #26)");
        _rig.ReservationRooms().Should().Be(before.Rooms);
        _rig.Prices().Should().Be(before.Prices);
        _rig.Requests().Should().Be(before.Requests, "chỉ OK được lưu theo RequestId");
        _rig.Logs().Should().Be(before.Logs);
        _rig.Transactions().Should().Be(before.Transactions);
    }

    private (long, long, long, long, long, long) Counts() => (_rig.Reservations(), _rig.ReservationRooms(), _rig.Prices(), _rig.Requests(), _rig.Logs(), _rig.Transactions());

    // ─────────────── Tạo đơn theo loại ───────────────

    [Fact]
    public async Task TaoDon_VuotMotPhong_HetPhong_TheoDong_KhongGhiGi()
    {
        var before = Counts();
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(_rig.Create(rooms: 3), true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be(ReservationRules.CodeNoRooms).And.Be("HET_PHONG");
        result.Field.Should().Be("Lines[0].Count", "lỗi gắn đúng ô Số phòng của dòng");
        result.Message.Should().Be("Loại Loai 1 chỉ còn 2 phòng trống từ 21/11 đến 23/11");
        var shortage = result.Data.StockShortages.Should().ContainSingle().Subject;
        shortage.LineIndex.Should().Be(0);
        shortage.Field.Should().Be("Lines[0].Count");
        shortage.RoomTypeId.Should().Be(_rig.Type);
        shortage.RoomTypeName.Should().Be("Loai 1");
        (shortage.Requested, shortage.Available).Should().Be((3, 2));
        (shortage.From, shortage.To).Should().Be((ReservationRig.Today, ReservationRig.Today.AddDays(2)));
        NothingWritten(before);
        r.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task TaoDon_DungBangSoTrong_Qua_KhongCanhBaoVuot_PhongCuoiHetThiChan()
    {
        var r = _rig.Request();
        var ok = await r.Service.CreateReservation(_rig.Create(rooms: 2), true);

        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        ok.Data.StockShortages.Should().BeNull();
        ok.Data.Warnings.Should().NotContain(x => x.Contains("Vượt"), "vượt Tồn không còn là cảnh báo");
        _rig.ReservationRooms().Should().Be(2);

        var before = Counts();
        var full = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 1, requestId: "req-2"), true);
        full.Data.ResultCode.Should().Be("HET_PHONG");
        full.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 21/11 đến 23/11");
        NothingWritten(before);
    }

    [Fact]
    public async Task TaoDon_ThieuOMotDemGiuaKhoang_Chan_DemDauConTrongVanQua()
    {
        // Đêm 22 đã hết (hai phòng-đơn chỉ ở đêm 22); đêm 21 và 23 còn đủ.
        _rig.SeedBooking("BK-2026-00001", checkIn: ReservationRig.Today.AddDays(1).AddHours(14), days: 1);
        _rig.SeedBooking("BK-2026-00002", checkIn: ReservationRig.Today.AddDays(1).AddHours(14), days: 1);
        var before = Counts();
        var result = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 1, nights: 3), true);

        result.Data.ResultCode.Should().Be("HET_PHONG", "thiếu ở MỘT đêm giữa khoảng là đủ để chặn");
        result.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 21/11 đến 24/11");
        result.Data.StockShortages!.Single().Requested.Should().Be(1);
        NothingWritten(before);

        var night21 = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 2, nights: 1, requestId: "req-2"), true);
        night21.Status.Should().BeTrue(night21.Message + " — đêm 21 còn đủ 2 phòng");
    }

    [Fact]
    public async Task TaoDon_HaiLoaiCungThieu_MoiLoaiMotMuc_TheoThuTuDong()
    {
        var typeB = _rig.Base.SeedRoomType(1, "LPB", "Loại B");
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, typeB, "B01");   // loại B có MỘT phòng
        var command = _rig.Create(rooms: 2);
        command.Lines![0].RoomTypeId = typeB;
        command.Lines.Add(new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 1 });
        command.Lines.Add(new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 2 });   // cùng loại với dòng 1: CỘNG DỒN 1 + 2 = 3 > 2
        var before = Counts();
        var result = await _rig.Request().Service.CreateReservation(command, true);

        result.Data.ResultCode.Should().Be("HET_PHONG");
        result.Field.Should().Be("Lines[0].Count");
        result.Data.StockShortages!.Select(x => (x.LineIndex, x.RoomTypeId, x.Requested, x.Available)).Should().Equal((0, typeB, 2, 1), (1, _rig.Type, 3, 2));
        result.Message.Should().Be("Loại Loại B chỉ còn 1 phòng trống từ 21/11 đến 23/11" + Environment.NewLine + "Loại Loai 1 chỉ còn 2 phòng trống từ 21/11 đến 23/11");
        NothingWritten(before);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(9999)]
    public async Task CF16_MoiGiaTri_KhongConChoVuot(int? overbookingLimit)
    {
        _rig.Base.Execute($"UPDATE \"Hotel\" SET OverbookingLimit = {(overbookingLimit is { } v ? v.ToString(System.Globalization.CultureInfo.InvariantCulture) : "NULL")} WHERE Id = 1");
        var before = Counts();
        var over = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 3), true);

        over.Data.ResultCode.Should().Be("HET_PHONG", "CF-16 không dùng theo dev 2026-12-04 — trống (không giới hạn) hay > 0 đều KHÔNG nới");
        NothingWritten(before);
        (await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 2, requestId: "req-2"), true)).Status.Should().BeTrue("đúng bằng Tồn vẫn qua");
    }

    [Fact]
    public async Task HaiLenhDuaPhongCuoi_ChiMotQua_KhoaTonTruocKhiDoc()
    {
        _rig.SeedBooking("BK-2026-00001");   // 1 / 2 phòng đã giữ ⇒ còn MỘT phòng cuối
        var a = _rig.Request();
        var winner = 0;
        a.Locks.OnAvailability = async () =>
        {
            // Lệnh B giữ khoá tồn trước và commit xong; A chỉ được cấp khoá SAU đó (applock nối tiếp hai lệnh) — B chạy trên CÙNG giao dịch nên A đọc thấy dòng của B.
            var b = await _rig.Request(join: a.Db.Database.CurrentTransaction).Service.CreateReservation(_rig.Create(requestId: "race-b"), true);
            b.Status.Should().BeTrue(b.Message);
            winner = b.Data.ReservationId;
        };

        var lost = await a.Service.CreateReservation(_rig.Create(requestId: "race-a"), true);

        lost.Status.Should().BeFalse("phòng cuối đã thuộc lệnh B");
        lost.Data.ResultCode.Should().Be("HET_PHONG");
        lost.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 21/11 đến 23/11");
        winner.Should().BeGreaterThan(0);
        _rig.Reservations().Should().Be(2, "đơn gieo + đơn của B; A không ghi gì");
        _rig.ReservationRooms().Should().Be(2, "đúng bằng 2 phòng của loại — không đặt vượt");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'race-a'").Should().Be(0);
        var lockAt = a.Journal.FindIndex(x => x.StartsWith("availability:", StringComparison.Ordinal));
        a.Journal.FindIndex(x => x == "stock-read").Should().BeGreaterThan(lockAt, "Tồn đọc DƯỚI khoá tồn (A-109)");
    }

    // ─────────────── Tạo đơn theo phòng (MOD-05 K02) ───────────────

    [Fact]
    public async Task TaoDonTheoPhong_PhongTrongVatLy_NhungHetTon_HetPhong_ORoomIds()
    {
        _rig.SeedBooking("BK-2026-00001");   // hai phòng-đơn CHƯA xếp đã giữ hết Tồn; phòng 101 vẫn trống vật lý (INV-15 qua)
        _rig.SeedBooking("BK-2026-00002");
        var before = Counts();
        var result = await _rig.Request().Service.CreateByRoomAsync(new CreateReservationByRoomCommand
        {
            PartnerId = _rig.Partner, PaymentId = _rig.Payment, RentalType = ERentalType.Day, OrdererFullName = "Nguyễn Văn A", OrdererPhone = "0903111222",
            CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12), RoomIds = [_rig.Room101], RequestId = "br-1",
        }, true);

        result.Data.ResultCode.Should().Be("HET_PHONG");
        result.Field.Should().Be("RoomIds");
        var shortage = result.Data.StockShortages.Should().ContainSingle().Subject;
        (shortage.Field, shortage.LineIndex).Should().Be(("RoomIds", (int?)null));
        NothingWritten(before);
    }

    // ─────────────── Thêm phòng · gia hạn · đổi loại phòng ───────────────

    [Fact]
    public async Task ThemPhong_HetTon_HetPhong_ORoomTypeId_KeCaChonPhongTrongVatLy()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedBooking("BK-2026-00002");   // 2 / 2 phòng đã giữ (CHƯA xếp)
        AddReservationRoomCommand Add(int? roomId, string requestId) => new()
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RoomTypeId = _rig.Type, RoomId = roomId,
            CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12), IsBreakfast = false, RequestId = requestId,
        };
        var before = Counts();

        var byType = await _rig.Request().Service.AddRoom(Add(null, "ar-1"), true);
        byType.Data.ResultCode.Should().Be("HET_PHONG");
        byType.Field.Should().Be("RoomTypeId");
        byType.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 21/11 đến 23/11");

        var byRoom = await _rig.Request().Service.AddRoom(Add(_rig.Room101, "ar-2"), true);
        byRoom.Data.ResultCode.Should().Be("HET_PHONG", "phòng 101 trống vật lý nhưng Tồn của loại đã hết");
        NothingWritten(before);
    }

    [Fact]
    public async Task GiaHan_PhongChuaXep_DemMoiHet_HetPhong_OCheckOutTime_KhongDoiGi()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001");   // 21 → 23
        _rig.SeedBooking("BK-2026-00002", checkIn: ReservationRig.Today.AddDays(2).AddHours(14), days: 1);   // đêm 23 hết
        _rig.SeedBooking("BK-2026-00003", checkIn: ReservationRig.Today.AddDays(2).AddHours(14), days: 1);
        var before = Counts();
        var result = await _rig.Request().Service.EditRoom(Extend(room, ReservationRig.Today.AddHours(14), ReservationRig.Today.AddDays(3).AddHours(12)), false);

        result.Data.ResultCode.Should().Be("HET_PHONG");
        result.Field.Should().Be("CheckOutTime");
        result.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 23/11 đến 24/11", "câu nêu đúng các đêm THÊM");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '2026-11-23 12:00:00' AND UpdatedDate IS NULL").Should().Be(1);
        NothingWritten(before);
    }

    [Fact]
    public async Task GiaHan_PhongDaXep_TrongVatLy_NhungHetTon_HetPhong()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);   // 21 → 23, đã xếp 101
        _rig.SeedBooking("BK-2026-00002", checkIn: ReservationRig.Today.AddDays(2).AddHours(14), days: 1);   // hai phòng-đơn CHƯA xếp giữ hết đêm 23
        _rig.SeedBooking("BK-2026-00003", checkIn: ReservationRig.Today.AddDays(2).AddHours(14), days: 1);
        var before = Counts();
        var result = await _rig.Request().Service.EditRoom(Extend(room, ReservationRig.Today.AddHours(14), ReservationRig.Today.AddDays(3).AddHours(12), roomId: _rig.Room101), false);

        result.Data.ResultCode.Should().Be("HET_PHONG", "INV-15 qua (101 trống vật lý đêm 23) nhưng Tồn của loại đã hết — áp cả phòng của đơn đã xếp (decisions #95)");
        NothingWritten(before);
    }

    [Fact]
    public async Task GiaHan_Checkin_KeoNgayTra_DemMoiHet_HetPhong()
    {
        var (reservation, seeded) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE Id = {seeded}");   // bỏ phòng-đơn gieo kèm khỏi Tồn
        var room = _rig.SeedRoom(reservation, status: 3, roomId: _rig.Room101, checkIn: ReservationRig.Today.AddDays(-1).AddHours(14), days: 2);   // 20 → 22, đang ở
        _rig.SeedBooking("BK-2026-00002", checkIn: ReservationRig.Today.AddDays(1).AddHours(14), days: 1);   // đêm 22 hết
        _rig.SeedBooking("BK-2026-00003", checkIn: ReservationRig.Today.AddDays(1).AddHours(14), days: 1);
        var before = Counts();
        var result = await _rig.Request().Service.EditRoom(
            Extend(room, ReservationRig.Today.AddDays(-1).AddHours(14), ReservationRig.Today.AddDays(2).AddHours(12), EReservationRoomStatus.Checkin, _rig.Room101), false);

        result.Data.ResultCode.Should().Be("HET_PHONG", "gia hạn khách đang ở cũng không được đặt vượt");
        result.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 22/11 đến 23/11");
        NothingWritten(before);
    }

    [Fact]
    public async Task DoiLoaiPhong_LoaiMoiHetTon_HetPhong_ORoomTypeId_XemTruocCungCau()
    {
        var otherType = _rig.Base.SeedRoomType(1, "LP9", "Loại 9");
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, otherType, "901");
        _rig.SeedBooking("BK-2026-00001", typeId: otherType);   // loại 9 (1 phòng) đã hết
        var (reservation, room) = _rig.SeedBooking("BK-2026-00002");
        var before = Counts();
        var result = await _rig.Request().Service.ChangeRoomType(new ChangeReservationRoomTypeCommand
        {
            ReservationRoomId = room, RoomTypeId = otherType, PriceMode = 0, Reason = "khách đổi ý", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "rt-1",
        });

        result.Data.ResultCode.Should().Be("HET_PHONG");
        result.Field.Should().Be("RoomTypeId");
        result.Message.Should().Be("Loại Loại 9 chỉ còn 0 phòng trống từ 21/11 đến 23/11");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomTypeId = {_rig.Type}").Should().Be(1);
        NothingWritten(before);

        var preview = (await _rig.Request().Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "RoomType", ReservationId = reservation, ReservationRoomId = room, RoomTypeId = otherType, PriceMode = 0 })).Data;
        preview.StockError.Should().Be(result.Message, "xem trước dùng CÙNG luật lệnh ghi");
        preview.StockWarning.Should().BeNull();
    }

    // ─────────────── #95.1 (dev 2026-12-04): THUÊ GIỜ không chiếm Tồn — «coi như phòng đó TRỐNG»; trùng PHÒNG THẬT vẫn chặn (INV-15) ───────────────

    /// <summary>Gieo đơn + phòng-đơn THUÊ GIỜ hôm nay [<paramref name="startHour"/>:00, 12:00) ở trạng thái <paramref name="status"/>. Trả về (Id đơn, Id phòng-đơn).</summary>
    private (int Reservation, int Room) SeedHourly(string reference, int? roomId, EReservationRoomStatus status = EReservationRoomStatus.Booked, int startHour = 9)
    {
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: ReservationRig.Today.AddHours(startHour), days: 0);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RentalType = 1, Status = {(int)status} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET RentalType = 1, Status = {(int)status} WHERE Id = {reservation}");
        return (reservation, room);
    }

    private async Task<int> AvailableTonightAsync()
        => (await _rig.Request().Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = ReservationRig.Today, To = ReservationRig.Today.AddDays(1) })).Data.Single().Available;

    [Fact]
    public async Task ThueGio_BookedVaCheckin_KhongLamGiamTonDem_ThueNgayThiGiam()
    {
        SeedHourly("BK-2026-00001", _rig.Room101);
        SeedHourly("BK-2026-00002", _rig.Room102, EReservationRoomStatus.Checkin);

        (await AvailableTonightAsync()).Should().Be(2, "phòng của đơn thuê giờ (Booked / Checkin) không vào HeldRooms (#95.1)");
        _rig.SeedBooking("BK-2026-00003");   // thuê NGÀY đêm 21–22
        (await AvailableTonightAsync()).Should().Be(1, "thuê ngày vẫn chiếm Tồn như cũ");
    }

    [Fact]
    public async Task ThueNgay_DungHetTon_VanQua_KhiCoDonGio_VuotThiVanChan()
    {
        SeedHourly("BK-2026-00001", _rig.Room101);
        SeedHourly("BK-2026-00002", _rig.Room102, EReservationRoomStatus.Checkin);

        var ok = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 2), true);
        ok.Status.Should().BeTrue(ok.Message + " — hai đơn giờ không chiếm Tồn ⇒ còn đủ 2 phòng");

        var over = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 1, requestId: "req-2"), true);
        over.Data.ResultCode.Should().Be("HET_PHONG", "thuê ngày vẫn bị chặn như cũ");
    }

    [Fact]
    public async Task TaoDonThueGio_TonDemBang0_KhongHetPhong()
    {
        _rig.SeedBooking("BK-2026-00001");   // hai phòng-đơn thuê NGÀY giữ hết Tồn đêm 21–22
        _rig.SeedBooking("BK-2026-00002");
        var hourly = _rig.Create(rooms: 1, requestId: "h-1");
        hourly.RentalType = ERentalType.Hour;
        hourly.CheckInTime = ReservationRig.Today.AddHours(14);
        hourly.CheckOutTime = ReservationRig.Today.AddHours(17);
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(hourly, true);

        result.Status.Should().BeTrue(r.Errors + result.Message + " — thuê giờ không kiểm Tồn (#95.1)");
        result.Data.StockShortages.Should().BeNull();
        (await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 1, requestId: "d-1"), true)).Data.ResultCode.Should().Be("HET_PHONG", "thuê ngày cùng đêm vẫn chặn");
    }

    [Fact]
    public async Task ThemPhongThueGio_TonHet_KhongHetPhong_DoiGioSangNgayHetTon_VanQua()
    {
        var (reservation, hourlyRoom) = SeedHourly("BK-2026-00001", null);
        _rig.SeedBooking("BK-2026-00002", days: 2);   // thuê NGÀY giữ hết Tồn đêm 21 và 22
        _rig.SeedBooking("BK-2026-00003", days: 2);
        var add = await _rig.Request().Service.AddRoom(new AddReservationRoomCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RoomTypeId = _rig.Type,
            CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddHours(17), IsBreakfast = false, RequestId = "ah-1",
        }, true);
        add.Status.Should().BeTrue(add.Message + " — thêm phòng thuê giờ không kiểm Tồn");

        var move = Extend(hourlyRoom, ReservationRig.Today.AddDays(1).AddHours(9), ReservationRig.Today.AddDays(1).AddHours(11));   // đổi giờ sang ngày 22 (Tồn 0)
        var moved = await _rig.Request().Service.EditRoom(move, false);
        moved.Status.Should().BeTrue(moved.Message + " — đổi giờ thuê giờ không kiểm Tồn");
    }

    [Fact]
    public async Task ThueGio_TrungPhongThat_VanChan_Inv15()
    {
        var (reservation, _) = SeedHourly("BK-2026-00001", null);
        SeedHourly("BK-2026-00002", _rig.Room101, EReservationRoomStatus.Checkin, startHour: 8);   // 101 đang có khách thuê giờ 08:00–12:00
        var before = Counts();
        var result = await _rig.Request().Service.AddRoom(new AddReservationRoomCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RoomTypeId = _rig.Type, RoomId = _rig.Room101,
            CheckInTime = ReservationRig.Today.AddHours(10), CheckOutTime = ReservationRig.Today.AddHours(11), IsBreakfast = false, RequestId = "ah-2",
        }, true);

        result.Data.ResultCode.Should().Be("ERR-ROOM", "không chiếm Tồn KHÔNG có nghĩa bỏ kiểm trùng PHÒNG THẬT (INV-15)");
        NothingWritten(before);
    }

    private static EditReservationRoomCommand Extend(int room, DateTime checkIn, DateTime checkOut, EReservationRoomStatus status = EReservationRoomStatus.Booked, int? roomId = null) => new()
    {
        ReservationRoomId = room, ExpectedStatus = status, ExpectedDate = Today, CheckInTime = checkIn, CheckOutTime = checkOut, Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false,
        RoomId = roomId, RequestId = "er-1",
    };

    public void Dispose() => _rig.Dispose();
}
