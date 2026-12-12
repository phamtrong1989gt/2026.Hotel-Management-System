using System.Runtime.CompilerServices;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// HÀNH VI của Rà soát dữ liệu (F-11-06; A-135 mục 2, 3; A-131): khoảng ≤ 31 ngày (trần cứng cả khi CF-32 lớn hơn), Đến ≤ ngày hệ thống, bộ lọc; từng ngày tăng dần ở chế độ Scan với mốc ngày R-11-06-14;
/// kiểm «Hiện tại» một lần; kiểm chưa đăng ký / không hỗ trợ ⇒ UNSUPPORTED (không giả đạt, không chạy); 200 dòng chi tiết + tổng thật; bản tạm theo (người dùng, khách sạn, ScanRunId) — người khác /
/// khách sạn 2 ⇒ hết hạn; một lượt đang chạy; huỷ ct ⇒ không lưu; quá hạn ⇒ ngày chưa xong + chạy lại riêng ngày; xuất đúng phần hiển thị, nhật ký TRƯỚC; NA-06 nhánh Scan xét phòng đã Check-out.
/// Giàn: ngày hệ thống khách sạn 1 = 21/11/2026, đồng hồ 22/11/2026 02:00.
/// </summary>
public sealed class NightAuditScanTests : IDisposable
{
    private static readonly DateTime D = NightAuditCloseRig.Today;
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static NightAuditScanCommand Range(DateTime from, DateTime to, string? module = null, string? check = null) => new() { FromDate = from, ToDate = to, Module = module, CheckCode = check };

    private static StubNightAuditCheck Daily(string code = "NA-15", string module = "MOD-08", Func<NightAuditCheckContext, NightAuditCheckResult>? result = null, bool supports = true, TimeSpan delay = default)
        => new(code, module, NightAuditGate.Close, result) { SupportsScan = supports, Delay = delay };

    [Theory]
    [InlineData(-31, 0, 40, "Khoảng rà soát tối đa 31 ngày, tính cả hai đầu.")]   // CF-32 = 40 vẫn chặn ở 31 (A-135)
    [InlineData(-5, 0, 5, "Khoảng rà soát tối đa 5 ngày, tính cả hai đầu.")]
    [InlineData(0, 1, null, "Đến ngày không được lớn hơn ngày hệ thống 21/11/2026.")]
    [InlineData(0, -1, null, "Từ ngày không được lớn hơn Đến ngày.")]
    public async Task KhoangNgay_SaiThiChan_KhongChay(int fromOffset, int toOffset, int? maxDays, string message)
    {
        _rig.ScanMaxDays(maxDays);
        var spy = Daily();

        var result = await _rig.Scan(extra: [spy], onlyExtra: true).Service.Scan(Range(D.AddDays(fromOffset), D.AddDays(toOffset)));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(message);
        spy.Seen.Should().BeEmpty();
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Scan (%'").Should().Be(0);
    }

    [Fact]
    public async Task KhoangNgay_31NgayDung_ChayDu31Ngay_TangDan()
    {
        var spy = Daily();

        var result = (await _rig.Scan(extra: [spy], onlyExtra: true).Service.Scan(Range(D.AddDays(-30), D))).Data;

        result.DayCount.Should().Be(31);
        spy.Seen.Select(x => x.BusinessDate).Should().Equal(Enumerable.Range(0, 31).Select(i => D.AddDays(-30 + i)));
        spy.Seen.Should().OnlyContain(x => x.Mode == NightAuditCheckMode.Scan && x.Gate == NightAuditGate.Close);
    }

    [Theory]
    [InlineData("MOD-99", null, "Module không có kiểm để rà soát.")]
    [InlineData("MOD-11", null, "Module không có kiểm để rà soát.")]   // MOD-11 chỉ có kiểm cột «Không»
    [InlineData(null, "NA-99", "Mã kiểm không hợp lệ.")]
    [InlineData(null, "NA-01", "Không có kiểm nào để chạy.")]
    public async Task BoLoc_SaiThiChan(string? module, string? check, string message)
    {
        var result = await _rig.Scan(extra: [Daily()], onlyExtra: true).Service.Scan(Range(D.AddDays(-1), D, module, check));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(message);
    }

    [Fact]
    public async Task KiemHienTai_ChayMotLan_KhongGanNgay_KiemKhongHoTro_Unsupported_KhongChay()
    {
        var daily = Daily();
        var current = Daily("NA-25", "MOD-06");
        var unsupported = Daily("NA-16", "MOD-08", supports: false);

        var result = (await _rig.Scan(extra: [daily, current, unsupported], onlyExtra: true).Service.Scan(Range(D.AddDays(-2), D))).Data;

        daily.Seen.Should().HaveCount(3);
        current.Seen.Should().ContainSingle().Which.BusinessDate.Should().Be(D);   // ngày hệ thống
        unsupported.Seen.Should().BeEmpty();
        result.Rows.Should().ContainSingle(x => x.CheckCode == "NA-25").Which.Date.Should().BeNull();
        result.Rows.Should().Contain(x => x.CheckCode == "NA-16" && x.Status == NightAuditScanRules.StatusUnsupported && x.Note == NightAuditScanRules.NoteNotSupported);
        result.Rows.Should().Contain(x => x.CheckCode == "NA-30" && x.Module == "MOD-09" && x.Status == NightAuditScanRules.StatusUnsupported && x.Note == NightAuditScanRules.NoteNotRegistered);
        result.Rows.Where(x => x.Status == NightAuditScanRules.StatusUnsupported).Should().NotContain(x => x.Status == NightAuditCheckOutcome.StatusPass);
        result.Rows.Should().NotContain(x => x.CheckCode == "NA-02");   // cột «Không» không có dòng
    }

    [Fact]
    public async Task HaiTramDongChiTiet_TongThat()
    {
        var many = Daily(result: _ => NightAuditCheckResult.From(Enumerable.Range(1, 250).Select(i => new NightAuditIssue("THIEU", $"v{i}", NightAuditIssueLevel.Block, $"G{i}", i % 2 == 0 ? 7 : null))));
        var request = _rig.Scan(extra: [many], onlyExtra: true);

        var result = (await request.Service.Scan(Range(D, D, "MOD-08", "NA-15"))).Data;
        var page = (await request.Service.ScanIssues(new NightAuditScanQuery { ScanRunId = result.ScanRunId, PageIndex = 3, PageSize = 100 })).Data;

        var row = result.Rows.Single(x => x.CheckCode == "NA-15" && x.Date == D);
        row.IssueCount.Should().Be(250);
        row.DetailCount.Should().Be(200);
        result.TotalIssueCount.Should().Be(250);
        result.ByCheck.Single(x => x.CheckCode == "NA-15").Count.Should().Be(250);
        result.ByUser.Single(x => x.UserId == 7).Count.Should().Be(125);
        result.IssueTotal.Should().Be(200);
        page.Total.Should().Be(200);
        page.Items.Should().BeEmpty();   // trang vượt ⇒ rỗng + tổng (R-11-06-29)
    }

    [Fact]
    public async Task MocNgay_TheoDongDongNgay_LatestOpenCloseLaCuaNgayD()
    {
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-1"));
        closed.Status.Should().BeTrue(closed.Message);
        var closedAt = NightAuditCloseRig.Today.AddDays(1).AddHours(2);
        var spy = Daily();
        var now = D.AddDays(1).AddHours(5);

        var result = await _rig.Scan(extra: [spy], onlyExtra: true, now: now).Service.Scan(Range(D.AddDays(-1), D.AddDays(1)));

        result.Status.Should().BeTrue(result.Message);
        var byDay = spy.Seen.ToDictionary(x => x.BusinessDate);
        byDay[D.AddDays(-1)].DayStartAt.Should().Be(D.AddDays(-1));   // chưa đóng D − 2 ⇒ 00:00
        byDay[D.AddDays(-1)].DayEndAt.Should().Be(now);
        byDay[D].DayEndAt.Should().Be(closedAt);   // dòng Close của D
        byDay[D].LatestOpenClose!.Date.Should().Be(D);
        byDay[D.AddDays(1)].DayStartAt.Should().Be(closedAt);   // Close của D − 1
        byDay[D.AddDays(1)].DayEndAt.Should().Be(now);
        byDay[D.AddDays(1)].LatestOpenClose.Should().BeNull();
        byDay[D.AddDays(1)].LastCloseAt.Should().Be(closedAt);
    }

    [Fact]
    public async Task BanTam_NguoiKhacVaKhachSan2_HetHan_ThieuMa()   // IDOR (R-11-06-4, 24)
    {
        var mine = (await _rig.Scan(extra: [Daily()], onlyExtra: true).Service.Scan(Range(D, D))).Data;

        var again = await _rig.Scan().Service.ScanResult(new NightAuditScanQuery { ScanRunId = mine.ScanRunId });
        var otherUser = await _rig.Scan(userId: NightAuditCloseRig.Owner + 100).Service.ScanResult(new NightAuditScanQuery { ScanRunId = mine.ScanRunId });
        var otherHotel = await _rig.Scan(departmentId: RoomServiceRig.Dept2).Service.ScanIssues(new NightAuditScanQuery { ScanRunId = mine.ScanRunId });
        var exportOther = await _rig.Scan(departmentId: RoomServiceRig.Dept2).Service.ScanExport(new NightAuditScanQuery { ScanRunId = mine.ScanRunId });
        var missing = await _rig.Scan().Service.ScanResult(new NightAuditScanQuery());
        var info = (await _rig.Scan().Service.ScanInfo()).Data;

        again.Status.Should().BeTrue(again.Message);
        again.Data.ScanRunId.Should().Be(mine.ScanRunId);
        otherUser.Message.Should().Be(NightAuditScanRules.MsgRunExpired);
        otherHotel.Message.Should().Be(NightAuditScanRules.MsgRunExpired);
        exportOther.Status.Should().BeFalse();
        missing.Message.Should().Be(NightAuditScanRules.MsgRunIdRequired);
        info.LatestScanRunId.Should().Be(mine.ScanRunId);
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task TrangSai_PageInvalid(int index, int size)
    {
        var run = (await _rig.Scan(extra: [Daily()], onlyExtra: true).Service.Scan(Range(D, D))).Data;

        var page = await _rig.Scan().Service.ScanIssues(new NightAuditScanQuery { ScanRunId = run.ScanRunId, PageIndex = index, PageSize = size });

        page.Message.Should().Be(NightAuditScanRules.MsgPageInvalid);
    }

    [Fact]
    public async Task DangChay_TuChoiLuotThuHai_XongThiGoDau()   // R-11-06-28
    {
        var request = _rig.Scan(extra: [Daily()], onlyExtra: true);
        (await request.Store.TryMarkRunningAsync(NightAuditCloseRig.Owner, 1, TimeSpan.FromMinutes(5), default)).Should().BeTrue();

        var second = await request.Service.Scan(Range(D, D));
        second.Message.Should().Be(NightAuditScanRules.MsgAlreadyRunning);

        await request.Store.ClearRunningAsync(NightAuditCloseRig.Owner, 1);
        var first = await request.Service.Scan(Range(D, D));
        var next = await request.Service.Scan(Range(D, D));   // lượt trước xong ⇒ dấu đã gỡ
        first.Status.Should().BeTrue(first.Message);
        next.Status.Should().BeTrue(next.Message);
    }

    [Fact]
    public async Task HuyCt_DungKhongLuu_GoDauDangChay()
    {
        using var cts = new CancellationTokenSource();
        var cancelling = Daily(result: _ => { cts.Cancel(); return NightAuditCheckResult.Pass(); });
        var request = _rig.Scan(extra: [cancelling], onlyExtra: true);

        var act = () => request.Service.Scan(Range(D.AddDays(-3), D), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        cancelling.Seen.Should().HaveCount(1);   // dừng sau ngày đang xử lý
        (await _rig.Scan().Service.ScanInfo()).Data.LatestScanRunId.Should().BeNull();   // không lưu
        (await request.Store.TryMarkRunningAsync(NightAuditCloseRig.Owner, 1, TimeSpan.FromMinutes(1), default)).Should().BeTrue();   // dấu đã gỡ
    }

    [Fact]
    public async Task QuaHan_NgayChuaXong_ChayLaiRiengNgay()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET GateCheckTimeoutSeconds = 1, GateRunTimeoutSeconds = 1 WHERE Id = 1");
        var slow = Daily(delay: TimeSpan.FromSeconds(5));
        var run = (await _rig.Scan(extra: [slow], onlyExtra: true).Service.Scan(Range(D, D))).Data;

        run.Days.Single().Done.Should().BeFalse();
        run.Rows.Single(x => x.CheckCode == "NA-15").Status.Should().Be(NightAuditCheckOutcome.StatusTimeout);
        run.Rows.Single(x => x.CheckCode == "NA-15").IssueCount.Should().Be(1);   // QUA_THOI_GIAN là vướng Chặn, không giả đạt

        var fast = Daily();
        var redo = await _rig.Scan(extra: [fast], onlyExtra: true).Service.ScanDay(new NightAuditScanDayCommand { ScanRunId = run.ScanRunId, Date = D });

        redo.Status.Should().BeTrue(redo.Message);
        redo.Data.Days.Single().Done.Should().BeTrue();
        redo.Data.Rows.Where(x => x.CheckCode == "NA-15").Should().ContainSingle().Which.Status.Should().Be(NightAuditCheckOutcome.StatusPass);
        var outside = await _rig.Scan(extra: [fast], onlyExtra: true).Service.ScanDay(new NightAuditScanDayCommand { ScanRunId = run.ScanRunId, Date = D.AddDays(-1) });
        outside.Message.Should().Be(NightAuditScanRules.MsgDateInvalid);
    }

    [Fact]
    public async Task Xuat_DungPhanHienThi_GhiNhatKyTruoc()
    {
        var two = Daily(result: _ => NightAuditCheckResult.From([new NightAuditIssue("A", "a", NightAuditIssueLevel.Block, "G1"), new NightAuditIssue("B", "b", NightAuditIssueLevel.Warning, "G2")]));
        var request = _rig.Scan(extra: [two], onlyExtra: true);
        var run = (await request.Service.Scan(Range(D.AddDays(-1), D))).Data;
        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var file = await request.Service.ScanExport(new NightAuditScanQuery { ScanRunId = run.ScanRunId, Level = "BLOCK", Date = D });

        file.Status.Should().BeTrue(file.Message);
        request.Export.Module.Should().Be("NightAudit/Scan");
        request.Export.Rows.Should().ContainSingle();   // lọc mức + ngày như đang hiển thị
        ((NightAuditScanExportRowDTO)request.Export.Rows[0]).Level.Should().Be("Chặn");
        request.Export.LogsAtCall.Should().Be(logsBefore + 1);   // nhật ký lõi TRƯỚC khi dựng tệp
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Scan (M11-F06-RUN_SCAN)%'").Should().Be(1);
    }

    [Fact]
    public async Task KhongKhoa_KhongGhiDuLieuNghiepVu()   // R-11-06-2, 33
    {
        var request = _rig.Scan(extra: [Daily()], onlyExtra: true);

        await request.Service.Scan(Range(D.AddDays(-2), D));

        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\"").Should().Be(0);
        _rig.BusinessDate().Should().Be(D);
    }

    [Fact]
    public async Task NA06_NhanhScan_XetPhongDaCheckout_DongNgayThiKhong()
    {
        // Phòng-đơn của giàn: Check-out, thuê ngày, nhận 21/11 14:00 → trả 23/11 12:00, chưa ghi tiền phòng đêm 21/11.
        var scan = (await _rig.Scan().Service.Scan(Range(D, D, "MOD-08", "NA-06"))).Data;
        var close = (await _rig.Request().Service.PreviewClose(new NightAuditIssueQuery())).Data;

        scan.Rows.Single(x => x.CheckCode == "NA-06").IssueCount.Should().Be(1);
        close.Checks.Single(x => x.CheckCode == "NA-06").IssueCount.Should().Be(0);
    }

    [Fact]
    public void KiemThat_KhaNangScan_DungDanhSachDaXacMinh()   // A-135 mục 3: chỉ THÊM khi đọc theo ngày; NA-21 kho KHÔNG hỗ trợ
    {
        Supports<FolioRoomChargeNightAuditCheck>().Should().BeTrue();
        Supports<FolioClosedOrderBalanceNightAuditCheck>().Should().BeTrue();
        Supports<FolioSealNightAuditCheck>().Should().BeTrue();
        Supports<ShiftCashNoShiftNightAuditCheck>().Should().BeTrue();
        Supports<ShiftTransactionLinkNightAuditCheck>().Should().BeTrue();
        Supports<ShiftClosedAuditNightAuditCheck>().Should().BeTrue();
        Supports<StockTransactionMismatchNightAuditCheck>().Should().BeTrue();
        Supports<StockNegativeNightAuditCheck>().Should().BeTrue();
        Supports<StockWrongDateNightAuditCheck>().Should().BeFalse();
        Supports<ShiftOpenNightAuditCheck>().Should().BeFalse();   // NA-08 cột «Không»
        // MOD-06 / MOD-08 bổ sung (NA-21 phần sổ cái chỉ xét (b) theo ngày; NA-24 không rà soát).
        Supports<FolioDuplicateRoomChargeNightAuditCheck>().Should().BeTrue();
        Supports<FolioWrongAmountNightAuditCheck>().Should().BeTrue();
        Supports<FolioCancelPairNightAuditCheck>().Should().BeTrue();
        Supports<FolioCrossReferenceNightAuditCheck>().Should().BeTrue();
        Supports<FolioFinalRoomNightAuditCheck>().Should().BeTrue();
        Supports<FolioClosedOrderTransactionNightAuditCheck>().Should().BeTrue();
        Supports<FolioWrongDateNightAuditCheck>().Should().BeTrue();
        Supports<FolioRoomPriceMismatchNightAuditCheck>().Should().BeTrue();
        Supports<FolioPartnerDebtMismatchNightAuditCheck>().Should().BeTrue();
        Supports<FolioRoomDayBindingNightAuditCheck>().Should().BeFalse();
        Supports<ReservationRoomConflictNightAuditCheck>().Should().BeTrue();
        Supports<ReservationStatusMismatchNightAuditCheck>().Should().BeTrue();
    }

    [Fact]
    public void DanhMuc_18TheoNgay_3HienTai()
    {
        NightAuditScanCatalog.Entries.Where(x => x.Kind == NightAuditScanKind.Daily).Select(x => x.CheckCode).Distinct().Should().HaveCount(18);
        NightAuditScanCatalog.Entries.Where(x => x.Kind == NightAuditScanKind.Current).Select(x => x.CheckCode).Should().BeEquivalentTo(["NA-25", "NA-28", "NA-36"]);
        NightAuditScanRules.MaxDays(null).Should().Be(31);
        NightAuditScanRules.MaxDays(366).Should().Be(31);
        NightAuditScanRules.DefaultRange(D, 31).From.Should().Be(D.AddDays(-7));
        NightAuditScanRules.DefaultRange(D, 5).From.Should().Be(D.AddDays(-4));
    }

    [Fact]
    public void DongChuaBiMoLai_TheoNgay()   // R-11-06-14: đóng, mở lại, đóng lại cùng ngày ⇒ lấy dòng mới nhất chưa bị Mở lại
    {
        NightAuditLog Row(int id, ENightAuditAction action, DateTime date) => new() { Id = id, Action = action, Date = date, CreatedDate = date.AddDays(1).AddHours(id) };

        var map = NightAuditScanRules.OpenClosesByDay(
        [
            Row(1, ENightAuditAction.Close, D.AddDays(-1)),
            Row(2, ENightAuditAction.Close, D),
            Row(3, ENightAuditAction.Reopen, D),
            Row(4, ENightAuditAction.SetDate, D.AddDays(5)),
            Row(5, ENightAuditAction.Close, D),
            Row(6, ENightAuditAction.Close, D.AddDays(1)),
            Row(7, ENightAuditAction.Reopen, D.AddDays(1)),
        ]);

        map[D.AddDays(-1)].Id.Should().Be(1);
        map[D].Id.Should().Be(5);
        map.Should().NotContainKey(D.AddDays(1));
    }

    [Fact]
    public async Task GianDoan_KiemHienTaiGhiChuaRaSoat_ChiDoneKhiChayDuNgayVaKiemHienTai()   // A-138 (3)
    {
        var tick = 0;
        DateTime Jumping() => D.AddDays(1).AddHours(2).AddMinutes(30 * tick++);   // mỗi lần đọc giờ +30 phút ⇒ vượt tuổi tối đa (ngày × CF-31 + 300 giây) ngay ngày đầu
        var daily = Daily();
        var current = Daily("NA-25", "MOD-06");

        var run = (await _rig.Scan(extra: [daily, current], onlyExtra: true, clock: Jumping).Service.Scan(Range(D.AddDays(-1), D))).Data;

        run.Status.Should().Be(NightAuditScanRules.StatusInterrupted);
        run.Days.Should().HaveCount(2).And.OnlyContain(x => !x.Done);
        daily.Seen.Should().BeEmpty();
        current.Seen.Should().BeEmpty();
        run.Rows.Should().ContainSingle(x => x.CheckCode == "NA-25").Which.Status.Should().Be(NightAuditScanRules.StatusNotScanned);

        var first = (await _rig.Scan(extra: [daily, current], onlyExtra: true).Service.ScanDay(new NightAuditScanDayCommand { ScanRunId = run.ScanRunId, Date = D.AddDays(-1) })).Data;
        first.Status.Should().Be(NightAuditScanRules.StatusInterrupted, "còn một ngày chưa xong");
        current.Seen.Should().BeEmpty();
        var last = (await _rig.Scan(extra: [daily, current], onlyExtra: true).Service.ScanDay(new NightAuditScanDayCommand { ScanRunId = run.ScanRunId, Date = D })).Data;

        last.Status.Should().Be(NightAuditScanRules.StatusDone);
        current.Seen.Should().ContainSingle();
        last.Rows.Should().ContainSingle(x => x.CheckCode == "NA-25").Which.Status.Should().Be(NightAuditCheckOutcome.StatusPass);
        last.Rows.Should().NotContain(x => x.Status == NightAuditScanRules.StatusNotScanned);
    }

    [Fact]
    public async Task ChayLaiNgayDaXong_TuChoiCoMa_VaTuChoiKhacMangMa()   // review đợt 3 (5), (7)
    {
        var run = (await _rig.Scan(extra: [Daily()], onlyExtra: true).Service.Scan(Range(D, D))).Data;

        var done = await _rig.Scan(extra: [Daily()], onlyExtra: true).Service.ScanDay(new NightAuditScanDayCommand { ScanRunId = run.ScanRunId, Date = D });
        var expired = await _rig.Scan().Service.ScanResult(new NightAuditScanQuery { ScanRunId = "khong-co" });
        var page = await _rig.Scan().Service.ScanIssues(new NightAuditScanQuery { ScanRunId = run.ScanRunId, PageIndex = 0 });
        var export = await _rig.Scan().Service.ScanExport(new NightAuditScanQuery { ScanRunId = "khong-co" });

        done.Status.Should().BeFalse();
        done.Data.ResultCode.Should().Be(NightAuditScanRules.CodeDayDone);
        done.Message.Should().Be("Ngày 21/11/2026 đã rà soát xong; muốn số mới thì chạy lượt rà soát mới.");
        expired.Data.ResultCode.Should().Be(NightAuditScanRules.CodeRunExpired);
        page.Data.ResultCode.Should().Be(NightAuditScanRules.CodePageInvalid);
        export.Field.Should().Be(NightAuditScanRules.CodeRunExpired);
    }

    private static bool Supports<T>() where T : class, INightAuditCheck =>((INightAuditCheck)RuntimeHelpers.GetUninitializedObject(typeof(T))).SupportsScan;
}
