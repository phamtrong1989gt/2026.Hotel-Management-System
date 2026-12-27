using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.Complaint;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// HÀNH VI của K25 Sửa ngày hệ thống (F-11-05, TX-18; A-135 mục 1): GATE-06 với FromDate = min(N, D) + NewDate trong ngữ cảnh; khoá độc quyền TimeSystem; RequestId (ERR-DUP, ERR-STATE lưu);
/// ba điều kiện của N (kiểm lại dưới khoá); một dòng SetDate (PreviousDate, lý do), nhật ký lõi, KHÔNG sự kiện; IDOR khách sạn 2; R-11-05-14 phòng đang ở khi N &gt; D.
/// Giàn: ngày hệ thống khách sạn 1 = 21/11/2026, đồng hồ 22/11/2026 02:00 (C + 1 = 23/11/2026).
/// </summary>
public sealed class NightAuditSetDateTests : IDisposable
{
    private static readonly DateTime D = NightAuditCloseRig.Today;
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static SetDateCommand Cmd(DateTime newDate, DateTime? expected = null, int? expectedLogId = null, string requestId = "set-1", string? note = "nhập sai ngày bắt đầu")
        => new() { NewDate = newDate, ExpectedDate = expected ?? D, ExpectedLogId = expectedLogId, RequestId = requestId, Note = note };

    private long SetDateRows() => _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 2");

    [Fact]
    public async Task ThanhCong_DoiNgay_MotDongSetDate_NhatKyLoi_KhongSuKien_TrongKhoa()
    {
        var request = _rig.Request();

        var result = await request.Service.SetDate(Cmd(D.AddDays(1), note: "  nhập sai ngày bắt đầu  "));

        result.Status.Should().BeTrue(result.Message);
        result.Message.Should().Be("Đã sửa ngày hệ thống từ 21/11/2026 sang 22/11/2026. Ngày hệ thống hiện tại là 22/11/2026.");
        _rig.BusinessDate().Should().Be(D.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 2 AND Date = '2026-11-22 00:00:00' AND PreviousDate = '2026-11-21 00:00:00' AND Note = 'nhập sai ngày bắt đầu' AND CheckCount IS NULL AND SealCash IS NULL")
            .Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'TimeSystem.Date: 21/11/2026 → 22/11/2026%'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'SetSystemDate:%'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditAvailability\"").Should().Be(0);   // R-11-05-24
        request.Events.Events.Should().BeEmpty();   // R-11-05-24: không EV-10 / 11 / 23
        request.Lock.Journal.Should().Contain("time-x:tx=True");   // khoá độc quyền TRONG giao dịch
    }

    [Fact]
    public async Task Gate06_FromDateLaNgayNhoHon_VaNewDateTrongNguCanh()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StatusDateSystem = '{D.AddDays(-5):yyyy-MM-dd}' WHERE Id = {_rig.Folio.Room}");   // không vướng TRANG_THAI_NGAY_MOI từ FromDate
        var spy = new StubNightAuditCheck("SPY_GATE06", "MOD-08", NightAuditGate.Reopen);

        var back = await _rig.Request(extra: [spy]).Service.SetDate(Cmd(D.AddDays(-2), requestId: "back"));

        back.Status.Should().BeTrue(back.Message);
        spy.Seen.Should().ContainSingle();
        spy.Seen[0].Operation.Should().Be(ENightAuditAction.SetDate);
        spy.Seen[0].BusinessDate.Should().Be(D.AddDays(-2));   // N < D ⇒ FromDate = N
        spy.Seen[0].NewDate.Should().Be(D.AddDays(-2));
        spy.Seen[0].Mode.Should().Be(NightAuditCheckMode.Commit);

        var spy2 = new StubNightAuditCheck("SPY_GATE06", "MOD-08", NightAuditGate.Reopen);
        var preview = (await _rig.Request(extra: [spy2]).Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D })).Data;   // D hiện = 19/11 ⇒ N = 21/11 > D
        preview.FromDate.Should().Be(D.AddDays(-2));   // N > D ⇒ FromDate = D
        spy2.Seen.Should().ContainSingle().Which.NewDate.Should().Be(D);
        spy2.Seen[0].Mode.Should().Be(NightAuditCheckMode.Preview);
    }

    [Fact]
    public async Task Gate06_KhongChayHaiKiemSanCuaMoLaiNgay()   // decisions #38: dòng mới nhất không phải Close vẫn sửa được
    {
        var preview = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;

        preview.Checks.Should().NotContain(x => x.CheckCode == NightAuditRules.IssueLatestNotClose || x.CheckCode == NightAuditRules.IssueReopenExpired);
        preview.CanSetDate.Should().BeTrue(preview.Message);
        preview.ExpectedLogId.Should().BeNull();   // chưa có dòng nhật ký nào
    }

    [Fact]
    public async Task Gate06_VuongChan_ChanCung_KhongGhi_BlockCountChiTinhChan()
    {
        INightAuditCheck[] checks =
        [
            new StubNightAuditCheck("TEST_CHAN", "MOD-08", NightAuditGate.Reopen, StubNightAuditCheck.One("GIAO_DICH_NGAY_MOI", NightAuditIssueLevel.Block)),
            new StubNightAuditCheck("TEST_CANH_BAO", "MOD-10", NightAuditGate.Reopen, StubNightAuditCheck.One("CA_CHUA_NHAN_SU_KIEN", NightAuditIssueLevel.Warning)),
        ];

        var preview = (await _rig.Request(extra: checks).Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;
        var result = await _rig.Request(extra: checks).Service.SetDate(Cmd(D.AddDays(1)));

        preview.CanSetDate.Should().BeFalse();
        preview.BlockCount.Should().Be(1);
        preview.TotalIssueCount.Should().Be(2 + 2);   // + cảnh báo «kiểm chưa đăng ký» của MOD-07 / MOD-12 (A-138 (2)) — không chặn
        preview.Message.Should().Be("Không thể sửa ngày hệ thống từ 21/11/2026 sang 22/11/2026: còn 1 vướng.");
        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Data.BlockCount.Should().Be(1);
        result.Data.SetDatePreview.Should().NotBeNull();
        _rig.BusinessDate().Should().Be(D);
        SetDateRows().Should().Be(0);
    }

    [Fact]
    public async Task Gate06_ChiCanhBao_KhongChan()
    {
        INightAuditCheck[] warn = [new StubNightAuditCheck("TEST_CANH_BAO", "MOD-10", NightAuditGate.Reopen, StubNightAuditCheck.One("CA_CHUA_NHAN_SU_KIEN", NightAuditIssueLevel.Warning))];

        var preview = (await _rig.Request(extra: warn).Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;
        var result = await _rig.Request(extra: warn).Service.SetDate(Cmd(D.AddDays(1)));

        preview.CanSetDate.Should().BeTrue();
        result.Status.Should().BeTrue(result.Message);
    }

    [Fact]
    public async Task NLonHonD_ConPhongDangO_ChanPhongDangO()   // R-11-05-14
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, StatusDateSystem = '{D.AddDays(-1):yyyy-MM-dd}' WHERE Id = {_rig.Folio.Room}");

        var forward = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;

        forward.CanSetDate.Should().BeFalse();
        forward.Issues.Should().Contain(x => x.IssueCode == ReservationNewDayReopenCheck.IssueInHouse);
    }

    [Fact]
    public async Task PhongDonDaDoiTrangThaiTuNgayBiSua_CauNhacNoiSuaNgayHeThong()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, StatusDateSystem = '{D:yyyy-MM-dd}' WHERE Id = {_rig.Folio.Room}");

        var preview = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;

        preview.Issues.Should().Contain(x => x.IssueCode == ReservationNewDayReopenCheck.IssueCode && x.Message.EndsWith("hoàn tác thao tác đó trước khi sửa ngày hệ thống"));
    }

    [Fact]
    public async Task BaDieuKien_CuaNgayMoi_KiemCaXemTruocVaDuoiKhoa()
    {
        var same = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D })).Data;
        var late = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(3) })).Data;   // C + 1 = 23/11
        var edge = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(2) })).Data;

        same.DateErrorCode.Should().Be(NightAuditSetDateRules.CodeNewDateSame);
        same.DateErrorMessage.Should().Be("Ngày mới phải khác ngày hệ thống hiện tại 21/11/2026.");
        late.DateErrorCode.Should().Be(NightAuditSetDateRules.CodeNewDateTooLate);
        late.DateErrorMessage.Should().Be("Ngày mới 24/11/2026 lớn hơn ngày hiện tại cộng một ngày 23/11/2026.");
        edge.DateErrorCode.Should().BeNull();   // biên C + 1 hợp lệ
        same.CanSetDate.Should().BeFalse();
        same.Checks.Should().BeEmpty();   // vi phạm ⇒ KHÔNG chạy cổng

        var direct = await _rig.Request().Service.SetDate(Cmd(D.AddDays(3)));   // gọi thẳng API: kiểm lại dưới khoá
        direct.Data.ResultCode.Should().Be(NightAuditSetDateRules.CodeNewDateTooLate);
        SetDateRows().Should().Be(0);
    }

    [Fact]
    public async Task NKhongLonHonNgayDaDong_Chan()   // R-11-05-7
    {
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-1"));
        closed.Status.Should().BeTrue(closed.Message);
        var preview = (await _rig.Request().Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D })).Data;

        preview.LastClosedDate.Should().Be(D);
        preview.DateErrorCode.Should().Be(NightAuditSetDateRules.CodeNewDateBeforeClose);
        preview.DateErrorMessage.Should().Be("Ngày mới 21/11/2026 phải lớn hơn ngày đã đóng gần nhất 21/11/2026.");
        var direct = await _rig.Request().Service.SetDate(Cmd(D, expected: D.AddDays(1), expectedLogId: preview.ExpectedLogId));
        direct.Data.ResultCode.Should().Be(NightAuditSetDateRules.CodeNewDateBeforeClose);
    }

    [Fact]
    public async Task RequestId_GuiLai_ErrDup_ChiMotDong()
    {
        var first = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1)));
        var again = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1)));   // tải lại / bấm lại cùng ý định — ExpectedDate cũ

        first.Status.Should().BeTrue(first.Message);
        again.Data.IsDuplicate.Should().BeTrue();   // tra CommandRequest TRƯỚC so ERR-DAY
        SetDateRows().Should().Be(1);
        _rig.BusinessDate().Should().Be(D.AddDays(1));
    }

    [Fact]
    public async Task ErrDay_ErrState_ThuTuVaLuu()
    {
        var day = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1), expected: D.AddDays(-1), requestId: "r-day"));
        day.Data.ResultCode.Should().Be(NightAuditRules.CodeErrDay);

        var state = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1), expectedLogId: 999, requestId: "r-state"));
        state.Data.ResultCode.Should().Be(CommandRequestGuard.CodeErrState);
        var stateAgain = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1), expectedLogId: null, requestId: "r-state"));   // ERR-STATE đã lưu theo RequestId
        stateAgain.Data.ResultCode.Should().Be(CommandRequestGuard.CodeErrState);

        var dayRetry = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1), requestId: "r-day"));   // ERR-DAY KHÔNG lưu ⇒ làm lại được
        dayRetry.Status.Should().BeTrue(dayRetry.Message);
        SetDateRows().Should().Be(1);
    }

    [Fact]
    public async Task ErrBusy_KhoaQuaHan_KhongGhi_KhongLuu()
    {
        var busy = _rig.Request();
        busy.Lock.Timeout = true;

        var result = await busy.Service.SetDate(Cmd(D.AddDays(1)));
        var retry = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1)));

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeErrBusy);
        retry.Status.Should().BeTrue(retry.Message);   // không lưu theo RequestId
        SetDateRows().Should().Be(1);
    }

    [Fact]
    public async Task BeTac1205_ErrBusy_KhongGhi_BamLaiChayDuoc()
    {
        var busy = _rig.Request();
        busy.Lock.DateFailure = new FakeDeadlockException();

        var result = await busy.Service.SetDate(Cmd(D.AddDays(1)));
        var retry = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1)));

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeErrBusy);
        retry.Status.Should().BeTrue(retry.Message);
        SetDateRows().Should().Be(1);
    }

    [Theory]
    [InlineData("expected", "ERR-INPUT")]
    [InlineData("new", "NEW_DATE_INVALID")]
    [InlineData("note", "REASON_REQUIRED")]
    [InlineData("long", "NOTE_TOO_LONG")]
    [InlineData("log", "EXPECTED_LOG_INVALID")]
    [InlineData("request", "REQUEST_ID_INVALID")]
    public async Task DauVao_TuChoi_KhongGhi(string broken, string code)
    {
        var cmd = Cmd(D.AddDays(1));
        if (broken == "expected") cmd.ExpectedDate = null;
        if (broken == "new") cmd.NewDate = null;
        if (broken == "note") cmd.Note = "   ";
        if (broken == "long") cmd.Note = new string('x', 501);
        if (broken == "log") cmd.ExpectedLogId = 0;
        if (broken == "request") cmd.RequestId = " ";

        var result = await _rig.Request().Service.SetDate(cmd);

        result.Data.ResultCode.Should().Be(code);
        if (broken == "note") result.Message.Should().Be("Vui lòng nhập lý do sửa ngày hệ thống.");
        SetDateRows().Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
    }

    [Fact]
    public async Task KhachSan2_KhongDungNgayKhachSan1()   // IDOR (R-11-05-1)
    {
        var other = _rig.Request(departmentId: RoomServiceRig.Dept2);

        var preview = (await other.Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;
        var result = await other.Service.SetDate(Cmd(D.AddDays(1)));

        preview.HasBusinessDate.Should().BeFalse();   // khách sạn 2 chưa có TimeSystem
        result.Data.ResultCode.Should().Be(NightAuditRules.CodeNoSystemDate);
        _rig.BusinessDate().Should().Be(D);
        SetDateRows().Should().Be(0);
    }

    [Fact]
    public async Task SauSetDate_MoLaiNgayBiKhoa()   // R-11-05-27
    {
        var set = await _rig.Request().Service.SetDate(Cmd(D.AddDays(1)));
        set.Status.Should().BeTrue(set.Message);

        var reopen = (await _rig.Request().Service.PreviewReopen(new NightAuditIssueQuery())).Data;

        reopen.LatestIsClose.Should().BeFalse();
        reopen.CanReopen.Should().BeFalse();
    }

    [Fact]
    public void QuyTac_FromDate_VaDieuKien()
    {
        NightAuditSetDateRules.FromDate(D.AddDays(1), D).Should().Be(D);
        NightAuditSetDateRules.FromDate(D.AddDays(-5), D).Should().Be(D.AddDays(-5));
        NightAuditSetDateRules.CheckNewDate(D.AddDays(1), D, D, D.AddDays(1))!.Value.Code.Should().Be(NightAuditSetDateRules.CodeNewDateBeforeClose);   // N = L
        NightAuditSetDateRules.CheckNewDate(D.AddDays(2), D, D.AddDays(5), D.AddDays(1)).Should().BeNull();
        NightAuditSetDateRules.CheckNewDate(D.AddDays(-3), D, D, null).Should().BeNull();   // chưa có Close ⇒ không cận dưới
    }
}
