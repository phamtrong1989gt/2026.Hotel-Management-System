using System.Text.RegularExpressions;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Gate A-233 (F-11-01 R-11-01-14; review kiến trúc K1-3, K1-11): (1) PMS đọc MỘT đồng hồ (<c>AppClock.Now</c>) — không tự cộng giờ vào <c>UtcNow</c>, không đổi múi từ <c>UtcNow</c>, không đọc thẳng
/// <c>DateTime.Now</c> / <c>UtcNow</c>; (2) ghép «ngày + giờ trong ngày» chỉ ở các chỗ chừa TƯỜNG MINH (đường dẫn, số lần, lý do). Bộ quét đọc cả tệp (bắt được biểu thức xuống dòng) và tự kiểm trên mã mẫu.
/// Giới hạn CÒN LẠI (không bắt được): gán <c>UtcNow</c> sang biến rồi gọi <c>.AddHours</c> / <c>.ToLocalTime</c> trên biến; gán <c>TimeOfDay</c> / <c>TimeOnly</c> sang biến rồi cộng / ghép.
/// </summary>
public sealed class PmsClockRulesTests
{
    private static readonly Regex UtcShift = new(@"UtcNow\s*(\.\s*(Add\w*|ToLocalTime)\s*\(|\+)|ConvertTime\w*\s*\(\s*(AppClock|DateTime(Offset)?)\s*\.\s*UtcNow", RegexOptions.Compiled);

    private static readonly Regex MachineClock = new(@"(?<![\w.])(System\s*\.\s*)?DateTime(Offset)?\s*\.\s*(Now|UtcNow|Today)\b", RegexOptions.Compiled);

    // Cộng TimeOfDay (đứng phải hoặc đứng trái dấu +) và Add…(…TimeOfDay…).
    private static readonly Regex Compose = new(@"\+\s*(?:\([^;{}]*?\)|[\w.!?()\[\]]*?)\s*\.\s*TimeOfDay\b|\.\s*ToDateTime\s*\(\s*TimeOnly\s*\.\s*FromDateTime\b|\.\s*TimeOfDay(\s*\.\s*Ticks)?\s*\)?\s*\+(?!\+)|\.\s*Add\w*\s*\([^;]*?\.\s*TimeOfDay\b", RegexOptions.Compiled);

    /// <summary>Chỗ được phép (đường dẫn tính từ thư mục module, số lần khớp, LÝ DO). Thêm chỗ mới phải có lý do được dev duyệt.</summary>
    private static readonly (string File, int Count, string Reason)[] ComposeAllowed =
    [
        ("Application/ReservationActualTimeRules.cs", 1, "Lớp luật giờ: DefaultStamp là định nghĩa «ngày hệ thống + giờ hiện tại» (decisions #102)."),
        ("Application/ReservationEditRules.cs", 1, "WithDate: đổi NGÀY của giờ DỰ KIẾN, giữ giờ trong ngày — hàm dùng chung cho mọi nơi đổi ngày."),
        ("Application/PmsReportDocuments.Shift.cs", 1, "SystemAt: cách HIỂN THỊ báo cáo ca Shift #43–#45 dev đã chốt — chưa đổi ở lượt A-233."),
    ];

    private static readonly (string File, int Count, string Reason)[] ClockAllowed =
    [
        ("Application/DeclarationTempFileStore.cs", 1, "Tuổi tệp tạm: so với GetLastWriteTimeUtc của hệ tệp (giờ UTC của máy), không phải giờ nghiệp vụ."),
        ("Application/ReservationGuestImportFileStore.cs", 1, "Tuổi tệp tạm: so với GetLastWriteTimeUtc của hệ tệp (giờ UTC của máy), không phải giờ nghiệp vụ."),
        ("Application/NightAuditClockZoneCheck.cs", 1, "Đọc múi giờ của MÁY để cảnh báo cấu hình lệch UTC+7 — chính là chỗ canh đồng hồ."),
        ("Application/PmsReportPrinter.cs", 2, "Mốc trong TÊN tệp tải về, không phải dữ liệu lưu hay so sánh."),
    ];

    private static string Root => Path.Combine(RepoPaths.Modules, "App.Modules.PMS");

    private static Dictionary<string, List<string>> Scan(Regex rule)
    {
        var files = Directory.GetFiles(Root, "*.cs", SearchOption.AllDirectories)
            .Select(x => (Path: x, Relative: Path.GetRelativePath(Root, x).Replace('\\', '/')))
            .Where(x => !x.Relative.StartsWith("bin/", StringComparison.Ordinal) && !x.Relative.StartsWith("obj/", StringComparison.Ordinal))
            .ToList();
        files.Count.Should().BeGreaterThan(500, "đường dẫn quét phải trúng module PMS (không quét rỗng)");
        return files.Select(x => (x.Relative, Found: Matches(File.ReadAllText(x.Path), rule))).Where(x => x.Found.Count > 0).ToDictionary(x => x.Relative, x => x.Found);
    }

    // Bỏ chú thích dòng rồi khớp trên CẢ văn bản (xuống dòng giữa biểu thức vẫn bắt được).
    private static List<string> Matches(string text, Regex rule)
    {
        var code = Regex.Replace(text, @"//[^\r\n]*", string.Empty);
        return rule.Matches(code).Select(m => $"dòng {code.AsSpan(0, m.Index).Count('\n') + 1}: {Regex.Replace(m.Value, @"\s+", " ")}").ToList();
    }

    private static void Verify(Regex rule, (string File, int Count, string Reason)[] allowed, string because)
    {
        var found = Scan(rule);
        var violations = found.Where(x => x.Value.Count != allowed.FirstOrDefault(a => a.File == x.Key).Count)
            .SelectMany(x => x.Value.Select(line => $"{x.Key} {line}")).ToList();
        violations.Should().BeEmpty(because);
        foreach (var (file, count, reason) in allowed)
        {
            (found.GetValueOrDefault(file)?.Count ?? 0).Should().Be(count, $"{file}: mục chừa phải còn khớp mã thật");
            reason.Length.Should().BeGreaterThan(30);
        }
    }

    [Fact]
    public void KhongTuCongGioVaoUtcNow()
        => Verify(UtcShift, [], "MỘT đồng hồ: dùng AppClock.Now, máy chủ đặt UTC+7 (R-11-01-14, A-233)");

    [Fact]
    public void KhongDocThangDongHoMay_NgoaiChoChua()
        => Verify(MachineClock, ClockAllowed, "giờ nghiệp vụ đọc AppClock.Now (R-11-01-14, A-233)");

    [Fact]
    public void GhepNgayVoiGioTrongNgay_ChiOChoChuaTuongMinh()
        => Verify(Compose, ComposeAllowed, "ghép «ngày + giờ trong ngày» đi qua ReservationActualTimeRules / ReservationEditRules.WithDate (A-233)");

    [Fact]
    public void KiemDongHoLucKhoiDong_DaDangKy()
        => File.ReadAllText(Path.Combine(Root, "PmsModule.cs")).Should().Contain("AddHostedService<NightAuditClockZoneCheck>()", "R-11-01-14: khởi động lệch múi giờ phải có cảnh báo");

    [Theory]
    [InlineData("var x = DateTime.SpecifyKind(AppClock.UtcNow.AddHours(7), DateTimeKind.Unspecified);", true)]
    [InlineData("var x = DateTime.UtcNow + TimeSpan.FromHours(7);", true)]
    [InlineData("var x = AppClock.UtcNow .AddMinutes(420);", true)]
    [InlineData("var x = TimeZoneInfo.ConvertTimeFromUtc(AppClock.UtcNow, zone);", true)]
    [InlineData("var x = AppClock.UtcNow\n    .AddHours(7);", true)]
    [InlineData("var x = AppClock.UtcNow.ToLocalTime();", true)]
    [InlineData("var x = AppClock.Now.AddHours(7);", false)]
    [InlineData("var x = AppClock.UtcNow; // UtcNow.AddHours(7) cũ", false)]
    public void BoQuet_UtcNow(string code, bool caught) => (Matches(code, UtcShift).Count > 0).Should().Be(caught);

    [Theory]
    [InlineData("var x = DateTime.Now;", true)]
    [InlineData("var x = System.DateTime.UtcNow;", true)]
    [InlineData("var x = DateTime.Today;", true)]
    [InlineData("var x = DateTimeOffset.Now;", true)]
    [InlineData("var x = DateTime\n    .Now;", true)]
    [InlineData("var x = AppClock.Now;", false)]
    [InlineData("var x = row.DateTime.Now;", false)]
    public void BoQuet_DongHoMay(string code, bool caught) => (Matches(code, MachineClock).Count > 0).Should().Be(caught);

    [Theory]
    [InlineData("CheckOutTime = newDate + rr.CheckOutTime.TimeOfDay,", true)]
    [InlineData("var x = day.Date + now.TimeOfDay;", true)]
    [InlineData("var x = day.Date.Add(now.TimeOfDay);", true)]
    [InlineData("var x = day.AddTicks(now.TimeOfDay.Ticks);", true)]
    [InlineData("var x = start!.Value.Date + (moment).TimeOfDay;", true)]
    [InlineData("var x = now.TimeOfDay + day.Date;", true)]
    [InlineData("var x = (now.TimeOfDay) + day;", true)]
    [InlineData("var x = day.Date +\n    now.TimeOfDay;", true)]
    [InlineData("var x = day.Date.Add(\n    now.TimeOfDay);", true)]
    [InlineData("var x = now\n    .TimeOfDay + day.Date;", true)]
    [InlineData("var x = day + (a ?? b).TimeOfDay;", true)]
    [InlineData("var x = day.Date + ( moment ) .TimeOfDay;", true)]
    [InlineData("var x = DateOnly.FromDateTime(day).ToDateTime(TimeOnly.FromDateTime(now));", true)]
    [InlineData("var x = date.ToDateTime(TimeOnly.MinValue);", false)]
    [InlineData("var x = sent.Date + standard.ToTimeSpan();", false)]
    [InlineData("var stop = end.TimeOfDay == TimeSpan.Zero ? end.Date : end.Date.AddDays(1);", false)]
    public void BoQuet_GhepGio(string code, bool caught) => (Matches(code, Compose).Count > 0).Should().Be(caught);
}
