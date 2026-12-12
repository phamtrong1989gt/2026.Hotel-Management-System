using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Chủ cổng GATE-05 / GATE-06 (R-11-02-9…20, R-11-03-13) và khuôn <c>CheckSummary</c> (R-11-02-43, R-11-04-14…16) — hàm thuần / không CSDL: lỗi ⇒ NA-09, quá hạn ⇒ NA-10, NA-32 liệt kê cặp thiếu,
/// dừng ở Chặn đầu ở TX-08, NA-01 / NA-37 theo ngày đồng hồ, CF-30 ranh giới.
/// </summary>
public sealed class NightAuditGateRunnerTests
{
    private static readonly DateTime D = new(2026, 11, 21);

    private static NightAuditCheckContext Ctx(NightAuditGate gate = NightAuditGate.Close, DateTime? now = null, NightAuditLog? latest = null, int? reopenHours = null) => new()
    {
        HotelId = 1, Gate = gate, Mode = NightAuditCheckMode.Preview, BusinessDate = D, Now = now ?? D.AddDays(1).AddHours(2), DayStartAt = D, DayEndAt = D.AddDays(1), LatestLog = latest, ReopenDayWithinHours = reopenHours,
    };

    private static readonly NightAuditGateLimits Limits = new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));

    private static List<INightAuditCheck> AllRequired() => NightAuditRules.RequiredClosePairs.Select(x => (INightAuditCheck)new StubNightAuditCheck(x.CheckCode, x.Module)).ToList();

    [Fact]
    public void DanhSachBatBuoc_31Cap_NA21HaiCap()
    {
        NightAuditRules.RequiredClosePairs.Should().HaveCount(31).And.OnlyHaveUniqueItems();
        NightAuditRules.RequiredClosePairs.Count(x => x.CheckCode == "NA-21").Should().Be(2);
        NightAuditRules.RequiredClosePairs.Should().NotContain(x => x.CheckCode == "NA-36" || x.CheckCode == "NA-37");
    }

    [Fact]
    public async Task DuCap_K35_TatCaDat()
    {
        var run = await new NightAuditGateRunner(AllRequired(), NullLogger<NightAuditGateRunner>.Instance).RunAsync(Ctx(), Limits, false, CancellationToken.None);

        run.CheckCount.Should().Be(35);   // R-11-02-9: 31 + NA-01, NA-32, NA-33, NA-37
        run.TotalIssues.Should().Be(0);
        run.Outcomes.Last().Descriptor.CheckCode.Should().Be("NA-32");
    }

    [Fact]
    public async Task KiemLoi_NA09_KiemQuaHan_NA10_CacKiemKhacVanChay()
    {
        var checks = AllRequired();
        checks[0] = new StubNightAuditCheck("NA-02", "MOD-06") { Throw = true };
        checks[1] = new StubNightAuditCheck("NA-03", "MOD-06") { Delay = TimeSpan.FromSeconds(30) };
        var limits = new NightAuditGateLimits(TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(10));

        var run = await new NightAuditGateRunner(checks, NullLogger<NightAuditGateRunner>.Instance).RunAsync(Ctx(), limits, false, CancellationToken.None);

        run.Outcomes.Single(x => x.Descriptor.CheckCode == "NA-02").Status.Should().Be("ERROR");
        run.Outcomes.Single(x => x.Descriptor.CheckCode == "NA-02").Result.Issues.Single().IssueCode.Should().Be("KIEM_TRA_LOI");
        run.Outcomes.Single(x => x.Descriptor.CheckCode == "NA-03").Status.Should().Be("TIMEOUT");
        run.Outcomes.Single(x => x.Descriptor.CheckCode == "NA-03").Result.Issues.Single().Message.Should().Be("Không kiểm tra được điều kiện của Đặt phòng");
        run.CountOf(NightAuditIssueLevel.Block).Should().Be(2);
        run.CheckCount.Should().Be(35);   // vẫn chạy hết + NA-32 đạt
    }

    [Fact]
    public async Task NA32_LietKeCapThieu()
    {
        var run = await new NightAuditGateRunner([new StubNightAuditCheck("NA-02", "MOD-06")], NullLogger<NightAuditGateRunner>.Instance).RunAsync(Ctx(), Limits, false, CancellationToken.None);

        var na32 = run.Outcomes.Single(x => x.Descriptor.CheckCode == "NA-32");
        na32.Result.Total.Should().Be(30);
        na32.Result.CountOf(NightAuditIssueLevel.Block).Should().Be(4);      // A-123(2): MOD-06 đã đăng ký NA-02 ⇒ thiếu NA-03 / 04 / 25 / 26 là CHẶN
        na32.Result.CountOf(NightAuditIssueLevel.Warning).Should().Be(26);   // A-122: module chưa đăng ký kiểm nào ⇒ CẢNH BÁO
        na32.Result.Issues.Should().Contain(x => x.GroupKey == "NA-21 · Kho" && x.IssueCode == "KIEM_TRA_KHONG_DANG_KY" && x.Level == NightAuditIssueLevel.Warning);
        na32.Result.Issues.Should().Contain(x => x.GroupKey == "NA-25 · Đặt phòng" && x.Level == NightAuditIssueLevel.Block);
    }

    [Fact]
    public void ActorCounts_ToiDa20Nguoi_TongGiuDung()
    {
        var issues = Enumerable.Range(1, 25).SelectMany(u => Enumerable.Repeat(new NightAuditIssue("X", "x", NightAuditIssueLevel.Warning, null, u), u)).ToList();

        var result = NightAuditCheckResult.From(issues);

        result.ActorCounts.Count(x => x.UserId is not null).Should().Be(20);
        result.ActorCounts.Where(x => x.UserId is not null).Min(x => x.UserId).Should().Be(6);   // 20 người nhiều vướng nhất
        result.Total.Should().Be(Enumerable.Range(1, 25).Sum());
    }

    [Fact]
    public async Task CheDoTX08_DungOVuongChanDau_KhongChayNA32()
    {
        var checks = AllRequired();
        checks[0] = new StubNightAuditCheck("NA-02", "MOD-06", result: StubNightAuditCheck.One("PHONG_DEN_HAN_TRA", NightAuditIssueLevel.Block));
        var later = (StubNightAuditCheck)checks[5];

        var run = await new NightAuditGateRunner(checks, NullLogger<NightAuditGateRunner>.Instance).RunAsync(Ctx(), Limits, true, CancellationToken.None);

        run.StoppedAtBlock.Should().BeTrue();
        later.Seen.Should().BeEmpty();
        run.Outcomes.Should().NotContain(x => x.Descriptor.CheckCode == "NA-32");
    }

    [Theory]
    [InlineData("2026-11-20 23:00", "NGAY_SAU_DONG_VUOT_DONG_HO", NightAuditIssueLevel.Block)]
    [InlineData("2026-11-21 23:00", "DONG_TRUOC_NUA_DEM", NightAuditIssueLevel.Warning)]
    public async Task NA01_TheoNgayDongHo(string now, string code, NightAuditIssueLevel level)
    {
        var result = await new NightAuditClockCheck().RunAsync(Ctx(now: DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture)), CancellationToken.None);

        result.Issues.Single().IssueCode.Should().Be(code);
        result.Issues.Single().Level.Should().Be(level);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public async Task NA37_TreTuHaiNgay_CanhBaoCanLyDo(int lagDays, int expected)
    {
        var result = await new NightAuditLagCheck().RunAsync(Ctx(now: D.AddDays(lagDays).AddHours(1)), CancellationToken.None);

        result.CountOf(NightAuditIssueLevel.ReasonWarning).Should().Be(expected);
    }

    [Theory]
    [InlineData(null, 0, 0)]       // trống = không giới hạn
    [InlineData(0, 0, 1)]          // 0 = không cho mở lại
    [InlineData(1, 60, 0)]         // đúng bằng hạn = còn hạn
    [InlineData(1, 61, 1)]         // quá hạn
    public async Task CF30_RanhGioi(int? hours, int minutesAfterClose, int expected)
    {
        var closedAt = D.AddDays(1).AddHours(2);
        var latest = new NightAuditLog { Id = 9, Action = ENightAuditAction.Close, Date = D, CreatedDate = closedAt };

        var result = await new NightAuditReopenDeadlineCheck().RunAsync(Ctx(NightAuditGate.Reopen, closedAt.AddMinutes(minutesAfterClose), latest, hours), CancellationToken.None);

        result.CountOf(NightAuditIssueLevel.Block).Should().Be(expected);
    }

    [Fact]
    public async Task GATE06_DongMoiNhatKhongPhaiClose_Chan()
    {
        var reopen = new NightAuditLog { Id = 10, Action = ENightAuditAction.Reopen, Date = D };

        (await new NightAuditReopenTargetCheck().RunAsync(Ctx(NightAuditGate.Reopen, latest: reopen), CancellationToken.None)).Total.Should().Be(1);
        (await new NightAuditReopenTargetCheck().RunAsync(Ctx(NightAuditGate.Reopen, latest: null), CancellationToken.None)).Total.Should().Be(1);
    }

    [Fact]
    public void CheckSummary_KhuonR110243_SapMa_TopNamNguoi_LyDoChiMucR_BoChan()
    {
        var users = Enumerable.Range(1, 7).SelectMany(u => Enumerable.Repeat(new NightAuditIssue("X", "x", NightAuditIssueLevel.Warning, null, u), u)).ToList();
        var run = new NightAuditGateRun
        {
            Outcomes =
            [
                Outcome("NA-20", "MOD-08", NightAuditCheckResult.From([new NightAuditIssue("R", "r", NightAuditIssueLevel.ReasonWarning)])),
                Outcome("NA-04", "MOD-06", NightAuditCheckResult.From(users)),
                Outcome("NA-34", "MOD-08", NightAuditCheckResult.From([new NightAuditIssue("H", "h", NightAuditIssueLevel.HighWarning), new NightAuditIssue("B", "b", NightAuditIssueLevel.Block)])),
                Outcome("NA-21", "MOD-08", NightAuditCheckResult.From([new NightAuditIssue("R", "r", NightAuditIssueLevel.ReasonWarning, null, 5)])),
                Outcome("NA-21", "MOD-12", NightAuditCheckResult.From([new NightAuditIssue("R", "r", NightAuditIssueLevel.ReasonWarning, null, 5)])),
            ],
        };

        var summary = NightAuditSummary.Build(run, new Dictionary<string, string> { ["NA-20"] = "a;b\nc", ["NA-21"] = "chung" });

        summary.Should().Be("NA-04:W:28:u7=7,u6=6,u5=5,u4=4,u3=3,khac=3:;NA-20:R:1::a,b c;NA-21:R:2:u5=2:chung;NA-34:H:1::");
        NightAuditSummary.HighWarningCount(summary).Should().Be(1);
        NightAuditSummary.Parse(summary).Should().OnlyContain(x => x.Parsed);
    }

    private static NightAuditCheckOutcome Outcome(string code, string module, NightAuditCheckResult result)
        => new() { Descriptor = new NightAuditCheckDescriptor(code, module, NightAuditGate.Close), Result = result };
}
