using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// HÀNH VI ba bên nhận K66 (F-05-03 R-05-03-24…30; A-117 mục 3, 6): EV-08 Check-out, EV-04 Đổi phòng (phòng cũ), EV-10 đóng ngày (CF-27). Chạy TRỰC TIẾP bên nhận trên SQLite (giao dịch của bên phát không cần cho luật).
/// K67 (EV-27 hoàn tác Check-out, A-146): bên nhận THẬT <see cref="HousekeepingCheckOutUndoneHandler"/> — trả trạng thái, mốc = giờ rời thực, EV-16, nhật ký; cập nhật sau giờ rời / trùng giá trị / thiếu Prev hoặc giờ rời ⇒ không ghi; lệch khách sạn ⇒ từ chối.
/// </summary>
public sealed class HousekeepingEventHandlerTests : IDisposable
{
    private static readonly DateTime CheckOutAt = new(2026, 12, 1, 11, 30, 0);
    private readonly HousekeepingRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    private static ReservationRoomCheckedOutEvent CheckedOut(int roomId, int hotelId = 1)
        => new(hotelId, 900, 901, roomId, HousekeepingRig.Today, CheckOutAt, EHousekeepingStatus.Clean);

    [Theory]
    [InlineData(2, null)]
    [InlineData(4, null)]                                 // DoNotDisturb cũng về Dirty khi khách đã rời (R-05-03-30)
    [InlineData(3, "2026-12-01 11:30:00")]                // mốc = đúng giờ rời thực ⇒ «không sau» ⇒ vẫn ghi
    public async Task CheckOut_DatDirty_MocBangGioRoiThuc(byte status, string? updatedAt)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, status, "ghi chú", updatedAt is null ? null : DateTime.Parse(updatedAt, System.Globalization.CultureInfo.InvariantCulture));
        var req = _rig.Request(HousekeepingRig.Dept1);

        await req.CheckedOut.HandleAsync(CheckedOut(room));

        _rig.Housekeeping(room).Should().StartWith("0|ghi chú|2026-12-01 11:30:00", "Dirty, mốc = ActualCheckOutTime, ghi chú giữ nguyên (R-05-03-24)");
        req.Events.StatusChanges.Should().ContainSingle().Which.NewStatus.Should().Be(EHousekeepingStatus.Dirty);
        _rig.Logs("Check-out: phòng 101: Trạng thái buồng phòng:%").Should().Be(1, "K66 vẫn ghi dòng đổi giá trị (R-05-03-36)");
    }

    [Fact]
    public async Task CheckOut_CoCapNhatSauGioRoi_HoacDaDirty_KhongGhi()
    {
        var later = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(later, 2, null, CheckOutAt.AddMinutes(1));
        var dirty = _rig.SeedSibling(1, later, "102");
        var req = _rig.Request(HousekeepingRig.Dept1);

        await req.CheckedOut.HandleAsync(CheckedOut(later));
        await req.CheckedOut.HandleAsync(CheckedOut(dirty));

        _rig.Status(later).Should().Be(2, "đã có cập nhật SAU giờ rời thực ⇒ không ghi, vẫn thành công");
        _rig.Housekeeping(dirty).Should().StartWith("0||", "phòng đã Dirty ⇒ không ghi thêm (mốc giữ trống)");
        req.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task CheckOut_LechKhachSanHoacKhongCoPhong_TuChoi_HandlerFailed()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var req = _rig.Request(HousekeepingRig.Dept1);

        var mismatch = () => req.CheckedOut.HandleAsync(CheckedOut(room, hotelId: 2));
        (await mismatch.Should().ThrowAsync<EventRejectedException>()).Which.Code.Should().Be(HousekeepingRules.CodeHandlerFailed);
        var none = () => req.CheckedOut.HandleAsync(CheckedOut(0));
        await none.Should().ThrowAsync<EventRejectedException>("không có phòng ⇒ Check-out không thành công (R-05-03-2)");
        _rig.Status(room).Should().Be(0);
    }

    [Fact]
    public async Task DoiPhong_PhongCuDirty_PhongMoiKhongDoi_ChayLaiKhongGhiLanHai()
    {
        var from = _rig.SeedRoom(1, "A", "101");
        var to = _rig.SeedSibling(1, from, "102");
        _rig.SetHousekeeping(from, 4);
        _rig.SetHousekeeping(to, 3);
        var req = _rig.Request(HousekeepingRig.Dept1);
        var ev = new ReservationRoomMovedEvent(1, 900, 901, from, to, 1, 1, CheckOutAt);

        await req.Moved.HandleAsync(ev);
        await req.Moved.HandleAsync(ev);

        _rig.Status(from).Should().Be(0, "phòng CŨ về Dirty kể cả DoNotDisturb (R-05-03-25, -30)");
        _rig.Status(to).Should().Be(3, "phòng mới không đổi");
        req.Events.StatusChanges.Should().ContainSingle("chạy lại không ghi lần hai");
    }

    [Fact]
    public async Task DongNgay_Cf27Bat_DatDirtyPhongDangO_TruDndDaDirtyCapNhatSauVaVuaCheckIn()
    {
        var occupied = _rig.SeedRoom(1, "A", "101");
        var dnd = _rig.SeedSibling(1, occupied, "102");
        var touched = _rig.SeedSibling(1, occupied, "103");
        var freshIn = _rig.SeedSibling(1, occupied, "104");
        var leaving = _rig.SeedSibling(1, occupied, "105");      // trả đúng ngày vừa đóng ⇒ không «đang ở»
        var closedAt = new DateTime(2026, 12, 1, 23, 50, 0);
        foreach (var r in new[] { occupied, dnd, touched, freshIn, leaving })
            _rig.SetHousekeeping(r, 2);
        _rig.SetHousekeeping(dnd, 4);
        _rig.SetHousekeeping(touched, 3, null, closedAt.AddMinutes(5));
        SeedStay(occupied, checkOut: "2026-12-03 12:00:00", actualIn: "2026-11-30 14:00:00");
        SeedStay(dnd, checkOut: "2026-12-03 12:00:00", actualIn: "2026-11-30 14:00:00");
        SeedStay(touched, checkOut: "2026-12-03 12:00:00", actualIn: "2026-11-30 14:00:00");
        SeedStay(freshIn, checkOut: "2026-12-03 12:00:00", actualIn: "2026-12-02 00:10:00");
        SeedStay(leaving, checkOut: "2026-12-01 12:00:00", actualIn: "2026-11-30 14:00:00");
        var req = _rig.Request(HousekeepingRig.Dept1);

        await req.DayClosed.HandleAsync(new NightAuditClosedEvent(1, 77, HousekeepingRig.Today, 0, 0, closedAt, 7));

        _rig.Status(occupied).Should().Be(0);
        _rig.Status(dnd).Should().Be(4, "bỏ qua DoNotDisturb (R-05-03-27)");
        _rig.Status(touched).Should().Be(3, "có cập nhật sau thời điểm đóng ngày");
        _rig.Status(freshIn).Should().Be(2, "khách vừa Check-in sau thời điểm đóng ngày");
        _rig.Status(leaving).Should().Be(2, "ngày trả không sau ngày vừa đóng");
        req.Events.StatusChanges.Select(x => x.RoomId).Should().Equal([occupied]);
    }

    [Fact]
    public async Task DongNgay_NhanVienVuaCapNhatGiuaLucQuetVaLucKhoa_DocLaiDuoiKhoa_KhongGhiDe()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 2);
        SeedStay(room, checkOut: "2026-12-03 12:00:00", actualIn: "2026-11-30 14:00:00");
        var closedAt = new DateTime(2026, 12, 1, 23, 50, 0);
        var rowLock = new ScriptedHousekeepingRowLock();
        var req = _rig.Request(HousekeepingRig.Dept1, rowLock);
        // Lúc quét phòng còn đủ điều kiện; ngay khi «giữ khoá» một nhân viên đã đặt Inspected SAU thời điểm đóng ngày (trong cùng giao dịch, giả lập ghi trước đó đã commit).
        rowLock.OnLock = id => req.Db.Database.ExecuteSqlRaw($"UPDATE \"Room\" SET HousekeepingStatus = 3, HousekeepingUpdatedAt = '2026-12-02 00:05:00' WHERE Id = {id}");

        await req.DayClosed.HandleAsync(new NightAuditClosedEvent(1, 77, HousekeepingRig.Today, 0, 0, closedAt, 7));

        rowLock.Calls.Should().ContainSingle().Which.Timeout.Should().Be(TimeSpan.FromSeconds(65), "mỗi phòng khoá hàng Room như R-05-03-27 (A-123, Q1)");
        _rig.Status(room).Should().Be(3, "đọc lại dưới khoá: cập nhật của nhân viên sau thời điểm đóng ngày THẮNG");
        req.Events.StatusChanges.Should().BeEmpty();
    }

    [Fact]
    public async Task DongNgay_MotPhongLoi_PhongKhacVanXuLy_KhongNemRaNgoai()
    {
        var broken = _rig.SeedRoom(1, "A", "101");
        var fine = _rig.SeedSibling(1, broken, "102");
        foreach (var r in new[] { broken, fine })
        {
            _rig.SetHousekeeping(r, 2);
            SeedStay(r, checkOut: "2026-12-03 12:00:00", actualIn: "2026-11-30 14:00:00");
        }
        var rowLock = new ScriptedHousekeepingRowLock();
        rowLock.Broken.Add(broken);
        var req = _rig.Request(HousekeepingRig.Dept1, rowLock);

        var run = () => req.DayClosed.HandleAsync(new NightAuditClosedEvent(1, 77, HousekeepingRig.Today, 0, 0, new DateTime(2026, 12, 1, 23, 50, 0), 7));

        await run.Should().NotThrowAsync("A-123: đóng ngày đã commit — lỗi của bên nhận không lan ra");
        _rig.Status(broken).Should().Be(2, "phòng lỗi không đổi");
        _rig.Status(fine).Should().Be(0, "một phòng lỗi KHÔNG dừng các phòng khác (R-05-03-27)");
        req.Events.StatusChanges.Select(x => x.RoomId).Should().Equal([fine]);
    }

    [Fact]
    public async Task DongNgay_Cf27Tat_KhongGhiGi()
    {
        var occupied = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(occupied, 2);
        SeedStay(occupied, checkOut: "2026-12-03 12:00:00", actualIn: "2026-11-30 14:00:00");
        _rig.Base.Execute("UPDATE \"Hotel\" SET ResetHousekeepingOnDayClose = 0 WHERE Id = 1");

        await _rig.Request(HousekeepingRig.Dept1).DayClosed.HandleAsync(new NightAuditClosedEvent(1, 77, HousekeepingRig.Today, 0, 0, new DateTime(2026, 12, 1, 23, 50, 0), 7));

        _rig.Status(occupied).Should().Be(2, "CF-27 tắt ⇒ bỏ qua (R-05-03-27)");
    }

    private static ReservationRoomCheckOutUndoneEvent CheckOutUndone(int roomId, EHousekeepingStatus? previous, int hotelId = 1, DateTime? actual = null)
        => new(hotelId, 900, 901, roomId, HousekeepingRig.Today, actual ?? CheckOutAt, previous, "khách ở thêm", "u-1");

    [Theory]
    [InlineData(null, EHousekeepingStatus.Clean)]                             // mốc trống ⇒ trả về (R-05-03-26)
    [InlineData("2026-12-01 11:30:00", EHousekeepingStatus.Inspected)]        // lần đặt Dirty của chính Check-out ghi ĐÚNG giờ rời thực ⇒ «không sau» ⇒ trả về
    [InlineData("2026-12-01 09:00:00", EHousekeepingStatus.DoNotDisturb)]
    public async Task HoanTacCheckOut_TraVeTrangThaiTruocCheckOut_MocBangGioRoiThuc_Ev16_NhatKy(string? updatedAt, EHousekeepingStatus previous)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 0, "ghi chú", updatedAt is null ? null : DateTime.Parse(updatedAt, System.Globalization.CultureInfo.InvariantCulture));
        var req = _rig.Request(HousekeepingRig.Dept1);

        await req.CheckOutUndone.HandleAsync(CheckOutUndone(room, previous));

        _rig.Housekeeping(room).Should().StartWith($"{(byte)previous}|ghi chú|2026-12-01 11:30:00", "trả PrevHousekeepingStatus, mốc = ActualCheckOutTime của EV-27, ghi chú giữ (R-05-03-26, -12)");
        var change = req.Events.StatusChanges.Should().ContainSingle().Subject;
        change.OldStatus.Should().Be(EHousekeepingStatus.Dirty);
        change.NewStatus.Should().Be(previous);
        _rig.Logs("Hoàn tác Check-out: phòng 101: Trạng thái buồng phòng:%").Should().Be(1, "K67 vẫn ghi dòng đổi giá trị (R-05-03-36)");
    }

    [Fact]
    public async Task HoanTacCheckOut_CoCapNhatSauGioRoi_TrungGiaTri_ThieuPrevHoacGioRoi_KhongGhi()
    {
        var later = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(later, 1, null, CheckOutAt.AddMinutes(5));          // buồng phòng đã bắt đầu dọn SAU giờ rời thực
        var same = _rig.SeedSibling(1, later, "102");
        _rig.SetHousekeeping(same, 2, null, CheckOutAt);
        var noPrev = _rig.SeedSibling(1, later, "103");
        var noActual = _rig.SeedSibling(1, later, "104");
        var req = _rig.Request(HousekeepingRig.Dept1);

        await req.CheckOutUndone.HandleAsync(CheckOutUndone(later, EHousekeepingStatus.Clean));
        await req.CheckOutUndone.HandleAsync(CheckOutUndone(same, EHousekeepingStatus.Clean));
        await req.CheckOutUndone.HandleAsync(CheckOutUndone(noPrev, null));
        await req.CheckOutUndone.HandleAsync(new ReservationRoomCheckOutUndoneEvent(1, 900, 901, noActual, HousekeepingRig.Today, null, EHousekeepingStatus.Clean, "x", "u-2"));

        _rig.Status(later).Should().Be(1, "có cập nhật SAU giờ rời thực ⇒ không trả (R-05-03-26)");
        _rig.Status(same).Should().Be(2, "giá trị trả về = hiện tại ⇒ không ghi");
        _rig.Status(noPrev).Should().Be(0, "không có PrevHousekeepingStatus ⇒ không trả");
        _rig.Status(noActual).Should().Be(0, "sự kiện không mang giờ rời thực ⇒ không so được mốc ⇒ không trả [AI-PROPOSED]");
        req.Events.Events.Should().BeEmpty("không ghi ⇒ không EV-16");
    }

    [Fact]
    public async Task HoanTacCheckOut_LechKhachSanHoacKhongCoPhong_TuChoi_HandlerFailed()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var req = _rig.Request(HousekeepingRig.Dept1);

        var mismatch = () => req.CheckOutUndone.HandleAsync(CheckOutUndone(room, EHousekeepingStatus.Clean, hotelId: 2));
        (await mismatch.Should().ThrowAsync<EventRejectedException>()).Which.Code.Should().Be(HousekeepingRules.CodeHandlerFailed);
        var none = () => req.CheckOutUndone.HandleAsync(CheckOutUndone(0, EHousekeepingStatus.Clean));
        await none.Should().ThrowAsync<EventRejectedException>("không có phòng ⇒ hoàn tác Check-out không thành công (R-05-03-26)");
        _rig.Status(room).Should().Be(0);
    }

    private void SeedStay(int roomId, string checkOut, string actualIn)
        => _rig.Base.SeedRaw("ReservationRoom", ("HotelId", 1), ("ReservationId", 1), ("RoomTypeId", 1), ("RoomId", roomId), ("Status", (byte)EReservationRoomStatus.Checkin),
            ("CheckInTime", "2026-11-30 14:00:00"), ("CheckOutTime", checkOut), ("ActualCheckInTime", actualIn), ("Price", 0), ("CreatedDate", "2026-01-01 00:00:00"));
}
