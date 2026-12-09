using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// ĐỢT 3 (A-127) — hoàn tác MỘT phòng-đơn: K10 UndoCheckIn (F-06-10), K11 UndoCheckOut (F-06-14), K12 UndoCancel (F-06-15). Test HÀNH VI trên SQLite + VW-06 THẬT của Folio (lessons #29):
/// ngoài ngày / quá CF-48 / còn giao dịch hiệu lực / còn phí huỷ / phòng bị giữ ⇒ chặn, khôi phục trạng thái + ngày + giá đúng, StatusChangedAt = giờ hoàn tác, lý do bắt buộc, IDOR, RequestId (ERR-DUP),
/// ERR-STATE / ERR-DAY, thứ tự khoá, sự kiện trong giao dịch, bên nhận EV-27 từ chối ⇒ rollback. Reservation KHÔNG ghi <c>Transaction</c>.
/// Đột biến đã chạy 2026-12-01 (bản sao ngoài cây git — lessons #3), 15 / 15 ĐỎ đúng ca: bỏ CF-48 · bỏ kiểm giao dịch hiệu lực · bỏ «cùng ngày» K10 · bỏ so ExpectedRoomId K10 · lý do trống vẫn qua K11
/// · bỏ INV-15 K11 · bỏ CON_PHI_HUY · Folio không công bố phí huỷ · StatusChangedAt trống K11 · khôi phục đêm cắt · không khôi phục ngày K12 · không bỏ gán phòng · bỏ kiểm tồn · bỏ bắt EventRejected
/// · luôn khôi phục ngày K10 (ca luật thuần).
/// </summary>
public sealed class ReservationUndoTests : IDisposable
{
    private const string Today = "2026-11-21";
    private readonly ReservationRig _rig = new();

    /// <summary>Đơn + MỘT phòng-đơn ở trạng thái <paramref name="status"/> (đơn cùng trạng thái), đổi trạng thái hôm nay (<paramref name="statusDate"/>), mọi đêm có dòng giá 0 cùng trạng thái.</summary>
    private (int Reservation, int Room) Seed(EReservationRoomStatus status, int? roomId, string reference = "BK-2026-00001", string statusDate = Today, string? prevDate = null,
        DateTime? changedAt = null, int fromDay = 0, int days = 2, int? housekeeping = null)
    {
        var start = ReservationRig.Today.AddDays(fromDay).AddHours(14);
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: start, days: days);
        var code = (int)status;
        string Q(string? v) => v is null ? "NULL" : $"'{v}'";
        var actualIn = status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout ? ReservationRig.Text(start) : null;
        var actualOut = status == EReservationRoomStatus.Checkout ? ReservationRig.Text(ReservationRig.Today.AddHours(10)) : null;
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {code}, StatusDateSystem = {Q(statusDate)}, PrevStatusDateSystem = {Q(prevDate)}, "
            + $"StatusChangedAt = {Q(changedAt is { } c ? ReservationRig.Text(c) : null)}, ActualCheckInTime = {Q(actualIn)}, ActualCheckOutTime = {Q(actualOut)}, "
            + $"PrevHousekeepingStatus = {(housekeeping is { } h ? h.ToString() : "NULL")} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {code} WHERE Id = {reservation}");
        for (var night = start.Date; night < start.Date.AddDays(days); night = night.AddDays(1))
            _rig.SeedPrice(room, night, 0, physicalRoom: roomId, status: code);
        return (reservation, room);
    }

    private static UndoReservationRoomCommand Undo(int room, EReservationRoomStatus expected, int? expectedRoom, string requestId = "u-1", string date = Today, string? reason = "khách đổi ý")
        => new() { ReservationRoomId = room, ExpectedStatus = expected, ExpectedRoomId = expectedRoom, ExpectedDate = date, Reason = reason, RequestId = requestId };

    private static DateTime Recent(int minutesAgo) => AppClock.Now.AddMinutes(-minutesAgo);

    // ─────────────── K10 hoàn tác Check-in ───────────────

    [Fact]
    public async Task UndoCheckIn_DuDieuKien_VeBooked_XoaMoc_TangDem_GiuPhong_GiaStatus1_DonBooked_Ev25TrongGiaoDich()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(5));
        var r = _rig.Request();
        var result = await r.Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 1 AND StatusDateSystem IS NULL AND PrevStatusDateSystem IS NULL AND ActualCheckInTime IS NULL "
            + $"AND StatusChangedAt IS NULL AND CheckInUndoCount = 1 AND RoomId = {_rig.Room101} AND CheckInTime = '2026-11-21 14:00:00' AND UpdatedUser = {ReservationRig.ActorId}")
            .Should().Be(1, "R-06-10-12, -13, -14");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND (Status <> 1 OR RoomId IS NULL)").Should().Be(0, "dòng giá về 1, giữ RoomId");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 1").Should().Be(1, "BR-M06-004");
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomCheckInUndoneEvent).Which.InTransaction.Should().BeTrue();
        ((ReservationRoomCheckInUndoneEvent)r.Events.Published.Single(x => x.Event is ReservationRoomCheckInUndoneEvent).Event).Reason.Should().Be("khách đổi ý");
        r.Journal.Should().ContainInOrder($"rooms:{_rig.Room101}:Shared", $"reservation:{reservation}", $"reservationRoom:{room}");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'UndoCheckIn: phòng-đơn%'").Should().Be(6, "MỖI trường một dòng (R-06-10-20) + dòng Status có lý do");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'UndoCheckIn: đơn%Status: Checkin → Booked%'").Should().Be(1);
        _rig.Transactions().Should().Be(0, "hoàn tác KHÔNG ghi giao dịch tiền");
    }

    [Fact]
    public async Task UndoCheckIn_KhoiPhucNgayTruoc_NeuNhoHonNgayHeThong()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, prevDate: "2026-11-19", changedAt: Recent(1));
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101))).Status.Should().BeTrue();
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND StatusDateSystem = '2026-11-19' AND PrevStatusDateSystem IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task UndoCheckIn_QuaCF48_ChanQuaThoiHan_MocTrongCungChan_TangCF48ThiDuoc()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(20));
        var late = await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-late"));
        late.Data.ResultCode.Should().Be("QUA_THOI_HAN_HOAN_TAC");
        late.Message.Should().Be("Đã quá 15 phút kể từ lúc Check-in, không hoàn tác được", "CF-48 trống đọc là 15");
        _rig.Requests().Should().Be(0, "vướng KHÔNG lưu theo RequestId");

        var (_, blank) = Seed(EReservationRoomStatus.Checkin, _rig.Room102, "BK-2026-00002");
        (await _rig.Request().Service.UndoCheckIn(Undo(blank, EReservationRoomStatus.Checkin, _rig.Room102, "u-blank"))).Data.ResultCode
            .Should().Be("QUA_THOI_HAN_HOAN_TAC", "StatusChangedAt trống ⇒ quá hạn, KHÔNG dùng ActualCheckInTime (R-06-10-5)");

        _rig.Base.Execute("UPDATE \"Hotel\" SET CheckInUndoWithinMinutes = 30 WHERE Id = 1");
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-30"))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task UndoCheckIn_ConGiaoDichHieuLuc_Chan_GiaoDichDaHuyKhongChan()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(2));
        var tx = _rig.SeedTransaction(reservation, null, room, 300_000, "ROOM_DAY");   // ghi ở sổ quỹ chung nhưng phát sinh ở phòng-đơn này
        var blocked = await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-tx"));
        blocked.Data.ResultCode.Should().Be("HAS_ACTIVE_TRANSACTION");
        blocked.Message.Should().Be("Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3").Should().Be(1);

        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {tx}");   // đã huỷ (trang 100)
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-tx2"))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task UndoCheckIn_LyDoTrong_ReasonRequired_LyDoQuaDai_LoiO_KhongDoiGi()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(2));
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-e", reason: "   "))).Data.ResultCode.Should().Be("REASON_REQUIRED");
        var tooLong = await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-l", reason: new string('x', 501)));
        tooLong.Status.Should().BeFalse();
        tooLong.Message.Should().Be("Lý do tối đa 500 ký tự");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND CheckInUndoCount = 0").Should().Be(1);
    }

    [Fact]
    public async Task UndoCheckIn_KhacNgayHeThong_ErrState_LuuRequestId_ErrDay_KhongLuu_GuiLai_ErrDup_Idor()
    {
        var (_, old) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, statusDate: "2026-11-20", changedAt: Recent(2));
        (await _rig.Request().Service.UndoCheckIn(Undo(old, EReservationRoomStatus.Checkin, _rig.Room101, "u-old"))).Data.ResultCode.Should().Be("ERR-STATE", "R-06-10-3");
        _rig.Requests().Should().Be(1, "ERR-STATE lưu theo RequestId");

        var (_, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room102, "BK-2026-00002", changedAt: Recent(2));
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room102, "u-day", date: "2026-11-20"))).Data.ResultCode.Should().Be("ERR-DAY");
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "u-room"))).Data.ResultCode.Should().Be("ERR-STATE", "ExpectedRoomId lệch");
        _rig.Requests().Should().Be(2, "ERR-DAY KHÔNG lưu");

        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room102, "u-ok"))).Status.Should().BeTrue();
        var again = await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room102, "u-ok"));
        again.Data.IsDuplicate.Should().BeTrue("ERR-DUP trả kết quả cũ");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckInUndoCount = 1").Should().Be(1, "không ghi lần hai");

        var (_, other) = _rig.SeedBooking("BK-2026-00099", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, RoomId = {_rig.OtherRoom}, StatusDateSystem = '{Today}', StatusChangedAt = '{ReservationRig.Text(Recent(1))}' WHERE Id = {other}");
        (await _rig.Request().Service.UndoCheckIn(Undo(other, EReservationRoomStatus.Checkin, _rig.OtherRoom, "u-idor"))).Status.Should().BeFalse("phòng-đơn khách sạn khác (IDOR)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {other} AND Status = 3").Should().Be(1);
    }

    // ─────────────── K11 hoàn tác Check-out ───────────────

    [Fact]
    public async Task UndoCheckOut_DuDieuKien_VeCheckin_KhoiPhucNgay_MocGioHoanTac_GiuDemCat_Ev27MangTrangThaiBuongPhong()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, prevDate: "2026-11-20", changedAt: Recent(30), fromDay: -1, days: 3, housekeeping: 2);
        _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET IsEffective = 0 WHERE ReservationRoomId = {room} AND Date = '2026-11-22 00:00:00'");   // đêm đã cắt khi rời sớm
        var before = AppClock.Now.AddSeconds(-1);
        var r = _rig.Request();
        var result = await r.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND StatusDateSystem = '2026-11-20' AND PrevStatusDateSystem IS NULL "
            + "AND PrevHousekeepingStatus IS NULL AND ActualCheckOutTime IS NULL AND ActualCheckInTime IS NOT NULL AND CheckOutTime = '2026-11-23 12:00:00'").Should().Be(1, "R-06-14-10, -11");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND StatusChangedAt >= '{ReservationRig.Text(before)}'").Should().Be(1, "StatusChangedAt = giờ hoàn tác (OQ-M06-079)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Status <> 3").Should().Be(0);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 0").Should().Be(1, "KHÔNG khôi phục đêm đã cắt (R-06-14-11)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 3").Should().Be(1, "SM-01: đơn về Checkin");
        var ev = r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomCheckOutUndoneEvent).Subject;
        ev.InTransaction.Should().BeTrue();
        var payload = (ReservationRoomCheckOutUndoneEvent)ev.Event;
        payload.PrevHousekeepingStatus.Should().Be((EHousekeepingStatus)2);
        payload.ActualCheckOutTime.Should().Be(ReservationRig.Today.AddHours(10), "giờ rời thực TRƯỚC khi xoá");
        payload.RoomId.Should().Be(_rig.Room101);
        // Review lần 3 đợt #107 (decisions #108): ghim thứ tự khoá — applock tồn (A-109, #107 mục 3) TRƯỚC khoá ĐỘC QUYỀN Room (TX-04) rồi Reservation → ReservationRoom (A-146);
        // dời applock xuống sau khoá Room ⇒ đỏ (chạy thật có thể bế tắc 1205 với lệnh lấy applock trước).
        r.Journal.Should().ContainInOrder("availability:65:tx=True", $"rooms:{_rig.Room101}:Exclusive", $"reservation:{reservation}", $"reservationRoom:{room}");
        // Review lần 4 (decisions #109 B2): ghim cả ĐẦU chuỗi — khoá ngày hệ thống rồi applock tồn là HAI bước đầu tiên (khuôn ThemPhong ở ReservationEditTests)
        r.Journal.Should().StartWith(["date:65:tx=True", "availability:65:tx=True"], "khoá ngày hệ thống → applock tồn TRƯỚC mọi khoá / lần đọc khác (A-109)");
        _rig.Transactions().Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'UndoCheckOut: đơn BK-2026-00001: Status: Checkout → Checkin'").Should().Be(1, "dòng nhật ký Reservation.Status (R-06-14-17)");
    }

    [Fact]
    public async Task UndoCheckOut_PhongDaCoPhongDonKhacGiu_GateBlocked_KhongDoiGi()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, changedAt: Recent(30), fromDay: -1, days: 2);
        _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room101, checkIn: ReservationRig.Today.AddHours(15), days: 1);   // khách mới vào phòng 101 hôm nay
        var result = await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101));

        result.Data.ResultCode.Should().Be("GATE_BLOCKED");
        result.Message.Should().Be("Phòng 101 đã có phòng-đơn khác giữ (đơn BK-2026-00002), không hoàn tác Check-out được.");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND ActualCheckOutTime IS NOT NULL").Should().Be(1);
    }

    [Fact]
    public async Task UndoCheckOut_CoTienGio_NhacKhongChan_LyDoTrong_ErrState_KhacNgay()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, changedAt: Recent(30));
        (await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "o-e", reason: null))).Data.ResultCode.Should().Be("REASON_REQUIRED");
        _rig.SeedTransaction(reservation, room, room, 150_000, "ROOM_HOUR");
        var r = _rig.Request();
        var ok = await r.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101, "o-h"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        ok.Data.Warnings.Should().ContainSingle(x => x.StartsWith("Phòng-đơn đã ghi tiền giờ"), "R-06-14-14 nhắc, KHÔNG chặn");

        var (_, old) = Seed(EReservationRoomStatus.Checkout, _rig.Room102, "BK-2026-00003", statusDate: "2026-11-20", changedAt: Recent(30));
        (await _rig.Request().Service.UndoCheckOut(Undo(old, EReservationRoomStatus.Checkout, _rig.Room102, "o-old"))).Data.ResultCode.Should().Be("ERR-STATE", "R-06-14-3");
    }

    [Fact]
    public async Task UndoCheckOut_BenNhanEv27TuChoi_Rollback_TraMaBenNhan_KhongLuuRequestId()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, changedAt: Recent(30));
        var r = _rig.Request();
        r.Events.Reject = e => e is ReservationRoomCheckOutUndoneEvent ? new EventRejectedException("HK_FAILED", "Buồng phòng không cập nhật được") : null;
        var result = await r.Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room101));

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("HK_FAILED");
        result.Message.Should().Be("Buồng phòng không cập nhật được");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND ActualCheckOutTime IS NOT NULL").Should().Be(1, "phòng-đơn vẫn Checkout (R-06-14-16)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'UndoCheckOut:%'").Should().Be(0, "nhật ký lùi cùng giao dịch");
        _rig.Requests().Should().Be(0);
    }

    // ─────────────── K12 hoàn tác Huỷ / NoShow ───────────────

    [Fact]
    public async Task UndoCancel_Huy_VeBooked_KhoiPhucNgay_MocGioHoanTac_GiuPhong_DonBooked_Ev28()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Cancel, _rig.Room101, prevDate: "2026-11-18", changedAt: Recent(60));
        var r = _rig.Request();
        var result = await r.Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 1 AND StatusDateSystem = '2026-11-18' AND PrevStatusDateSystem IS NULL AND RoomId = {_rig.Room101} "
            + $"AND StatusChangedAt >= '{ReservationRig.Text(Recent(1))}'").Should().Be(1, "R-06-15-11");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND (Status <> 1 OR RoomId IS NULL)").Should().Be(0);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 1").Should().Be(1);
        var ev = (ReservationRoomCancelUndoneEvent)r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomCancelUndoneEvent).Subject.Event;
        ev.PreviousKind.Should().Be(EReservationRoomStatus.Cancel);
        ev.ReleasedRoomId.Should().BeNull();
        r.Events.Published.Should().NotContain(x => x.Event is ReservationRoomCancelledEvent || x.Event is ReservationCreatedEvent, "KHÔNG phát EV-01 / EV-09");
        r.Journal.Should().ContainInOrder("availability:65:tx=True", $"rooms:{_rig.Room101}:Exclusive", $"reservation:{reservation}", $"reservationRoom:{room}");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'UndoCancel: đơn BK-2026-00001: Status: Cancel → Booked'").Should().Be(1, "dòng nhật ký Reservation.Status (R-06-15-17)");
    }

    [Fact]
    public async Task UndoCancel_NoShow_ExpectedStatusSai_ErrState_DungThiDuoc()
    {
        var (_, room) = Seed(EReservationRoomStatus.NoShow, null, changedAt: Recent(60));
        (await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "n-1"))).Data.ResultCode.Should().Be("ERR-STATE");
        var r = _rig.Request();
        var ok = await r.Service.UndoCancel(Undo(room, EReservationRoomStatus.NoShow, null, "n-2"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        ((ReservationRoomCancelUndoneEvent)r.Events.Published.Single(x => x.Event is ReservationRoomCancelUndoneEvent).Event).PreviousKind.Should().Be(EReservationRoomStatus.NoShow);
    }

    [Fact]
    public async Task UndoCancel_ConPhiHuy_ConPhiHuyChan_PhiDaHuyThiDuoc()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Cancel, null, changedAt: Recent(60));
        var fee = _rig.SeedTransaction(reservation, room, room, 250_000, "CANCEL_FEE");
        var blocked = await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "c-1"));
        blocked.Data.ResultCode.Should().Be("CON_PHI_HUY");
        blocked.Message.Should().StartWith("Phòng-đơn còn phí huỷ 250,000;");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 2").Should().Be(1);

        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {fee}");
        (await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "c-2"))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task UndoCancel_PhongDaBiGiu_VanHoanTac_BoGanPhong_DongGiaTuNgayHeThong_CanhBao()
    {
        var (_, room) = Seed(EReservationRoomStatus.Cancel, _rig.Room101, changedAt: Recent(60), fromDay: -1, days: 3);
        _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room101, checkIn: ReservationRig.Today.AddHours(14), days: 1);
        var r = _rig.Request();
        var result = await r.Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.RoomId.Should().BeNull();
        result.Data.Warnings.Should().ContainSingle(x => x.Contains("BK-2026-00002") && x.Contains("Xếp phòng lại"));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 1 AND RoomId IS NULL").Should().Be(1, "R-06-15-12");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND RoomId IS NULL").Should().Be(2, "đêm 21 và 22 (≥ ngày hệ thống)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Date = '2026-11-20 00:00:00' AND RoomId = {_rig.Room101}").Should().Be(1, "đêm đã qua giữ RoomId");
        ((ReservationRoomCancelUndoneEvent)r.Events.Published.Single(x => x.Event is ReservationRoomCancelUndoneEvent).Event).ReleasedRoomId.Should().Be(_rig.Room101);
    }

    [Fact]
    public async Task UndoCancel_VuotTon_HetPhong_MoiGiaTriCF16_DuPhongThiQua()
    {
        // ĐỔI 2026-12-04 theo dev — không cho đặt vượt (decisions #95, R-06-15-8): CF-16 trống / 0 / > 0 đều KHÔNG nới; thay ERR-LIMIT / cảnh báo «Vượt [N] phòng trống».
        var (_, room) = Seed(EReservationRoomStatus.Cancel, null, changedAt: Recent(60));
        _rig.SeedBooking("BK-2026-00002");   // hai phòng-đơn Booked khác cùng loại, cùng đêm ⇒ hết 2 phòng của loại
        var (other, _) = _rig.SeedBooking("BK-2026-00003");
        foreach (var (limit, requestId) in new[] { ("0", "s-1"), ("NULL", "s-2"), ("5", "s-3") })
        {
            _rig.Base.Execute($"UPDATE \"Hotel\" SET OverbookingLimit = {limit} WHERE Id = 1");
            var blocked = await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, requestId));
            blocked.Data.ResultCode.Should().Be("HET_PHONG", $"CF-16 = {limit} không còn cho vượt");
            blocked.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 21/11 đến 23/11");
        }

        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 2").Should().Be(1, "bị chặn ⇒ không đổi gì");
        _rig.Requests().Should().Be(0);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE ReservationId = {other}");   // trả lại một phòng
        var ok = await _rig.Request().Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, null, "s-4"));
        ok.Status.Should().BeTrue(ok.Message);
        ok.Data.Warnings.Should().NotContain(x => x.StartsWith("Vượt"));
    }

    [Fact]
    public async Task UndoCancel_CoPhong_TrongVatLy_NhungHetTon_HetPhong()
    {
        // [AI-PROPOSED] decisions #95 mục 6: phòng 101 trống vật lý (INV-15 qua) nhưng hai phòng-đơn CHƯA xếp đã giữ hết Tồn ⇒ quay lại Booked là đặt vượt ⇒ chặn.
        var (_, room) = Seed(EReservationRoomStatus.Cancel, _rig.Room101, changedAt: Recent(60));
        _rig.SeedBooking("BK-2026-00002");
        _rig.SeedBooking("BK-2026-00003");
        var r = _rig.Request();
        var result = await r.Service.UndoCancel(Undo(room, EReservationRoomStatus.Cancel, _rig.Room101, "c-1"));

        result.Data.ResultCode.Should().Be("HET_PHONG");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 2 AND RoomId = {_rig.Room101}").Should().Be(1);
        (await _rig.Request().Service.GetUndoPrecheck(room)).Data.BlockCode.Should().Be("HET_PHONG", "bước kiểm dùng CÙNG luật");
    }

    [Fact]
    public async Task UndoCancel_KhacNgay_ErrState_ErrDay_Idor()
    {
        var (_, old) = Seed(EReservationRoomStatus.Cancel, null, statusDate: "2026-11-20", changedAt: Recent(60));
        (await _rig.Request().Service.UndoCancel(Undo(old, EReservationRoomStatus.Cancel, null, "x-1"))).Data.ResultCode.Should().Be("ERR-STATE", "R-06-15-3");
        (await _rig.Request().Service.UndoCancel(Undo(old, EReservationRoomStatus.Cancel, null, "x-2", date: "2026-11-22"))).Data.ResultCode.Should().Be("ERR-DAY");

        var (_, other) = _rig.SeedBooking("BK-2026-00099", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2, StatusDateSystem = '{Today}' WHERE Id = {other}");
        (await _rig.Request().Service.UndoCancel(Undo(other, EReservationRoomStatus.Cancel, null, "x-3"))).Status.Should().BeFalse("IDOR");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {other} AND Status = 2").Should().Be(1);
    }

    // ─────────────── Vòng sửa theo review đợt 3 ───────────────

    [Fact]
    public async Task UndoCheckIn_GiaoDichOFolioPhongDonKhacCungDon_PhatSinhOPhongNay_Chan_GiaoDichCuaPhongKhacKhongChan()
    {
        var (reservation, room) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(2));
        var other = _rig.SeedRoom(reservation, status: 3, roomId: _rig.Room102);
        var ownTx = _rig.SeedTransaction(reservation, other, room, 50_000);   // ghi ở Folio phòng-đơn KHÁC, phát sinh ở phòng-đơn này (R-06-10-7: MỌI Folio của đơn)
        _rig.SeedTransaction(reservation, other, other, 70_000);              // của phòng-đơn khác ⇒ không tính
        (await _rig.Request().Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "o-1"))).Data.ResultCode.Should().Be("HAS_ACTIVE_TRANSACTION");

        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {ownTx}");
        var r = _rig.Request();
        var ok = await r.Service.UndoCheckIn(Undo(room, EReservationRoomStatus.Checkin, _rig.Room101, "o-2"));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 3").Should().Be(1, "còn phòng-đơn Checkin khác ⇒ đơn vẫn Checkin (R-06-10-15)");
    }

    [Fact]
    public async Task FolioKhongTraKetQua_GateUnavailable_K10_K12_VaXemTruoc_KhongDoiGi()
    {
        var (_, checkin) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(2));
        var (_, cancelled) = Seed(EReservationRoomStatus.Cancel, null, "BK-2026-00002", changedAt: Recent(60));
        IFolioBalanceView Down(IFolioBalanceView inner) => new UnavailableRoomFactsView(inner);

        var k10 = await _rig.Request(wrapBalance: Down).Service.UndoCheckIn(Undo(checkin, EReservationRoomStatus.Checkin, _rig.Room101, "g-1"));
        k10.Data.ResultCode.Should().Be("GATE_UNAVAILABLE", "kiểm tra không trả kết quả là vướng Chặn, KHÔNG phải «còn giao dịch» (R-06-14-7 / R-06-15-9)");
        k10.Message.Should().Be("Không kiểm tra được điều kiện của Folio");
        (await _rig.Request(wrapBalance: Down).Service.UndoCancel(Undo(cancelled, EReservationRoomStatus.Cancel, null, "g-2"))).Data.ResultCode.Should().Be("GATE_UNAVAILABLE");
        (await _rig.Request(wrapBalance: Down).Service.GetUndoPrecheck(checkin)).Data.BlockCode.Should().Be("GATE_UNAVAILABLE");
        (await _rig.Request(wrapBalance: Down).Service.GetUndoPrecheck(cancelled)).Data.BlockCode.Should().Be("GATE_UNAVAILABLE");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE (Id = {checkin} AND Status = 3) OR (Id = {cancelled} AND Status = 2)").Should().Be(2);
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task UndoCheckOut_LechExpectedRoomId_ErrState()
    {
        var (_, room) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, changedAt: Recent(30));
        (await _rig.Request().Service.UndoCheckOut(Undo(room, EReservationRoomStatus.Checkout, _rig.Room102, "e-1"))).Data.ResultCode.Should().Be("ERR-STATE", "R-06-14-8");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4").Should().Be(1);
    }

    [Fact]
    public async Task GetUndoPrecheck_XemTruoc_GateBlocked_NhacTienGio_ConPhiHuy_HetPhong_BoGanPhong()
    {
        var (reservation, checkout) = Seed(EReservationRoomStatus.Checkout, _rig.Room101, changedAt: Recent(30), fromDay: -1, days: 2);
        _rig.SeedTransaction(reservation, checkout, checkout, 150_000, "ROOM_HOUR");
        var held = (await _rig.Request().Service.GetUndoPrecheck(checkout)).Data;
        held.Kind.Should().Be("UndoCheckOut");
        held.BlockCode.Should().BeNull();
        held.Warnings.Should().ContainSingle(x => x.StartsWith("Phòng-đơn đã ghi tiền giờ"));
        _rig.SeedBooking("BK-2026-00009", roomId: _rig.Room101, checkIn: ReservationRig.Today.AddHours(15), days: 1);
        var blocked = (await _rig.Request().Service.GetUndoPrecheck(checkout)).Data;
        blocked.BlockCode.Should().Be("GATE_BLOCKED");
        blocked.BlockMessage.Should().Contain("BK-2026-00009");

        var (feeReservation, fee) = Seed(EReservationRoomStatus.Cancel, null, "BK-2026-00002", changedAt: Recent(60));
        _rig.SeedTransaction(feeReservation, fee, fee, 90_000, "CANCEL_FEE");
        var feeDto = (await _rig.Request().Service.GetUndoPrecheck(fee)).Data;
        feeDto.BlockCode.Should().Be("CON_PHI_HUY");
        feeDto.BlockMessage.Should().StartWith("Phòng-đơn còn phí huỷ 90,000;");

        var (_, noRoom) = Seed(EReservationRoomStatus.NoShow, null, "BK-2026-00003", changedAt: Recent(60), fromDay: 1, days: 1);
        _rig.SeedBooking("BK-2026-00004", checkIn: ReservationRig.Today.AddDays(1).AddHours(14), days: 1);
        _rig.SeedBooking("BK-2026-00005", checkIn: ReservationRig.Today.AddDays(1).AddHours(14), days: 1);
        _rig.Base.Execute("UPDATE \"Hotel\" SET OverbookingLimit = NULL WHERE Id = 1");   // ĐỔI 2026-12-04 (decisions #95): CF-16 trống (không giới hạn) KHÔNG còn nới
        var noStock = (await _rig.Request().Service.GetUndoPrecheck(noRoom)).Data;
        noStock.BlockCode.Should().Be("HET_PHONG");
        noStock.BlockMessage.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 22/11 đến 23/11");
        noStock.Warnings.Should().NotContain(x => x.StartsWith("Vượt"));

        var (_, released) = Seed(EReservationRoomStatus.Cancel, _rig.Room102, "BK-2026-00006", changedAt: Recent(60));
        _rig.SeedBooking("BK-2026-00007", roomId: _rig.Room102, checkIn: ReservationRig.Today.AddHours(14), days: 1);
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "103");   // (decisions #95) còn MỘT phòng của loại cho đêm 21–22 ⇒ không HET_PHONG, chỉ cảnh báo bỏ gán phòng
        var release = (await _rig.Request().Service.GetUndoPrecheck(released)).Data;
        release.BlockCode.Should().BeNull();
        release.Warnings.Should().ContainSingle(x => x.Contains("BK-2026-00007") && x.Contains("Xếp phòng lại"));
        _rig.Requests().Should().Be(0);
        _rig.Logs().Should().Be(0, "chỉ đọc");
    }

    // ─────────────── Hộp hoàn tác (chỉ đọc) ───────────────

    [Fact]
    public async Task GetUndoPrecheck_LoaiTheoTrangThai_KhacNgayKhongHien_XemTruocVuong()
    {
        var (_, checkin) = Seed(EReservationRoomStatus.Checkin, _rig.Room101, changedAt: Recent(20));
        var dto = (await _rig.Request().Service.GetUndoPrecheck(checkin)).Data;
        dto.Kind.Should().Be("UndoCheckIn");
        dto.Available.Should().BeTrue();
        dto.UndoWithinMinutes.Should().Be(15);
        dto.BlockCode.Should().Be("QUA_THOI_HAN_HOAN_TAC");

        var (_, cancelled) = Seed(EReservationRoomStatus.Cancel, null, "BK-2026-00002", statusDate: "2026-11-20");
        var other = (await _rig.Request().Service.GetUndoPrecheck(cancelled)).Data;
        other.Kind.Should().Be("UndoCancel");
        other.Available.Should().BeFalse("StatusDateSystem khác ngày hệ thống (R-06-15-22)");

        var (_, booked) = _rig.SeedBooking("BK-2026-00003");
        (await _rig.Request().Service.GetUndoPrecheck(booked)).Status.Should().BeFalse("Booked không có hoàn tác");
        _rig.Requests().Should().Be(0);
        _rig.Logs().Should().Be(0, "chỉ đọc");
    }

    public void Dispose() => _rig.Dispose();
}
