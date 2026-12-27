using System.Reflection;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.NightAudit;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// ĐỢT SỬA GỘP dev «chốt» 2026-12-04 (Reservation decisions #102) — luật «NHẬT KÝ theo giờ thật (now), XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG» (lessons #34):
/// mục 1 (GetAvailability trả Tồn từng đêm), mục 2 (Checkin quá hạn giữ đêm ngày hệ thống ở VW-02 ⇒ ô Tồn + HET_PHONG), mục 4 (giờ thực tế Check-out mặc định ngày hệ thống),
/// mục 5 (giờ vào của khách, hạn tạm giữ, NA-04 theo giờ nghiệp vụ + CỔNG chống tái phát quét mã), mục 6 (bỏ mã EditActualCheckOut ở máy chủ).
/// Rig: ngày hệ thống 21/11/2026 TRỄ ngày đồng hồ (hôm nay ≥ 04/12/2026) — đúng ca dev báo («hệ thống 01/12, đồng hồ 04/12»).
/// </summary>
public sealed class ReservationBusinessDayTests : IDisposable
{
    private const string Today = "2026-11-21";
    private const int Customer = 601;
    private readonly ReservationRig _rig = new();

    private static string T(DateTime value) => ReservationRig.Text(value);

    /// <summary>Phòng-đơn ĐANG Ở (Checkin) đã xếp phòng: nhận <paramref name="fromDay"/> 14:00, trả dự kiến sau <paramref name="days"/> ngày 12:00.</summary>
    private (int Reservation, int Room) Staying(string reference, int roomId, int fromDay, int days)
    {
        var start = ReservationRig.Today.AddDays(fromDay).AddHours(14);
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: start, days: days);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{T(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        return (reservation, room);
    }

    // ─────────── Mục 1 + 2: VW-02 ───────────

    [Fact]
    public async Task Ton_CheckinQuaHan_GiuDemNgayHeThong_DemSauKhong_TraTonTungDem()
    {
        Staying("BK-2026-00051", _rig.Room101, fromDay: -2, days: 2);   // trả dự kiến 21/11 12:00 (= ngày hệ thống), chưa Check-out
        Staying("BK-2026-00052", _rig.Room102, fromDay: -3, days: 2);   // trả dự kiến 20/11 — quá hạn MỘT ngày, chưa Check-out / gia hạn
        _rig.SeedBooking("BK-2026-00053", checkIn: ReservationRig.Today.AddDays(-2).AddHours(14), days: 2);   // Booked quá hạn (chưa xếp) — KHÔNG giữ thêm

        var result = await _rig.Request().Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = ReservationRig.Today, To = ReservationRig.Today.AddDays(2) });

        result.Status.Should().BeTrue(result.Message);
        var row = result.Data.Should().ContainSingle().Subject;
        row.Nights.Select(x => (x.Night, x.TotalRooms, x.Available)).Should().Equal([(ReservationRig.Today, 2, 0), (ReservationRig.Today.AddDays(1), 2, 2)],
            "đêm 21/11 (ngày hệ thống): hai phòng của đơn ở quá hạn còn giữ; đêm 22/11: không (chỉ đêm ngày hệ thống — #102 mục 2)");
        (row.Available, row.HeldRooms).Should().Be((0, 2), "Tồn của khoảng = nhỏ nhất theo đêm, khớp danh sách Nights (#102 mục 1)");
    }

    [Fact]
    public async Task TaoDon_HomNay_KhiPhongDangOQuaHan_HetPhong_KhongGhiGi()
    {
        Staying("BK-2026-00061", _rig.Room101, fromDay: -2, days: 2);
        Staying("BK-2026-00062", _rig.Room102, fromDay: -1, days: 1);
        var before = (_rig.Reservations(), _rig.ReservationRooms(), _rig.Requests());
        var r = _rig.Request();

        var result = await r.Service.CreateReservation(_rig.Create(rooms: 1, nights: 1), true);

        result.Status.Should().BeFalse("cả hai phòng còn khách ở quá hạn ⇒ đêm 21/11 hết phòng (trước #102 vẫn tạo được ⇒ khách mới không có phòng)");
        result.Data.ResultCode.Should().Be(ReservationRules.CodeNoRooms);
        result.Field.Should().Be("Lines[0].Count");
        (_rig.Reservations(), _rig.ReservationRooms(), _rig.Requests()).Should().Be(before, "HET_PHONG trước lần ghi đầu (lessons #26)");
    }

    [Fact]
    public async Task TaoDon_NgayMai_KhongBiCheckinQuaHanChan()
    {
        Staying("BK-2026-00071", _rig.Room101, fromDay: -2, days: 2);
        Staying("BK-2026-00072", _rig.Room102, fromDay: -1, days: 1);
        var cmd = _rig.Create(rooms: 2, nights: 1);
        cmd.CheckInTime = ReservationRig.Today.AddDays(1).AddHours(14);
        cmd.CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12);
        var r = _rig.Request();

        var result = await r.Service.CreateReservation(cmd, true);

        result.Status.Should().BeTrue(r.Errors + result.Message + " — chỉ đêm ngày hệ thống bị giữ, đêm sau KHÔNG");
    }

    // ─────────── Mục 4: Check-out theo ngày hệ thống ───────────

    private (int Reservation, int Room) CheckedInWithPrices()
    {
        var (reservation, room) = Staying("BK-2026-00081", _rig.Room101, fromDay: -1, days: 2);
        for (var night = ReservationRig.Today.AddDays(-1); night < ReservationRig.Today.AddDays(1); night = night.AddDays(1))
            _rig.SeedPrice(room, night, 0, physicalRoom: _rig.Room101, status: 3);
        return (reservation, room);
    }

    private CheckOutCommand CheckOut(int room, string requestId, DateTime? actual = null) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, ExpectedDate = Today, ActualCheckOutTime = actual, RequestId = requestId,
    };

    [Fact]
    public async Task CheckOut_PrecheckVaKhongGuiGio_NgayHeThongCongGioHienTai()
    {
        var (_, room) = CheckedInWithPrices();
        var r = _rig.Request();

        var pre = await r.Service.GetCheckOutPrecheck(room);
        pre.Status.Should().BeTrue(pre.Message);
        pre.Data.DefaultCheckOutTime.Date.Should().Be(ReservationRig.Today, "mặc định = NGÀY HỆ THỐNG + giờ hiện tại (#102 mục 4), không phải ngày đồng hồ");

        var before = ReservationActualTimeRules.Minute(ReservationActualTimeRules.DefaultStamp(AppClock.Now, ReservationRig.Today));
        var result = await r.Service.CheckOut(CheckOut(room, "bd-co-1"), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND ActualCheckOutTime >= '{T(before)}' AND ActualCheckOutTime < '{T(ReservationRig.Today.AddDays(1))}'")
            .Should().Be(1, "giờ trả thực tế = ngày hệ thống 21/11 + giờ hiện tại");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CheckOut:%người dùng chỉnh%'").Should().Be(0, "không gửi giờ ⇒ không phải «người dùng chỉnh»");
    }

    [Fact]
    public async Task CheckOut_GioTruocNgayHeThong_LoiDungO_KhongGhi()
    {
        var (_, room) = CheckedInWithPrices();

        var result = await _rig.Request().Service.CheckOut(CheckOut(room, "bd-co-2", ReservationRig.Today.AddHours(-1)), false);

        result.Status.Should().BeFalse();
        result.Message.Should().Be(ReservationActualTimeRules.MsgCheckOutBeforeDay);
        result.Field.Should().Be(nameof(CheckOutCommand.ActualCheckOutTime));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND ActualCheckOutTime IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task CheckOut_2330NgayHeThong_DuocGhi_KhiDongHoDaQuaNgay()
    {
        var (_, room) = CheckedInWithPrices();
        var late = ReservationRig.Today.AddHours(23).AddMinutes(30);

        var result = await _rig.Request().Service.CheckOut(CheckOut(room, "bd-co-3", late), false);

        result.Status.Should().BeTrue(result.Message + " — ngày hệ thống chưa đóng, giờ trong ngày đó là quá khứ");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND ActualCheckOutTime = '{T(late)}' AND StatusDateSystem = '{Today}'").Should().Be(1);
    }

    // ─────────── Mục 5: trường nghiệp vụ khác ───────────

    [Fact]
    public async Task GanKhachVaoPhongDangO_GioVaoMacDinh_NgayHeThong()
    {
        var (_, room) = Staying("BK-2026-00091", _rig.Room101, fromDay: -1, days: 2);
        var r = _rig.Request();
        r.Customers.Add(1, Customer, "Trần Thị D");

        var result = await r.Service.AddGuest(new AddGuestCommand { ReservationRoomId = room, CustomerId = Customer, ExpectedStatus = EReservationRoomStatus.Checkin, RequestId = "bd-g-1" });

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CustomerId = {Customer} AND CheckInTime >= '{T(ReservationRig.Today)}' AND CheckInTime < '{T(ReservationRig.Today.AddDays(1))}'")
            .Should().Be(1, "giờ vào mặc định = ngày hệ thống + giờ hiện tại (trước: ngày đồng hồ)");
    }

    [Fact]
    public async Task HanTamGiu_SoTheoGioNghiepVu_TaoDon()
    {
        var r = _rig.Request();
        var past = _rig.Create(requestId: "bd-h-1");
        (past.IsHold, past.HoldUntil) = (true, ReservationRig.Today.AddHours(8));
        var future = _rig.Create(rooms: 1, requestId: "bd-h-2");
        (future.IsHold, future.HoldUntil) = (true, ReservationRig.Today.AddDays(1).AddHours(10));

        var rejected = await r.Service.CreateReservation(past, true);
        var accepted = await _rig.Request().Service.CreateReservation(future, true);

        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be(nameof(CreateReservationCommand.HoldUntil), "21/11 08:00 đã qua trong ngày hệ thống đã trôi qua (ngày đồng hồ > 21/11)");
        accepted.Status.Should().BeTrue(accepted.Message + " — giữ tới 22/11 10:00 là TƯƠNG LAI theo ngày hệ thống 21/11 dù ngày đồng hồ đã qua (trước #102: bị từ chối)");
    }

    [Fact]
    public async Task QuaHanTamGiu_DemTheoGioNghiepVu()
    {
        var (a, _) = _rig.SeedBooking("BK-2026-00101", hold: true);
        var (b, _) = _rig.SeedBooking("BK-2026-00102", hold: true);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET HoldUntil = '{T(ReservationRig.Today.AddHours(18))}' WHERE Id = {a}");          // 21/11 18:00 — đã qua
        _rig.Base.Execute($"UPDATE \"Reservation\" SET HoldUntil = '{T(ReservationRig.Today.AddDays(1).AddHours(10))}' WHERE Id = {b}");  // 22/11 10:00 — chưa tới theo ngày hệ thống

        var count = await _rig.Request().Service.GetOverdueHoldCount();

        count.Status.Should().BeTrue(count.Message);
        count.Data.Count.Should().Be(1, "chỉ đơn hạn 21/11 18:00 quá hạn; đơn hạn 22/11 chưa (đồng hồ đã qua nhưng ngày hệ thống còn 21/11)");
    }

    [Fact]
    public async Task NA04_GiuPhongQuaHan_TheoGioNghiepVuCuaNgayDong()
    {
        using var na = new NightAuditCloseRig();
        na.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 1, CheckInTime = '{T(NightAuditCloseRig.Today.AddDays(1).AddHours(14))}' WHERE Id = {na.Folio.Room}");
        na.Base.Execute($"UPDATE \"Reservation\" SET Status = 1, IsHold = 1, HoldUntil = '{T(NightAuditCloseRig.Today.AddDays(1).AddHours(10))}' WHERE Id = {na.Folio.Reservation}");
        var lateClock = NightAuditCloseRig.Today.AddDays(4).AddHours(9);   // đóng ngày D muộn 4 ngày

        var issues = (await na.Request(now: lateClock).Service.PreviewClose(new NightAuditIssueQuery { PageSize = 100 })).Data.Issues;
        issues.Should().NotContain(x => x.IssueCode == ReservationHoldExpiredNightAuditCheck.IssueCode, "hạn D+1 10:00 chưa qua khi đóng ngày D (trước #102: so đồng hồ ⇒ báo sai)");

        na.Base.Execute($"UPDATE \"Reservation\" SET HoldUntil = '{T(NightAuditCloseRig.Today.AddHours(18))}' WHERE Id = {na.Folio.Reservation}");
        issues = (await na.Request(now: lateClock).Service.PreviewClose(new NightAuditIssueQuery { PageSize = 100 })).Data.Issues;
        issues.Should().Contain(x => x.IssueCode == ReservationHoldExpiredNightAuditCheck.IssueCode, "hạn trong ngày D đã qua");
    }

    // ─────────── Mục 6: bỏ mã EditActualCheckOut ───────────

    [Fact]
    public void CheckOut_KhongConDocMaEditActualCheckOut()
    {
        typeof(IReservationService).GetMethod(nameof(IReservationService.CheckOut))!.GetParameters().Select(p => p.Name).Should().Equal(["model", "canShortenStay", "ct"],
            "máy chủ KHÔNG kiểm mã EditActualCheckOut (dev 2026-12-04, #102 mục 6)");
        ReservationBatchPermissions.Names.Should().NotContain("EditActualCheckOut");
        var controller = File.ReadAllText(Path.Combine(SourceRoot(), "Controllers", "ReservationController.cs"));
        Regex.IsMatch(controller, "Holds\\([^)]*\"EditActualCheckOut\"").Should().BeFalse("controller không đọc mã đã bỏ");
    }

    // ─────────── Mục 5: CỔNG chống tái phát — quét mã BE Reservation ───────────

    private static string SourceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "Modules", "App.Modules.PMS")))
            dir = dir.Parent;
        return Path.Combine(dir!.FullName, "Modules", "App.Modules.PMS");
    }

    /// <summary>
    /// Luật dev 2026-12-04 (lessons #34): trong mã BE Reservation, <c>AppClock.Now</c> chỉ được dùng cho trường AUDIT / kỹ thuật (CreatedDate, UpdatedDate, StatusChangedAt, nhật ký, tệp tạm, cửa sổ hoàn tác)
    /// hoặc làm ĐẦU VÀO của <see cref="ReservationActualTimeRules"/>; ngoại lệ phải đánh dấu <c>[giờ-thật]</c> + lý do trên dòng. Biến tên <c>now</c> = giờ thật ⇒ KHÔNG được gán vào trường nghiệp vụ,
    /// làm giá trị mặc định (<c>?? now</c> / <c>: now</c>) hay so với hạn tạm giữ. Đột biến: trả lại <c>AppClock.Now</c> cho giờ nhận mặc định ⇒ cổng đỏ.
    /// </summary>
    [Fact]
    public void Cong_GioThatChiChoNhatKy_NghiepVuTheoNgayHeThong()
    {
        var root = SourceRoot();
        var files = Directory.GetFiles(Path.Combine(root, "Application"), "Reservation*.cs").Append(Path.Combine(root, "Controllers", "ReservationController.cs")).ToList();
        files.Should().Contain(f => f.EndsWith("ReservationService.CheckIn.cs", StringComparison.Ordinal));
        var allowed = new Regex(@"CreatedDate|UpdatedDate|StatusChangedAt|\bvar now0? = AppClock\.Now;|BusinessNow\(|DefaultStamp\(|_files\.\w+Async\(|SweepOnce\(|WithinUndoWindow\(|\[giờ-thật\]");
        var business = @"(ActualCheckInTime|ActualCheckOutTime|CheckInTime|CheckOutTime|HoldUntil|DefaultActualCheckInTime|DefaultCheckOutTime|MovedDateSystem|DateSystem|StatusDateSystem)";
        var forbidden = new[]
        {
            new Regex($@"\b{business}\s*=\s*(now|AppClock\.Now)\b(?!\.)"),
            new Regex(@"\b(until|HoldUntil)\b[^;]*[<>]=?\s*(now|AppClock\.Now)\b(?!\.)"),
            new Regex(@"(\?\?|\?|:)\s*(now|AppClock\.Now)\b(?!\.)\s*[;:),]"),
        };
        var problems = new List<string>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var raw = lines[i];
                var trimmed = raw.TrimStart();
                if (trimmed.StartsWith("///", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
                    continue;
                var code = Regex.Replace(raw, @"//.*$", string.Empty);
                var where = $"{Path.GetFileName(file)}:{i + 1}: {trimmed[..Math.Min(trimmed.Length, 160)]}";
                if (code.Contains("AppClock.Now", StringComparison.Ordinal) && !allowed.IsMatch(raw))
                    problems.Add("AppClock.Now ngoài danh sách cho phép — " + where);
                if (!raw.Contains("[giờ-thật]", StringComparison.Ordinal) && forbidden.Any(r => r.IsMatch(code)))
                    problems.Add("giờ thật vào trường / phép so nghiệp vụ — " + where);
            }
        }

        problems.Should().BeEmpty("XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG (ReservationActualTimeRules.DefaultStamp / BusinessNow, BusinessClockAsync); chỉ NHẬT KÝ theo giờ thật — lessons #34, decisions #102 mục 5");
    }

    public void Dispose() => _rig.Dispose();
}
