using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.RoomPlan;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// A-233 — MỐC GIỜ do máy chủ trả (<c>TimeMarks</c>; R-06-05-19, R-06-07-7, R-06-09-18, R-06-01-10), mốc 23:59 CHỈ cho Check-in thuê ngày khi đồng hồ đã qua ngày hệ thống (A1-1, bản thu hẹp) và MỘT đồng hồ
/// (R-11-01-14). Ngày hệ thống của giàn = 21/11/2026; đồng hồ đặt cố định theo từng ca, <c>UtcNow</c> CỐ Ý lệch xa để mã còn đọc <c>UtcNow</c> thì đỏ.
/// </summary>
[Collection("AppClockGlobal")]
public sealed class ReservationTimeMarksTests : IDisposable
{
    private readonly AppClockScope _clock = new(DateTimeKind.Local);
    private readonly ReservationRig _rig = new();

    private static DateTime Day => ReservationRig.Today;
    private static DateTime At(int days, int hour, int minute) => ReservationRig.Today.AddDays(days).AddHours(hour).AddMinutes(minute);

    public void Dispose()
    {
        _rig.Dispose();
        _clock.Dispose();
    }

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime Now => now;
        public DateTime UtcNow => now.AddDays(-40);
        public DateTimeKind Kind => DateTimeKind.Local;
    }

    private static void SetNow(DateTime now) => AppClock.SetInstance(new FixedClock(now));

    /// <summary>Ba nhánh đồng hồ: (giờ máy chủ, mặc định, mặc định Check-in thuê ngày, chặn dưới, chặn trên, giờ nghiệp vụ, chưa tới, đã qua).</summary>
    public static TheoryData<DateTime, DateTime, DateTime, DateTime, DateTime, DateTime, bool, bool> Branches => new()
    {
        { At(-1, 23, 30), At(-1, 23, 30), At(-1, 23, 30), At(-1, 0, 0), At(-1, 23, 30), At(0, 23, 30), true, false },   // chưa tới ngày hệ thống
        { At(0, 10, 5), At(0, 10, 5), At(0, 10, 5), At(0, 0, 0), At(0, 10, 5), At(0, 10, 5), false, false },           // cùng ngày
        { At(1, 0, 10), At(0, 0, 10), At(0, 23, 59), At(0, 0, 0), At(0, 23, 59), At(0, 23, 59), false, true },         // đã qua ngày hệ thống
    };

    private static void Check(TimeMarksDTO? marks, DateTime now, DateTime stamp, DateTime checkIn, DateTime min, DateTime max, DateTime business, bool behind, bool past)
    {
        marks.Should().NotBeNull();
        marks!.SystemDate.Should().Be(Day);
        marks.ServerNow.Should().Be(now);
        marks.ActualDefault.Should().Be(stamp);
        marks.CheckInDefault.Should().Be(checkIn);
        marks.ClockPast.Should().Be(past);
        marks.ActualMin.Should().Be(min);
        marks.ActualMax.Should().Be(max);
        marks.BusinessNow.Should().Be(business);
        marks.Limit.Should().Be(At(0, 23, 59));
        marks.ClockBehind.Should().Be(behind);
    }

    [Theory, MemberData(nameof(Branches))]
    public void Marks_BaNhanh_DenPhut_GioKhongKemMuiGio(DateTime now, DateTime stamp, DateTime checkIn, DateTime min, DateTime max, DateTime business, bool behind, bool past)
    {
        var marks = ReservationActualTimeRules.Marks(DateTime.SpecifyKind(now.AddSeconds(42), DateTimeKind.Local), Day.AddHours(5));

        Check(marks, now, stamp, checkIn, min, max, business, behind, past);
        new[] { marks.SystemDate, marks.ServerNow, marks.ActualDefault, marks.CheckInDefault, marks.ActualMin, marks.ActualMax, marks.BusinessNow, marks.Limit }
            .Should().OnlyContain(x => x.Kind == DateTimeKind.Unspecified && x.Second == 0 && x.Millisecond == 0);
    }

    [Fact]
    public void ActualStamp_GhepCu_ChiCheckInThueNgayDaQuaNgay_2359()
    {
        ReservationActualTimeRules.ActualStamp(At(1, 0, 10), Day).Should().Be(At(0, 0, 10), "Check-out / hộp khách / Folio giữ «ngày hệ thống + giờ hiện tại»");
        ReservationActualTimeRules.ActualStamp(At(9, 14, 0), Day).Should().Be(At(0, 14, 0));
        ReservationActualTimeRules.ActualStamp(At(-1, 23, 59), Day).Should().Be(At(-1, 23, 59), "chưa tới ⇒ giờ thật");
        ReservationActualTimeRules.CheckInDefault(At(1, 0, 10), Day, hourly: false).Should().Be(At(0, 23, 59));
        ReservationActualTimeRules.CheckInDefault(At(9, 14, 0), Day, hourly: false).Should().Be(At(0, 23, 59));
        ReservationActualTimeRules.CheckInDefault(At(1, 0, 10), Day, hourly: true).Should().Be(At(0, 0, 10), "thuê giờ giữ thời lượng");
        ReservationActualTimeRules.CheckInDefault(At(0, 0, 0), Day, hourly: false).Should().Be(At(0, 0, 0), "cùng ngày ⇒ ghép");
        ReservationActualTimeRules.CheckInDefault(At(-1, 23, 59), Day, hourly: false).Should().Be(At(-1, 23, 59));
        ReservationActualTimeRules.Marks(At(1, 0, 10), Day, hourly: true).CheckInDefault.Should().Be(At(0, 0, 10));
        var stamp = ReservationActualTimeRules.CheckInDefault(At(1, 0, 10), Day, hourly: false);
        ReservationActualTimeRules.LogText(At(0, 23, 59), stamp, At(1, 0, 10)).Should().Be("21/11/2026 23:59");
        ReservationActualTimeRules.LogText(At(0, 23, 50), stamp, At(1, 0, 10)).Should().Be("21/11/2026 23:50 (người dùng chỉnh, mặc định 23:59, giờ máy chủ 22/11 00:10)", "mốc 23:59 KHÔNG phải giờ máy chủ");
        ReservationActualTimeRules.LogText(At(0, 9, 0), At(0, 10, 5), At(0, 10, 5)).Should().Be("21/11/2026 09:00 (người dùng chỉnh, giờ máy chủ 10:05)", "mốc = giờ máy chủ ⇒ câu cũ");
    }

    /// <summary>Thuê giờ khi chưa Đóng ngày (trễ 1 và 3 ngày): Check-in 00:10 rồi Check-out 03:00 (không gửi giờ) ⇒ 170 phút, không phải 0.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task ThueGio_DongHoQuaNgayHeThong_GiuThoiLuong(int lagDays)
    {
        SetNow(At(lagDays, 0, 10));
        var (reservation, room) = _rig.SeedBooking("BK-2026-00304", roomId: _rig.Room101);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RentalType = 1, Adults = 1 WHERE Id = {room}");
        var request = _rig.Request();
        request.Customers.Add(1, 501, "Lê Văn C");
        _rig.SeedGuest(room, 501);
        _rig.Base.SeedRaw("HotelServiceBinding", ("HotelId", 1), ("BindingCode", "ROOM_HOUR"), ("ServiceId", 2), ("CreatedDate", "2026-11-01 00:00:00"), ("CreatedUser", 0));

        var pre = await request.Service.GetCheckInPrecheck(room);
        var result = await request.Service.CheckIn(new CheckInCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = _rig.Room101, ExpectedDate = "2026-11-21", AcknowledgedWarnings = true, RequestId = "tm-h-1",
        });

        pre.Data.DefaultActualCheckInTime.Should().Be(At(0, 0, 10));
        pre.Data.TimeMarks!.ClockPast.Should().BeTrue();
        result.Status.Should().BeTrue(request.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND ActualCheckInTime = '{ReservationRig.Text(At(0, 0, 10))}'").Should().Be(1, "lệnh không gửi giờ: thuê giờ giữ giờ hiện tại");

        SetNow(At(lagDays, 3, 0));
        var leave = await _rig.Request().Service.GetCheckOutPrecheck(room);

        leave.Status.Should().BeTrue(leave.Message);
        (leave.Data.DefaultCheckOutTime - At(0, 0, 10)).TotalMinutes.Should().Be(170);
    }

    [Fact]
    public async Task HopKhach_DongHoQuaNgayHeThong_GioVaoMacDinhGhepCu()
    {
        SetNow(At(1, 0, 10));
        var (reservation, room) = _rig.SeedBooking("BK-2026-00305", roomId: _rig.Room101, checkIn: At(-1, 14, 0), days: 3);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(At(-1, 14, 0))}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        var request = _rig.Request();
        request.Customers.Add(1, 501, "Trần Thị D");

        var result = await request.Service.AddGuest(new AddGuestCommand { ReservationRoomId = room, CustomerId = 501, ExpectedStatus = EReservationRoomStatus.Checkin, RequestId = "tm-g-1" });

        result.Status.Should().BeTrue(request.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CheckInTime = '{ReservationRig.Text(At(0, 0, 10))}'").Should().Be(1);
    }

    /// <summary>Số giây còn lại tính bằng giờ máy chủ của lệnh, làm tròn xuống; quá hạn ⇒ âm (khớp câu chặn).</summary>
    [Theory]
    [InlineData(0, 920)]     // đổi trạng thái 09:10:20, hạn 15 phút, máy chủ 09:10:00 + 0 giây
    [InlineData(905, 15)]    // máy chủ 09:25:05 ⇒ còn 15 giây (dưới 1 phút)
    [InlineData(921, -1)]    // máy chủ 09:25:21 ⇒ quá hạn
    [InlineData(905.4, 14)]  // còn 14,6 giây ⇒ 14 (làm tròn XUỐNG)
    public async Task HopHoanTac_TraSoGiayConLai(double afterSeconds, int expected)
    {
        var now = At(0, 9, 10).AddSeconds(afterSeconds);
        SetNow(now);
        _rig.Base.Execute("UPDATE \"Hotel\" SET CheckInUndoWithinMinutes = 15 WHERE Id = 1");
        var (reservation, room) = _rig.SeedBooking("BK-2026-00306", roomId: _rig.Room101);
        var changed = At(0, 9, 10).AddSeconds(20);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(At(0, 9, 10))}', StatusChangedAt = '{ReservationRig.Text(changed)}', StatusDateSystem = '2026-11-21' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");

        var pre = await _rig.Request().Service.GetUndoPrecheck(room);

        pre.Status.Should().BeTrue(pre.Message);
        pre.Data.UndoRemainingSeconds.Should().Be(expected);
        (pre.Data.BlockCode == ReservationUndoRules.CodeUndoExpired).Should().Be(expected < 0);
    }

    [Theory, MemberData(nameof(Branches))]
    public async Task KiemTruocCheckIn_VaHopDon_VaHopDatPhong_TraMocGio(DateTime now, DateTime stamp, DateTime checkIn, DateTime min, DateTime max, DateTime business, bool behind, bool past)
    {
        SetNow(now);
        var (reservation, room) = _rig.SeedBooking("BK-2026-00301", roomId: _rig.Room101);

        var pre = await _rig.Request().Service.GetCheckInPrecheck(room);
        var form = await _rig.Request().Service.GetFormContext();
        var detail = await _rig.Request().Service.GetById(reservation);

        pre.Status.Should().BeTrue(pre.Message);
        form.Status.Should().BeTrue(form.Message);
        detail.Status.Should().BeTrue(detail.Message);
        Check(pre.Data.TimeMarks, now, stamp, checkIn, min, max, business, behind, past);
        pre.Data.DefaultActualCheckInTime.Should().Be(checkIn, "phòng của đơn thuê ngày");
        Check(form.Data.TimeMarks, now, stamp, checkIn, min, max, business, behind, past);
        Check(detail.Data.TimeMarks, now, stamp, checkIn, min, max, business, behind, past);
    }

    [Theory, MemberData(nameof(Branches))]
    public async Task KiemTruocCheckOut_TraMocGio(DateTime now, DateTime stamp, DateTime checkIn, DateTime min, DateTime max, DateTime business, bool behind, bool past)
    {
        SetNow(now);
        var start = At(-2, 14, 0);
        var (reservation, room) = _rig.SeedBooking("BK-2026-00302", roomId: _rig.Room101, checkIn: start, days: 3);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");

        var pre = await _rig.Request().Service.GetCheckOutPrecheck(room);

        pre.Status.Should().BeTrue(pre.Message);
        Check(pre.Data.TimeMarks, now, stamp, checkIn, min, max, business, behind, past);
        pre.Data.DefaultCheckOutTime.Should().Be(stamp);
    }

    [Theory, MemberData(nameof(Branches))]
    public async Task HopTaoDonOSoDoPhong_TraMocGio(DateTime now, DateTime stamp, DateTime checkIn, DateTime min, DateTime max, DateTime business, bool behind, bool past)
    {
        using var plan = new RoomPlanRig();
        SetNow(now);

        var (service, _, _) = plan.Request();
        var context = await service.GetCreateContext();

        context.Status.Should().BeTrue(context.Message);
        Check(context.Data.TimeMarks, now, stamp, checkIn, min, max, business, behind, past);
    }

    [Fact]
    public async Task ChuaCoNgayHeThong_KhongCoMocGio()
    {
        SetNow(At(0, 10, 0));
        var (reservation, room) = _rig.SeedBooking("BK-2026-00303", roomId: _rig.Room101);
        _rig.Base.Execute("DELETE FROM \"TimeSystem\"");

        var pre = await _rig.Request().Service.GetCheckInPrecheck(room);
        var detail = await _rig.Request().Service.GetById(reservation);

        pre.Data.TimeMarks.Should().BeNull();
        detail.Data.TimeMarks.Should().BeNull();
    }

    // ─────────── MỘT đồng hồ (R-11-01-14) ───────────

    [Fact]
    public void MotDongHo_MoiHamGioDocAppClockNow_KhongTuCong7Gio()
    {
        var now = At(0, 22, 15);
        SetNow(now);

        CustomerRules.TodayVietnam().Should().Be(Day);
        EInvoiceProviderRules.VietnamNow().Should().Be(now);
        EInvoiceProviderRules.VietnamNow().Kind.Should().Be(DateTimeKind.Unspecified);
        NightAuditDateRules.ClockDate().Should().Be(Day);
    }

    [Theory]
    [InlineData(7, 0, DateTimeKind.Local, null)]
    [InlineData(0, 0, DateTimeKind.Local, "Múi giờ máy chủ là UTC+0,")]
    [InlineData(-5, 0, DateTimeKind.Local, "Múi giờ máy chủ là UTC-5,")]
    [InlineData(5, 30, DateTimeKind.Local, "Múi giờ máy chủ là UTC+5:30,")]
    [InlineData(8, 0, DateTimeKind.Local, "Múi giờ máy chủ là UTC+8,")]
    [InlineData(7, 0, DateTimeKind.Utc, "Clock:Kind đang là Utc")]
    public void CanhBaoMuiGio(int hours, int minutes, DateTimeKind kind, string? expected)
    {
        var warning = NightAuditDateRules.ClockZoneWarning(new TimeSpan(hours, minutes, 0), kind);

        if (expected is null)
            warning.Should().BeNull();
        else
            warning.Should().StartWith("[CẢNH BÁO CẤU HÌNH]").And.Contain(expected).And.Contain("UTC+7");
    }

    private sealed class Sink : ILogger<NightAuditClockZoneCheck>
    {
        public List<(LogLevel Level, string Text)> Lines { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Add((logLevel, formatter(state, exception)));
    }

    [Fact]
    public async Task KiemKhoiDong_LechMuiGio_GhiWarning_DungMuiGio_Im()
    {
        var wrong = new Sink();
        var right = new Sink();

        await new NightAuditClockZoneCheck(wrong, new FixedClock(Day)) { Offset = () => TimeSpan.Zero }.StartAsync(default);
        await new NightAuditClockZoneCheck(right, new FixedClock(Day)) { Offset = () => TimeSpan.FromHours(7) }.StartAsync(default);

        wrong.Lines.Should().ContainSingle(x => x.Level == LogLevel.Warning && x.Text.Contains("UTC+0"));
        right.Lines.Should().BeEmpty();
    }
}
