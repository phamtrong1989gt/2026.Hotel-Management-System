using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Review độc lập 2026-12-04 (pt-rev, dev xác nhận cả 10 mục — Reservation decisions #106) — phần máy chủ chạy trên <see cref="ReservationRig"/>:
/// mục 1 gia hạn khách Checkin QUÁ HẠN không báo <c>HET_PHONG</c> oan (phần cũ của chính phòng-đơn = khoảng ĐANG GIỮ — <c>ReservationStockTimeline.HeldSpan</c>, #104);
/// mục 4 Tạo đơn từ Sơ đồ phòng kiểm quyền <c>Reservation/SetManualPrice</c> như Tạo đơn (đóng #96 (1)); mục 5 Xếp phòng / Phòng trống coi phòng của khách Checkin quá hạn là
/// đang giữ (<c>ReservationStockTimeline.HoldsRoom</c>); mục 7 lưới giá tay hai mục cùng một đêm ⇒ lỗi nghiệp vụ trên ô; mục 8 «Còn nợ» lọc ngưỡng ở CSDL, kết quả như cũ.
/// Rig: loại «Loai 1» có HAI phòng (101, 102), ngày hệ thống 21/11/2026, giờ chuẩn 14:00 / 12:00.
/// Đột biến đã chạy 2026-12-04 trên BẢN SAO ngoài cây git (scratchpad), 8 / 8 ca ĐỎ: (M1a) EditRoom lấy «phần cũ» = StockSpans giờ dự kiến (luật cũ) ⇒ <c>GiaHan_CheckinQuaHanHomNay…</c>,
/// <c>GiaHan_CheckinQuaHanHaiNgay…</c> (HET_PHONG oan); (M1b) «phần cũ» = cả khoảng mới (không có phần thêm) ⇒ <c>GiaHan_…ThieuPhongThat…</c>; (M4) bỏ chặn bước 0 + truyền quyền true ⇒
/// <c>TaoDonTheoPhong_GiaTay…</c>; (M5a) FindConflictAsync bỏ ngày hệ thống ⇒ <c>XepPhong_…</c>; (M5b) GetEmptyRooms bỏ ngày hệ thống ⇒ <c>PhongTrong_…</c>; (M7) bỏ kiểm trùng đêm ⇒
/// <c>TaoDon_GiaTayTheoDem_HaiMuc…</c>; (M8) «&gt;=» ngưỡng hoặc bỏ lọc trang 100 ⇒ <c>ConNo_…</c>.
/// </summary>
public sealed class ReservationReviewFix4Tests : IDisposable
{
    private const string Today = "2026-11-21";
    private static readonly DateTime T = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    /// <summary>Khách G Checkin ở phòng 101: nhận <paramref name="fromDay"/> ngày trước hôm nay lúc 14:00, dự kiến trả sau <paramref name="days"/> ngày lúc 12:00.</summary>
    private int CheckedIn101(int fromDay, int days, string reference = "BK-2026-00001")
    {
        var start = T.AddDays(fromDay).AddHours(14);
        var (reservation, room) = _rig.SeedBooking(reference, roomId: _rig.Room101, checkIn: start, days: days);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        return room;
    }

    private EditReservationRoomCommand Extend(int room, DateTime checkIn, DateTime checkOut, string requestId = "er-106") => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedDate = Today, CheckInTime = checkIn, CheckOutTime = checkOut, Adults = 1, Childrens = 0, Babies = 0,
        IsBreakfast = false, RoomId = _rig.Room101, RequestId = requestId,
    };

    private long CheckOutIs(int room, DateTime at) => _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '{ReservationRig.Text(at)}'");

    // ─────────────── Mục 1: gia hạn khách Checkin quá hạn ───────────────

    [Fact]
    public async Task GiaHan_CheckinQuaHanHomNay_KhachKhacNhanHomNay_KhongHetPhongOan()
    {
        // Ca của review: G ở 101 từ 20/11 14:00, dự kiến trả 21/11 12:00 (quá hạn hôm nay ⇒ giữ tới 0:00 22/11); B Booked chưa xếp 21/11 14:00 → 22/11 12:00.
        // Gia hạn G tới 22/11 12:00 ⇒ khoảng [21/11 14:00, 22/11 12:00] cần đúng 2 phòng = đủ. Trước khi sửa: «phần cũ» chỉ tới 21/11 12:00 ⇒ đếm G hai lần ⇒ HET_PHONG oan.
        var g = CheckedIn101(fromDay: -1, days: 1);
        _rig.SeedBooking("BK-2026-00002", checkIn: T.AddHours(14), days: 1);
        var r = _rig.Request();

        var result = await r.Service.EditRoom(Extend(g, T.AddDays(-1).AddHours(14), T.AddDays(1).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.ResultCode.Should().NotBe("HET_PHONG");
        CheckOutIs(g, T.AddDays(1).AddHours(12)).Should().Be(1);
    }

    [Fact]
    public async Task GiaHan_CheckinQuaHanHaiNgay_KhachKhacNhanHomNay_KhongHetPhongOan()
    {
        // G ở 101 từ 18/11 14:00, dự kiến trả 19/11 12:00 (quá hạn 2 ngày ⇒ vẫn giữ phòng tới 0:00 22/11 — #102 / #104); B như ca trên.
        var g = CheckedIn101(fromDay: -3, days: 1);
        _rig.SeedBooking("BK-2026-00002", checkIn: T.AddHours(14), days: 1);
        var r = _rig.Request();

        var result = await r.Service.EditRoom(Extend(g, T.AddDays(-3).AddHours(14), T.AddDays(1).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        CheckOutIs(g, T.AddDays(1).AddHours(12)).Should().Be(1);
    }

    [Fact]
    public async Task GiaHan_CheckinQuaHan_ThieuPhongThat_VanHetPhong_KhongDoiGi()
    {
        // G quá hạn hôm nay (20/11 → 21/11 12:00); hai phòng-đơn chưa xếp nhận 22/11 14:00 → 23/11 12:00 giữ hết 2 phòng. Gia hạn G tới 23/11 12:00 ⇒ cần 3 phòng ở [22/11 14:00, 23/11 12:00].
        var g = CheckedIn101(fromDay: -1, days: 1);
        _rig.SeedBooking("BK-2026-00002", checkIn: T.AddDays(1).AddHours(14), days: 1);
        _rig.SeedBooking("BK-2026-00003", checkIn: T.AddDays(1).AddHours(14), days: 1);
        var before = (_rig.Logs(), _rig.Requests(), _rig.Prices());

        var result = await _rig.Request().Service.EditRoom(Extend(g, T.AddDays(-1).AddHours(14), T.AddDays(2).AddHours(12)), false);

        result.Data.ResultCode.Should().Be("HET_PHONG", "thiếu phòng THẬT vẫn chặn — sửa chỉ bỏ phần đếm trùng của chính phòng của đơn");
        result.Field.Should().Be("CheckOutTime");
        CheckOutIs(g, T.AddHours(12)).Should().Be(1, "không đổi ngày trả");
        (_rig.Logs(), _rig.Requests(), _rig.Prices()).Should().Be(before);
    }

    // ─────────────── Mục 4: Tạo đơn từ Sơ đồ phòng — quyền giá tay ───────────────

    private CreateReservationByRoomCommand ByRoom(int roomId, string requestId, bool manual) => new()
    {
        PartnerId = _rig.Partner, PaymentId = _rig.Payment, RentalType = ERentalType.Day, OrdererFullName = "Nguyễn Văn A", OrdererPhone = "0903111222",
        CheckInTime = T.AddHours(14), CheckOutTime = T.AddDays(2).AddHours(12), RoomIds = [roomId], RequestId = requestId,
        UseManualPrice = manual, ManualPrice = manual ? 700_000 : null, ManualPriceReason = manual ? "Khách quen" : null,
    };

    [Fact]
    public async Task TaoDonTheoPhong_GiaTay_ThieuQuyenSetManualPrice_TuChoiTruocMoiKhoa_KhongGhi_CoQuyenThiGhi()
    {
        var r = _rig.Request();
        var denied = await r.Service.CreateByRoomAsync(ByRoom(_rig.Room101, "br-gt-1", manual: true), false);

        (denied.Status, denied.Data.ResultCode, denied.Message).Should().Be((false, ReservationRules.CodeManualPriceForbidden, ReservationRules.MsgManualPriceForbidden));
        (_rig.Reservations(), _rig.ReservationRooms(), _rig.Prices(), _rig.Logs(), _rig.Requests()).Should().Be((0L, 0L, 0L, 0L, 0L), "chặn TRƯỚC mọi ghi (như Tạo đơn — #96 (1))");
        r.Sequence.Calls.Should().Be(0, "chặn TRƯỚC khi cấp số đơn");
        r.Journal.Should().BeEmpty("chặn TRƯỚC mọi khoá");

        var allowed = _rig.Request();
        var ok = await allowed.Service.CreateByRoomAsync(ByRoom(_rig.Room101, "br-gt-2", manual: true), true);
        ok.Status.Should().BeTrue(allowed.Errors + ok.Message);
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE IsDefaultPrice = 0").Should().Be(1, "có quyền ⇒ ghi giá tay như cũ");

        var plain = _rig.Request();
        var noManual = await plain.Service.CreateByRoomAsync(ByRoom(_rig.Room102, "br-gt-3", manual: false), false);
        noManual.Status.Should().BeTrue(plain.Errors + noManual.Message + " — không giá tay thì không cần quyền");
    }

    // ─────────────── Mục 5: Phòng trống / Xếp phòng với khách Checkin quá hạn ───────────────

    [Fact]
    public async Task PhongTrong_BoPhongCuaKhachCheckinQuaHan()
    {
        CheckedIn101(fromDay: -2, days: 1);   // 19/11 14:00 → 20/11 12:00, ngày hệ thống 21/11 ⇒ quá hạn, vẫn ở 101
        var (_, b) = _rig.SeedBooking("BK-2026-00002", checkIn: T.AddHours(14), days: 1);   // 21/11 14:00 → 22/11 12:00

        var rooms = await _rig.Request().Service.GetEmptyRooms(b);

        rooms.Status.Should().BeTrue(rooms.Message);
        rooms.Data.Rooms.Select(x => x.Code).Should().Equal(["102"], "101 còn khách quá hạn — giữ tới hết ngày hệ thống (#102 / #104)");
    }

    [Fact]
    public async Task XepPhong_VaoPhongCuaKhachCheckinQuaHan_ErrRoom_KhongGhi()
    {
        CheckedIn101(fromDay: -2, days: 1);
        var (_, b) = _rig.SeedBooking("BK-2026-00002", checkIn: T.AddHours(14), days: 1);
        var r = _rig.Request();

        var result = await r.Service.AssignRoom(new AssignRoomCommand { ReservationRoomId = b, RoomId = _rig.Room101, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "as-qh-1" });

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-ROOM");
        result.Message.Should().Contain("BK-2026-00001", "nêu đơn đang giữ phòng");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {b} AND RoomId IS NULL").Should().Be(1);
        _rig.Requests().Should().Be(0);
    }

    // ─────────────── Mục 7: lưới giá tay trùng đêm ───────────────

    [Fact]
    public async Task TaoDon_GiaTayTheoDem_HaiMucCungMotDem_LoiTrenO_MaNghiepVu_KhongLogLoi_KhongGhi()
    {
        var command = _rig.Create(nights: 2);
        command.Lines =
        [
            new CreateReservationRoomLine
            {
                RoomTypeId = _rig.Type, Count = 1, UseManualPrice = true, ManualPriceReason = "Khách quen",
                ManualPrices = [new() { Date = T, Price = 500_000 }, new() { Date = T.AddHours(9), Price = 600_000 }],   // cùng đêm 21/11 (giờ khác vẫn là một đêm)
            },
        ];
        var r = _rig.Request();

        var result = await r.Service.CreateReservation(command, true);

        (result.Status, result.Field, result.Data.ResultCode).Should().Be((false, "Lines[0].ManualPrice", ReservationRules.CodeManualPriceDuplicateNight));
        result.Message.Should().Be("Đêm 21/11/2026 có hơn một giá nhập tay, mỗi đêm chỉ nhập một giá");
        r.Errors.Should().BeEmpty("lỗi nghiệp vụ — không còn «lỗi hệ thống» + log Error");
        (_rig.Reservations(), _rig.ReservationRooms(), _rig.Prices(), _rig.Logs(), _rig.Requests()).Should().Be((0L, 0L, 0L, 0L, 0L));
        r.Sequence.Calls.Should().Be(0, "chặn ở bước kiểm, trước khi cấp số đơn");
    }

    // ─────────────── Mục 8: «Còn nợ» lọc ngưỡng ở CSDL ───────────────

    [Fact]
    public async Task ConNo_LocNguongOCsdl_KetQuaNhuCu()
    {
        int Booking(string reference, int hotelId = 1) => _rig.SeedBooking(reference, hotelId: hotelId, typeId: hotelId == 1 ? 0 : _rig.Type2).Reservation;
        var small = Booking("BK-2026-00001");
        _rig.SeedTransaction(small, null, null, 0.01m);   // 0,01 > 0,005 ⇒ còn nợ
        var edge = Booking("BK-2026-00002");
        _rig.SeedTransaction(edge, null, null, 0.005m);   // đúng ngưỡng ⇒ KHÔNG (so «lớn hơn»)
        var tiny = Booking("BK-2026-00003");
        _rig.SeedTransaction(tiny, null, null, 0.004m);
        var credit = Booking("BK-2026-00004");
        _rig.SeedTransaction(credit, null, null, -1_000m);   // khách trả thừa ⇒ không
        var settled = Booking("BK-2026-00005");
        _rig.SeedTransaction(settled, null, null, 300_000m);
        _rig.SeedTransaction(settled, null, null, -300_000m, nature: 1);   // đã cân ⇒ không
        var cancelled = Booking("BK-2026-00006");
        _rig.SeedTransaction(cancelled, null, null, 500_000m);
        _rig.SeedTransaction(cancelled, null, null, -500_000m, nature: 1);
        _rig.SeedTransaction(cancelled, null, null, 9_999m, page: 100);   // trang 100 (đã huỷ) không tính ⇒ không
        var owing = Booking("BK-2026-00007");
        _rig.SeedTransaction(owing, null, null, 200_000m);
        _rig.SeedTransaction(owing, null, null, -50_000m, page: 100);   // trang 100 không trừ ⇒ còn 200.000
        var foreign = Booking("BK-2026-00008", hotelId: 2);
        _rig.SeedTransaction(foreign, null, null, 1_000m, hotelId: 2);   // khách sạn khác ⇒ ngoài phạm vi

        var ids = await _rig.Request().BalanceView.GetOwingReservationIdsAsync();

        ids.Should().BeEquivalentTo([small, owing], "cùng định nghĩa #94.6: Σ Total (trừ trang 100) > 0,005 của khách sạn đang chọn");
    }

    public void Dispose() => _rig.Dispose();
}
