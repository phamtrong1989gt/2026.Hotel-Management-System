using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// dev chốt 2026-12-04 (decisions #101): giờ nhận / trả THỰC TẾ người dùng xác nhận lúc Check-in / Check-out — mặc định giờ máy chủ, sửa được trong giới hạn
/// (không sau hiện tại · Check-in không trước ngày hệ thống · Check-out không trước giờ nhận thực tế), sai ⇒ lỗi ĐÚNG Ô, không ghi gì; nhật ký ghi giờ thực tế + «người dùng chỉnh».
/// Đột biến (đã chạy, khôi phục ngay): bỏ kiểm «sau hiện tại» ở <see cref="ReservationActualTimeRules.CheckInIssue"/> ⇒ <c>CheckIn_GioTuongLai_LoiDungO_KhongGhi</c> đỏ;
/// ghi <c>now</c> thay giờ gửi ⇒ <c>CheckIn_GioDaSua_GhiDungGio_KhachVaSuKienCungGio</c> đỏ.
/// </summary>
public sealed class ReservationActualTimeTests : IDisposable
{
    private const int Customer = 501;
    private readonly ReservationRig _rig = new();

    private CheckInCommand CheckIn(int room, DateTime? actual, string requestId) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = _rig.Room101, ExpectedDate = "2026-11-21", AcknowledgedWarnings = true,
        ActualCheckInTime = actual, RequestId = requestId,
    };

    private (int Reservation, int Room, ReservationRequest Request) Ready()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00011", roomId: _rig.Room101);
        var r = _rig.Request();
        r.Customers.Add(1, Customer, "Lê Văn C");
        _rig.SeedGuest(room, Customer);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Adults = 1 WHERE Id = {room}");
        return (reservation, room, r);
    }

    [Fact]
    public void Rules_GioiHan_TheoPhut()
    {
        var now = new DateTime(2026, 11, 21, 10, 50, 40);
        var day = new DateTime(2026, 11, 21);
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 11, 21, 10, 50, 0), now, day).Should().BeNull("cùng phút với giờ máy chủ — mặc định không bị từ chối oan");
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 11, 21, 10, 51, 0), now, day).Should().Be(ReservationActualTimeRules.MsgCheckInAfterNow);
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 11, 20, 23, 59, 0), now, day).Should().Be(ReservationActualTimeRules.MsgCheckInBeforeDay);
        ReservationActualTimeRules.CheckOutIssue(new DateTime(2026, 11, 21, 9, 0, 0), now, day, new DateTime(2026, 11, 21, 9, 30, 0)).Should().Be(ReservationEditRules.MsgActualBeforeIn);
        ReservationActualTimeRules.CheckOutIssue(new DateTime(2026, 11, 21, 11, 0, 0), now, day, null).Should().Be(ReservationEditRules.MsgActualAfterNow);
        ReservationActualTimeRules.CheckOutIssue(new DateTime(2026, 11, 21, 10, 0, 0), now, day, new DateTime(2026, 11, 20, 14, 0, 0)).Should().BeNull();
        ReservationActualTimeRules.CheckOutIssue(new DateTime(2026, 11, 20, 23, 0, 0), now, day, new DateTime(2026, 11, 20, 14, 0, 0)).Should().Be(ReservationActualTimeRules.MsgCheckOutBeforeDay, "ngày của ô = ngày hệ thống (#102)");
        ReservationActualTimeRules.LogText(new DateTime(2026, 11, 21, 8, 5, 0), now, now).Should().Be("21/11/2026 08:05 (người dùng chỉnh, giờ máy chủ 10:50)");
        ReservationActualTimeRules.LogText(new DateTime(2026, 11, 21, 10, 50, 0), now, now).Should().Be("21/11/2026 10:50");
    }

    /// <summary>ĐỔI 2026-12-04 theo dev (decisions #102 mục 4, 7): mốc mặc định = NGÀY HỆ THỐNG + giờ hiện tại; «bây giờ» để so = cuối ngày hệ thống khi ngày đồng hồ đã qua nó.</summary>
    [Fact]
    public void Rules_NgayHeThongTreNgayDongHo_MacDinhVaGioiHanTheoNgayHeThong()
    {
        var sys = new DateTime(2026, 12, 1);
        var clock = new DateTime(2026, 12, 4, 15, 30, 20);   // dev: hệ thống 01/12, đồng hồ 04/12
        ReservationActualTimeRules.DefaultStamp(clock, sys).Should().Be(new DateTime(2026, 12, 1, 15, 30, 20), "ngày = ngày hệ thống, giờ = giờ hiện tại");
        ReservationActualTimeRules.BusinessNow(clock, sys).Should().Be(new DateTime(2026, 12, 2).AddTicks(-1), "cả ngày hệ thống đã là quá khứ");
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 12, 1, 23, 50, 0), clock, sys).Should().BeNull();
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 12, 2, 0, 10, 0), clock, sys).Should().Be(ReservationActualTimeRules.MsgCheckInAfterNow, "không sang ngày sau ngày hệ thống");
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 11, 30, 23, 0, 0), clock, sys).Should().Be(ReservationActualTimeRules.MsgCheckInBeforeDay);
        ReservationActualTimeRules.CheckOutIssue(new DateTime(2026, 12, 1, 23, 59, 0), clock, sys, new DateTime(2026, 11, 29, 14, 0, 0)).Should().BeNull();
        ReservationActualTimeRules.CheckOutIssue(new DateTime(2026, 12, 4, 15, 0, 0), clock, sys, new DateTime(2026, 11, 29, 14, 0, 0)).Should().Be(ReservationEditRules.MsgActualAfterNow, "giờ ngày ĐỒNG HỒ không còn hợp lệ");
        ReservationActualTimeRules.LogText(new DateTime(2026, 12, 1, 15, 30, 0), ReservationActualTimeRules.DefaultStamp(clock, sys), clock).Should().Be("01/12/2026 15:30", "giữ mặc định ⇒ không ghi «người dùng chỉnh»");

        var same = new DateTime(2026, 12, 1, 10, 0, 0);   // cùng ngày ⇒ = giờ thật
        ReservationActualTimeRules.BusinessNow(same, sys).Should().Be(same);
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 12, 1, 10, 1, 0), same, sys).Should().Be(ReservationActualTimeRules.MsgCheckInAfterNow);
    }

    /// <summary>#102 mục 7: khách đến 23:50, 00:10 (đồng hồ đã sang ngày) mới bấm — ngày hệ thống chưa đóng ⇒ mặc định 00:10 CỦA NGÀY HỆ THỐNG, sửa về 23:50 được.</summary>
    [Fact]
    public void Rules_CheckInMuonQuaNuaDem_NgayTheoNgayHeThong_NhapLai2350Duoc()
    {
        var sys = new DateTime(2026, 12, 1);
        var clock = new DateTime(2026, 12, 2, 0, 10, 0);
        ReservationActualTimeRules.CheckInDefault(clock, sys, hourly: false).Should().Be(new DateTime(2026, 12, 1, 23, 59, 0), "A-233 (A1-1): Check-in thuê ngày đã qua nửa đêm ⇒ mặc định 23:59 của ngày hệ thống");
        ReservationActualTimeRules.DefaultStamp(clock, sys).Should().Be(new DateTime(2026, 12, 1, 0, 10, 0), "mọi mốc khác giữ «ngày hệ thống + giờ hiện tại»");
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 12, 1, 23, 50, 0), clock, sys).Should().BeNull("giờ thật khách đến");
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 12, 1, 23, 59, 0), clock, sys).Should().BeNull("giữ mặc định thuê ngày");
        ReservationActualTimeRules.CheckInIssue(new DateTime(2026, 12, 1, 0, 10, 0), clock, sys).Should().BeNull("giữ mặc định thuê giờ");
    }

    /// <summary>A-233 (A1-1) — ĐỔI: phòng-đơn thuê NGÀY, ngày hệ thống 21/11/2026 của rig đã trễ đồng hồ thật ⇒ mặc định Check-in 23:59 (trước: 21/11 + giờ hiện tại).</summary>
    [Fact]
    public async Task Precheck_MacDinh_DongHoQuaNgayHeThong_2359_VaGioChuanNhan_KemMocGio()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET SettingCheckInTime = '14:00' WHERE Id = 1");
        var (_, room, r) = Ready();
        AppClock.Now.Date.Should().BeAfter(ReservationRig.Today, "tiền đề: đồng hồ đã qua ngày hệ thống của rig");

        var pre = await r.Service.GetCheckInPrecheck(room);

        pre.Status.Should().BeTrue(pre.Message);
        pre.Data.DefaultActualCheckInTime.Should().Be(ReservationRig.Today.AddHours(23).AddMinutes(59));
        pre.Data.TimeMarks!.CheckInDefault.Should().Be(pre.Data.DefaultActualCheckInTime);
        pre.Data.CheckInTimeStandard.Should().Be("14:00");
    }

    [Fact]
    public async Task CheckIn_KhongGuiGio_DongHoQuaNgayHeThong_Ghi2359NgayHeThong()
    {
        var (_, room, r) = Ready();
        AppClock.Now.Date.Should().BeAfter(ReservationRig.Today, "rig: ngày hệ thống 21/11/2026 trễ ngày đồng hồ — đúng ca dev báo");
        var expected = ReservationRig.Today.AddHours(23).AddMinutes(59);

        var result = await r.Service.CheckIn(CheckIn(room, null, "at-0"));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND ActualCheckInTime = '{ReservationRig.Text(expected)}'")
            .Should().Be(1, "trống ⇒ mốc mặc định MỚI của A-233: 23:59 ngày hệ thống");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CheckInTime = '{ReservationRig.Text(expected)}'")
            .Should().Be(1, "khách nhận cùng giờ thực tế");
        r.Events.Published.Select(x => x.Event).OfType<ReservationRoomCheckedInEvent>().Single().ActualCheckInTime.Should().Be(expected);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%người dùng chỉnh%'").Should().Be(0);
    }

    [Fact]
    public async Task CheckIn_MuonQuaNuaDem_2350CuaNgayHeThong_DuocGhi_DemTinhNgayHeThong()
    {
        var (_, room, r) = Ready();
        var late = ReservationRig.Today.AddHours(23).AddMinutes(50);   // khách đến 23:50 ngày hệ thống; đồng hồ đã qua ngày (rig: ngày đồng hồ > 21/11)

        var result = await r.Service.CheckIn(CheckIn(room, late, "at-late"));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND ActualCheckInTime = '{ReservationRig.Text(late)}' AND StatusDateSystem = '2026-11-21'")
            .Should().Be(1, "ngày nghiệp vụ = ngày hệ thống chưa đóng (#102 mục 7)");
    }

    [Fact]
    public async Task CheckIn_GioDaSua_GhiDungGio_KhachVaSuKienCungGio()
    {
        var (_, room, r) = Ready();
        var actual = ReservationRig.Today.AddHours(9).AddMinutes(15).AddSeconds(42);   // 21/11 09:15:42 — ngày hệ thống, trước hiện tại

        var result = await r.Service.CheckIn(CheckIn(room, actual, "at-1"));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        var stamp = ReservationRig.Text(ReservationRig.Today.AddHours(9).AddMinutes(15));   // bỏ giây
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND ActualCheckInTime = '{stamp}'").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CheckInTime = '{stamp}'").Should().Be(1, "khách gán lúc Booked nhận đúng giờ thực tế (R-06-05-19)");
        r.Events.Published.Select(x => x.Event).OfType<ReservationRoomCheckedInEvent>().Single().ActualCheckInTime.Should().Be(ReservationRig.Today.AddHours(9).AddMinutes(15));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%giờ nhận thực tế 21/11/2026 09:15 (người dùng chỉnh%'").Should().Be(1, "nhật ký ghi giờ thực tế + đã chỉnh tay");
    }

    [Fact]
    public async Task CheckIn_GioTuongLai_LoiDungO_KhongGhi()
    {
        var (_, room, r) = Ready();

        var result = await r.Service.CheckIn(CheckIn(room, AppClock.Now.AddHours(2), "at-2"));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(ReservationActualTimeRules.MsgCheckInAfterNow);
        result.Field.Should().Be(nameof(CheckInCommand.ActualCheckInTime), "lỗi đỏ TRÊN ô giờ nhận");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 1 AND ActualCheckInTime IS NULL").Should().Be(1, "không ghi gì");
    }

    [Fact]
    public async Task CheckIn_GioTruocNgayHeThong_LoiDungO()
    {
        var (_, room, r) = Ready();

        var result = await r.Service.CheckIn(CheckIn(room, ReservationRig.Today.AddHours(-1), "at-3"));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(ReservationActualTimeRules.MsgCheckInBeforeDay);
        result.Field.Should().Be(nameof(CheckInCommand.ActualCheckInTime));
    }

    [Fact]
    public async Task CheckOut_GioTruocGioNhan_HoacTuongLai_LoiDungO_KhongCanMaSuaGio()
    {
        var start = ReservationRig.Today.AddHours(10);
        var (reservation, room) = _rig.SeedBooking("BK-2026-00012", roomId: _rig.Room101, checkIn: start.AddHours(4), days: 1);   // trả T+1 = ngày HT + 1 ⇒ không rời sớm (không bị chặn SHORTEN_FORBIDDEN trước kiểm giờ)
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '2026-11-21' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        CheckOutCommand Cmd(DateTime actual, string id) => new()
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, ExpectedDate = "2026-11-21", ActualCheckOutTime = actual, RequestId = id,
        };

        var before = await _rig.Request().Service.CheckOut(Cmd(start.AddHours(-1), "ao-1"), false);
        before.Status.Should().BeFalse();
        before.Message.Should().Be(ReservationEditRules.MsgActualBeforeIn);
        before.Field.Should().Be(nameof(CheckOutCommand.ActualCheckOutTime));

        var future = await _rig.Request().Service.CheckOut(Cmd(AppClock.Now.AddHours(3), "ao-2"), false);
        future.Message.Should().Be(ReservationEditRules.MsgActualAfterNow);
        future.Field.Should().Be(nameof(CheckOutCommand.ActualCheckOutTime));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND ActualCheckOutTime IS NULL").Should().Be(1, "không ghi gì");
    }

    public void Dispose() => _rig.Dispose();
}
