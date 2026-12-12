using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Common;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Vòng sửa sau review Reservation 2026-12-03 (A-146, chuỗi R2 — vòng đời phòng-đơn): GATE-12 (4) hoá đơn MOD-09 THẬT (bill trong hoá đơn hiệu lực ⇒ chặn hoàn tác Check-out / Huỷ, kiểm lỗi ⇒ GATE_UNAVAILABLE),
/// EV-27 tới bên nhận THẬT của Buồng phòng trong cùng giao dịch, khoá S cả ExpectedRoomId ở Check-in, cảnh báo nằm trong kết quả lưu theo RequestId (gửi lại vẫn thấy), trạng thái buồng phòng bằng chữ,
/// danh sách phòng trống / đổi được chỉ khu vực loại Hotel (như Tồn) và lọc khoá phòng một lần, PriceMode bắt buộc khi đổi phòng khác loại thuê ngày, vỡ UX_ReservationRoom_RoomId_Checkin ⇒ ERR-ROOM,
/// nhật ký gộp khách dưới đơn. Thứ tự khoá Reservation → ReservationRoom của Xếp / Đổi phòng: <see cref="ReservationAssignTests"/> và <see cref="ReservationStayTests"/>.
/// </summary>
public sealed class ReservationReviewFix3Tests : IDisposable
{
    private const string Today = "2026-11-21";
    private const string UxMessage = "Cannot insert duplicate key row in object 'dbo.ReservationRoom' with unique index 'UX_ReservationRoom_RoomId_Checkin'.";
    private readonly ReservationRig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    /// <summary>Đơn + MỘT phòng-đơn ở <paramref name="status"/> đổi hôm nay (khuôn của <see cref="ReservationUndoTests"/>).</summary>
    private (int Reservation, int Room) Seed(EReservationRoomStatus status, int? roomId, string reference = "BK-2026-00001", int? housekeeping = null)
    {
        var start = ReservationRig.Today.AddHours(14);
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: start, days: 2);
        var code = (int)status;
        var actualIn = status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout ? $"'{ReservationRig.Text(start)}'" : "NULL";
        var actualOut = status == EReservationRoomStatus.Checkout ? $"'{ReservationRig.Text(ReservationRig.Today.AddHours(10))}'" : "NULL";
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {code}, StatusDateSystem = '{Today}', StatusChangedAt = '{ReservationRig.Text(AppClock.Now.AddMinutes(-30))}', "
            + $"ActualCheckInTime = {actualIn}, ActualCheckOutTime = {actualOut}, PrevHousekeepingStatus = {(housekeeping is { } h ? h.ToString() : "NULL")} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {code} WHERE Id = {reservation}");
        for (var night = start.Date; night < start.Date.AddDays(2); night = night.AddDays(1))
            _rig.SeedPrice(room, night, 0, physicalRoom: roomId, status: code);
        return (reservation, room);
    }

    private static UndoReservationRoomCommand Undo(int room, EReservationRoomStatus expected, int? expectedRoom, string requestId)
        => new() { ReservationRoomId = room, ExpectedStatus = expected, ExpectedRoomId = expectedRoom, ExpectedDate = Today, Reason = "khách đổi ý", RequestId = requestId };

    private int SeedInvoice(int status, string? number) => _rig.Base.SeedRaw("EInvoice", ("HotelId", 1), ("Status", status), ("InvoiceNumber", number));

    private int SeedInvoiceBill(int invoice, int reservation, bool locked)
        => _rig.Base.SeedRaw("EInvoiceReservation", ("EInvoiceId", invoice), ("ReservationId", reservation), ("HotelId", 1), ("Page", 1), ("IsLocked", locked ? 1 : 0));

    private long RoomStatus(int room) => _rig.Base.Count($"SELECT Status FROM \"ReservationRoom\" WHERE Id = {room}");

    // ─────────────── GATE-12 (4) — hoá đơn MOD-09 (R-06-14-6, R-06-15-7, R-09-06-46) ───────────────

    [Fact]
    public async Task UndoCheckOut_BillTrongHoaDonDaPhatHanh_GateBlocked_CauMod09_KhongDoiGi_XemTruocCungChan_HuyHoaDonThiDuoc()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101);
        var invoice = SeedInvoice((int)EInvoiceStatus.Issued, "0000123");
        SeedInvoiceBill(invoice, reservation, locked: true);

        var blocked = await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "i-1"));

        blocked.Status.Should().BeFalse();
        blocked.Data.ResultCode.Should().Be(ReservationUndoRules.CodeGateBlocked);
        blocked.Message.Should().Be("Đơn BK-2026-00001 có bill nằm trong hoá đơn 0000123 còn hiệu lực, hãy thay thế hoặc huỷ hoá đơn trước khi hoàn tác", "câu NGUYÊN VĂN của MOD-09 (R-06-14-6)");
        RoomStatus(room).Should().Be((long)EReservationRoomStatus.Checkout, "vướng ⇒ không đổi gì (R-06-14-7)");
        _rig.Requests().Should().Be(0, "vướng GATE không lưu theo RequestId");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'UndoCheckOut:%'").Should().Be(0);
        var precheck = (await _rig.Request().Service.GetUndoPrecheck(room)).Data;
        (precheck.BlockCode, precheck.BlockMessage).Should().Be((ReservationUndoRules.CodeGateBlocked, blocked.Message), "hộp xem trước nêu cùng vướng");

        _rig.Base.Execute($"UPDATE \"EInvoice\" SET Status = {(int)EInvoiceStatus.Cancelled} WHERE Id = {invoice}");
        _rig.Base.Execute($"UPDATE \"EInvoiceReservation\" SET IsLocked = 0 WHERE EInvoiceId = {invoice}");
        var r = _rig.Request();
        var ok = await r.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "i-2"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
    }

    [Fact]
    public async Task UndoCancel_BillTrongHoaDonDaKyChuaCoSo_GateBlocked_NhapVaDaHuyKhongChan_PhiHuyXetTruoc()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Cancel, null);
        SeedInvoiceBill(SeedInvoice((int)EInvoiceStatus.Draft, null), reservation, locked: false);
        SeedInvoiceBill(SeedInvoice((int)EInvoiceStatus.Cancelled, "0000009"), reservation, locked: true);   // dữ liệu lệch (cờ chưa gỡ) — hoá đơn đã huỷ KHÔNG vướng (R-09-06-46)
        var signed = SeedInvoiceBill(SeedInvoice((int)EInvoiceStatus.Signed, null), reservation, locked: true);

        var fee = _rig.SeedTransaction(reservation, room, room, 100_000, "CANCEL_FEE");
        (await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "c-0"))).Data.ResultCode.Should().Be(ReservationUndoRules.CodeCancelFee, "điều kiện (3) xét TRƯỚC (4)");
        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {fee}");

        var blocked = await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "c-1"));
        blocked.Data.ResultCode.Should().Be(ReservationUndoRules.CodeGateBlocked);
        blocked.Message.Should().Be("Đơn BK-2026-00001 có bill nằm trong hoá đơn chưa có số còn hiệu lực, hãy thay thế hoặc huỷ hoá đơn trước khi hoàn tác");
        RoomStatus(room).Should().Be((long)EReservationRoomStatus.Cancel);
        (await _rig.Request().Service.GetUndoPrecheck(room)).Data.BlockCode.Should().Be(ReservationUndoRules.CodeGateBlocked);

        _rig.Base.Execute($"UPDATE \"EInvoiceReservation\" SET IsLocked = 0 WHERE Id = {signed}");
        var r = _rig.Request();
        var ok = await r.Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "c-2"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        RoomStatus(room).Should().Be((long)EReservationRoomStatus.Booked);
    }

    [Fact]
    public async Task UndoCheckOut_PhongBiGiuXetTruocHoaDon_KiemHoaDonLoi_GateUnavailable_KhongDoiGi()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101);
        SeedInvoiceBill(SeedInvoice((int)EInvoiceStatus.Issued, "0000001"), reservation, locked: true);
        _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room101, checkIn: ReservationRig.Today.AddHours(15), days: 1);
        (await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "g-0"))).Message.Should().StartWith("Phòng 101 đã có phòng-đơn khác giữ", "(3) xét TRƯỚC (4)");
        _rig.Base.Execute($"DELETE FROM \"ReservationRoom\" WHERE ReservationId <> {reservation}");

        var down = new ThrowingReservationInvoiceGate();
        var r = _rig.Request(wrapInvoiceGate: _ => down);
        var result = await r.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "g-1"));

        result.Data.ResultCode.Should().Be(ReservationUndoRules.CodeGateUnavailable);
        result.Message.Should().Be(ReservationUndoRules.MsgInvoiceUnavailable, "kiểm không trả kết quả = vướng Chặn (R-06-14-7)");
        down.Calls.Should().Be(1);
        RoomStatus(room).Should().Be((long)EReservationRoomStatus.Checkout);
        _rig.Requests().Should().Be(0);
        (await _rig.Request(wrapInvoiceGate: _ => down).Service.GetUndoPrecheck(room)).Data.BlockCode.Should().Be(ReservationUndoRules.CodeGateUnavailable);
    }

    // ─────────────── EV-27 → bên nhận THẬT của Buồng phòng (K67) trong cùng giao dịch ───────────────

    [Fact]
    public async Task UndoCheckOut_Ev27_BuongPhongTraVeTrangThaiTruocCheckOut_TrongCungGiaoDich()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, housekeeping: (int)EHousekeepingStatus.Inspected);
        var checkedOutAt = AppClock.Now.AddMinutes(-30);   // giờ MÁY lúc ghi Check-out (R-05-03-24): phòng-đơn và dấu buồng phòng cùng một đồng hồ
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StatusChangedAt = '{ReservationRig.Text(checkedOutAt)}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Room\" SET HousekeepingStatus = 0, HousekeepingUpdatedAt = '{ReservationRig.Text(checkedOutAt)}' WHERE Id = {_rig.Room101}");   // Check-out đã đặt Dirty đúng mốc đó
        var r = _rig.Request();
        var handler = new HousekeepingCheckOutUndoneHandler(new RoomRepository(r.Db, _cache, r.Hotel), new LogService(new LogRepository(r.Db, _cache), r.User), r.Events,
            NullLogger<HousekeepingCheckOutUndoneHandler>.Instance);
        var inTransaction = false;
        r.Events.Reject = e =>
        {
            if (e is ReservationRoomCheckOutUndoneEvent ev)
            {
                inTransaction = r.Db.Database.CurrentTransaction is not null;
                handler.HandleAsync(ev).GetAwaiter().GetResult();
            }
            return null;
        };

        var result = await r.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "h-1"));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        inTransaction.Should().BeTrue("bên nhận chạy ĐỒNG BỘ trong giao dịch hoàn tác (R-05-03-26)");
        _rig.Base.Rows($"SELECT HousekeepingStatus, HousekeepingUpdatedAt FROM \"Room\" WHERE Id = {_rig.Room101}").Should().Equal($"{(int)EHousekeepingStatus.Inspected}|{ReservationRig.Text(checkedOutAt)}");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Hoàn tác Check-out: phòng 101: HousekeepingStatus:%'").Should().Be(1);
        r.Events.Published.Should().Contain(x => x.Event is HousekeepingStatusChangedEvent, "EV-16 khi trả trạng thái (R-05-03-11)");
    }

    // ─────────────── Check-in: khoá S cả ExpectedRoomId ───────────────

    [Fact]
    public async Task CheckIn_KhoaChiaSeCaPhongDaDocVaExpectedRoomId_LechThiErrState()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var r = _rig.Request();
        var result = await r.Service.CheckIn(new CheckInCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = _rig.Room102, ExpectedDate = Today, AcknowledgedWarnings = true, RequestId = "ci-x",
        });

        result.Data.ResultCode.Should().Be("ERR-STATE");
        var ids = new[] { _rig.Room101, _rig.Room102 }.Order();
        r.Journal.Should().Equal("date:65:tx=True", $"rooms:{string.Join(',', ids)}:Shared", $"reservation:{reservation}", $"reservationRoom:{room}");
    }

    // ─────────────── Chữ trạng thái buồng phòng + cảnh báo lưu theo RequestId ───────────────

    [Fact]
    public async Task CanhBaoChuaSach_GhiTrangThaiBuongPhongBangChu()
    {
        var (_, booked) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedGuest(booked, 500);
        var pre = _rig.Request();
        pre.Customers.Add(1, 500, "Trần Thị B");
        var precheck = await pre.Service.GetCheckInPrecheck(booked);
        precheck.Data.Warnings.Should().Contain(x => x.Contains("trạng thái buồng phòng: Bẩn)"), "ToDisplayName, không «Dirty» — " + precheck.Message + precheck.Data.BlockMessage);
        _rig.Base.Execute($"DELETE FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {booked}");
        _rig.Base.Execute($"DELETE FROM \"ReservationRoom\" WHERE Id = {booked}");

        var (_, stay) = Seed(EReservationRoomStatus.Checkin, _rig.Room102, "BK-2026-00002");
        var r = _rig.Request();
        var moved = await r.Service.ChangeRoom(new ChangeRoomCommand
        {
            ReservationRoomId = stay, RoomId = _rig.Room101, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room102, PriceMode = 0, Reason = "ồn", RequestId = "mv-hk",
        });
        moved.Status.Should().BeTrue(r.Errors + moved.Message);
        moved.Data.Warnings.Should().ContainSingle().Which.Should().Be("Phòng 101 chưa sạch (trạng thái buồng phòng: Bẩn)");
    }

    [Fact]
    public async Task GuiLaiCungRequestId_KetQuaLuuVanMangCanhBao_UndoCheckOut_UndoCancel()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101);
        _rig.SeedTransaction(reservation, room, room, 150_000, "ROOM_HOUR");
        (await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "w-1"))).Data.Warnings.Should().ContainSingle();
        var again = await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "w-1"));
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.Warnings.Should().ContainSingle(x => x == ReservationUndoRules.MsgHourChargeReminder, "cảnh báo gắn TRƯỚC khi lưu kết quả (A-146)");

        var (_, cancelled) = Seed(EReservationRoomStatus.Cancel, _rig.Room102, "BK-2026-00003");
        _rig.SeedBooking("BK-2026-00004", roomId: _rig.Room102);   // phòng đã bị giữ ⇒ hoàn tác bỏ gán phòng + cảnh báo
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "103");   // (decisions #95) loại còn MỘT phòng trống ⇒ không HET_PHONG, chỉ bỏ gán phòng
        (await _rig.Request().Service.UndoCancel(Undo(cancelled, EReservationRoomStatus.Cancel, null, "w-2"))).Data.Warnings.Should().ContainSingle();
        var replay = await _rig.Request().Service.UndoCancel(Undo(cancelled, EReservationRoomStatus.Cancel, null, "w-2"));
        replay.Data.IsDuplicate.Should().BeTrue();
        replay.Data.Warnings.Should().ContainSingle(x => x.Contains("102"));
    }

    // ─────────────── Danh sách phòng trống / đổi được: khu vực loại Hotel (như Tồn) + khoá phòng ───────────────

    [Fact]
    public async Task PhongTrong_VaPhongDoiDuoc_ChiKhuVucLoaiHotel_BoPhongBiKhoa()
    {
        var kitchen = _rig.Base.SeedZone(1, "KB", "Bếp", type: (byte)EZoneType.Kitchen);
        _rig.Base.SeedRoom(1, kitchen, _rig.Floor, _rig.Type, "K01");
        _rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", _rig.Room102), ("Type", 1), ("Reason", "sửa ống nước"), ("StartDate", ReservationRig.Text(ReservationRig.Today.AddDays(-1))), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var (_, booked) = _rig.SeedBooking("BK-2026-00001");

        var empty = await _rig.Request().Service.GetEmptyRooms(booked);
        empty.Data.Rooms.Select(x => x.Code).Should().Equal(["101"], "K01 ở khu Bếp (Tồn không đếm) và 102 bị khoá đều bị loại");

        var extra = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "103");
        var (_, stay) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, "BK-2026-00002");
        var moves = await _rig.Request().Service.GetMoveRooms(stay);
        moves.Data.Rooms.Select(x => x.RoomId).Should().Equal([extra], "chỉ phòng khu Hotel, không khoá, không phải phòng hiện tại");
    }

    // ─────────────── Đổi phòng khác loại thuê ngày: PriceMode bắt buộc ───────────────

    [Fact]
    public async Task DoiPhongKhacLoaiThueNgay_ThieuPriceMode_LoiO_KhongGhi()
    {
        var otherType = _rig.Base.SeedRoomType(1, "LP9", "Loại 9");
        var suite = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, otherType, "901");
        var (_, stay) = Seed(EReservationRoomStatus.Checkin, _rig.Room101);
        var command = new ChangeRoomCommand { ReservationRoomId = stay, RoomId = suite, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, Reason = "nâng hạng", RequestId = "pm-1" };

        var result = await _rig.Request().Service.ChangeRoom(command);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Chọn cách tính giá");
        _rig.Moves().Should().Be(0);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {stay} AND RoomId = {_rig.Room101} AND RoomTypeId = {_rig.Type}").Should().Be(1, "client bỏ trường KHÔNG lặng lẽ giữ giá (lessons #13)");
        command.PriceMode = 0;
        command.RequestId = "pm-2";
        (await _rig.Request().Service.ChangeRoom(command)).Status.Should().BeTrue();
    }

    // ─────────────── Vỡ UX_ReservationRoom_RoomId_Checkin ⇒ ERR-ROOM (R-06-06-25, R-06-14-9) ───────────────

    [Fact]
    public async Task VoChiMucUxPhongCoKhach_ErrRoom_KhongGhi_KhongLuuRequestId_DoiPhong_HoanTacCheckOut()
    {
        var (_, stay) = Seed(EReservationRoomStatus.Checkin, _rig.Room101);
        var r = _rig.Request();
        r.Events.Reject = e => e is ReservationRoomMovedEvent ? new DbUpdateException(UxMessage, SqlExceptionFactory.Create(2601)) : null;   // SQL Server ném ở SaveChanges; giả lập tại điểm sau khi ghi
        var moved = await r.Service.ChangeRoom(new ChangeRoomCommand
        {
            ReservationRoomId = stay, RoomId = _rig.Room102, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, PriceMode = 0, Reason = "ồn", RequestId = "ux-1",
        });
        moved.Data.ResultCode.Should().Be("ERR-ROOM");
        _rig.Moves().Should().Be(0, "giao dịch lùi");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {stay} AND RoomId = {_rig.Room101}").Should().Be(1);

        var (_, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room102, "BK-2026-00002");
        var u = _rig.Request();
        u.Events.Reject = e => e is ReservationRoomCheckOutUndoneEvent ? new DbUpdateException(UxMessage, SqlExceptionFactory.Create(2601)) : null;
        var undone = await u.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room102, "ux-2"));
        undone.Data.ResultCode.Should().Be("ERR-ROOM");
        undone.Message.Should().Be("Phòng đang có khách");
        RoomStatus(room).Should().Be((long)EReservationRoomStatus.Checkout);
        _rig.Requests().Should().Be(0, "ERR-ROOM không lưu theo RequestId");
    }

    // ─────────────── EV-30 gộp khách: nhật ký dưới Reservation ───────────────

    [Fact]
    public async Task GopKhach_NhatKyDongKhachOPhong_GhiDuoiDonCuaPhongDon()
    {
        const int merged = 700, keep = 800;
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        var guest = _rig.SeedGuest(room, merged);
        var r = _rig.Request();
        var handler = new ReservationCustomerErasureHandler(new ReservationRepository(r.Db, _cache, r.Hotel), new ReservationRoomCustomerRepository(r.Db, _cache, r.Hotel),
            new ReservationRoomRepository(r.Db, _cache, r.Hotel), new LogService(new LogRepository(r.Db, _cache), r.User));

        await handler.HandleAsync(new CustomerMergedEvent(keep, merged, 1, AppClock.Now, ReservationRig.ActorId));

        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE Id = {guest} AND CustomerId = {keep}").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Object = 'Reservation' AND ObjectId = {reservation} AND Action = 'Khách ở phòng #{guest} của phòng-đơn {room}: CustomerId: {merged} → {keep} (gộp khách)'")
            .Should().Be(1, "nhật ký của module nằm dưới đơn (A-146)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Object = 'ReservationRoomCustomer'").Should().Be(0);
    }
}
