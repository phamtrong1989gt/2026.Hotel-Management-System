using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>
/// Đối chiếu script nạp 17 quy tắc mặc định (R-14-02-19, -20, -21, -25) với bảng dữ liệu khởi tạo của SRS (<c>doc/</c>, chỉ đọc), với script nạp mẫu của #42 và với CHÍNH bộ kiểm của máy chủ: quy tắc nạp vào phải sửa / lưu lại được trên màn. Không chạy SQL.
/// </summary>
public sealed partial class NotificationRuleSeedScriptTests
{
    private const string ScriptName = "2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql";
    private const string TemplateScriptName = "2026-11-29_seed-mau-thong-bao-theo-khach-san.sql";
    private const string SsoScriptName = "2026-11-29_sso-093_notification-rule.sql";

    private sealed record SeedRule(string TemplateCode, string Trigger, ENotificationChannel Channel, int? Lead, string? SendAt, bool Active);

    private static string Script => File.ReadAllText(Path.Combine(RepoPaths.Sql, ScriptName)).Replace("\r\n", "\n");

    /// <summary>Đủ 17 quy tắc, 11 hoạt động (5 Email + 6 Internal) và 6 không (4 SMS + 2 Email), cặp (loại, kênh) không trùng; mỗi dòng qua bộ kiểm kênh / số nhắc / giờ gửi của máy chủ.</summary>
    [Fact]
    public void MoiQuyTacNap_QuaBoKiemCuaMayChu()
    {
        var rows = Parse(Script);

        rows.Should().HaveCount(17);
        rows.Select(x => (x.Trigger, x.Channel)).Should().OnlyHaveUniqueItems();
        rows.Count(x => x.Active).Should().Be(11);
        rows.Where(x => x.Active).GroupBy(x => x.Channel).ToDictionary(g => g.Key, g => g.Count()).Should().BeEquivalentTo(new Dictionary<ENotificationChannel, int> { [ENotificationChannel.Email] = 5, [ENotificationChannel.Internal] = 6 });
        rows.Where(x => !x.Active).GroupBy(x => x.Channel).ToDictionary(g => g.Key, g => g.Count()).Should().BeEquivalentTo(new Dictionary<ENotificationChannel, int> { [ENotificationChannel.Sms] = 4, [ENotificationChannel.Email] = 2 });
        rows.Select(Problem).Where(x => x != null).Should().BeEmpty();
        rows.Single(x => x.Trigger == "CHECKIN_REMINDER").Should().Match<SeedRule>(x => x.Lead == 1 && x.SendAt == "09:00");
        rows.Single(x => x.Trigger == "HOLD_UNTIL").Should().Match<SeedRule>(x => x.Lead == 60 && x.Active);
    }

    /// <summary>Script nạp ĐÚNG bảng dữ liệu khởi tạo của SRS: mẫu, loại, kênh, hoạt động, số nhắc, giờ gửi khớp từng dòng.</summary>
    [Fact]
    public void NoiDungNap_KhopBangDuLieuKhoiTao()
    {
        var source = DocumentRows();

        source.Should().HaveCount(17, "bảng dữ liệu khởi tạo của SRS có đúng mười bảy quy tắc");
        Differences(source, Parse(Script)).Should().BeEmpty();
    }

    /// <summary>Mỗi quy tắc trỏ mẫu cùng Code mà script nạp mẫu (#42) tạo, và mẫu đó cùng loại + kênh với quy tắc (không tạo quy tắc trỏ sai).</summary>
    [Fact]
    public void MauTro_CungMaCungLoaiCungKenh_VoiScriptNapMau()
    {
        var templates = Regex.Matches(File.ReadAllText(Path.Combine(RepoPaths.Sql, TemplateScriptName)).Replace("\r\n", "\n"), @"\(\d+, N'(?<code>[^']*)', N'(?:[^']|'')*', N'(?<trigger>[^']*)', (?<channel>\d),")
            .ToDictionary(m => m.Groups["code"].Value, m => (m.Groups["trigger"].Value, (ENotificationChannel)byte.Parse(m.Groups["channel"].Value, CultureInfo.InvariantCulture)));

        templates.Should().HaveCount(17);
        foreach (var rule in Parse(Script))
        {
            templates.Should().ContainKey(rule.TemplateCode);
            templates[rule.TemplateCode].Should().Be((rule.Trigger, rule.Channel), rule.TemplateCode);
        }
    }

    /// <summary>Đột biến trên BẢN SAO: đổi MỘT giá trị (hoạt động, số nhắc, giờ, kênh, loại, mẫu) thì phép đối chiếu với SRS bắt được.</summary>
    [Theory]
    [InlineData("N'TPL_WELCOME_CHECKIN_SMS',                   N'EV-03',              1, NULL, NULL,    0)", "N'TPL_WELCOME_CHECKIN_SMS',                   N'EV-03',              1, NULL, NULL,    1)")]
    [InlineData("N'CHECKIN_REMINDER',   0, 1,    '09:00', 1)", "N'CHECKIN_REMINDER',   0, 2,    '09:00', 1)")]
    [InlineData("N'BIRTHDAY_GREETING',  0, 0,    '09:00', 0)", "N'BIRTHDAY_GREETING',  0, 0,    '10:00', 0)")]
    [InlineData("N'EV-12',              0, NULL", "N'EV-12',              1, NULL")]
    [InlineData("N'TPL_HOLD_UNTIL_ALERT_INTERNAL',             N'HOLD_UNTIL',", "N'TPL_HOLD_UNTIL_ALERT_INTERNAL',             N'EV-14',")]
    [InlineData("N'TPL_BOOKING_CONFIRMED_SMS', ", "N'TPL_BOOKING_CONFIRMED_EMAIL', ")]
    public void DotBien_BiBat(string find, string replace)
    {
        Script.Should().Contain(find, "đột biến phải trúng chữ thật của script");

        Differences(DocumentRows(), Parse(Script.Replace(find, replace))).Should().NotBeEmpty();
    }

    /// <summary>Đột biến bộ kiểm máy chủ: số nhắc ngoài khoảng, kênh sai loại, thiếu giờ gửi đều bị <c>Problem</c> bắt.</summary>
    [Fact]
    public void DotBienBoKiem_BiBat()
    {
        Parse(Script.Replace("N'HOLD_UNTIL',         2, 60,", "N'HOLD_UNTIL',         2, 5,")).Select(Problem).Should().Contain(x => x != null);
        Parse(Script.Replace("N'EV-12',              0, NULL", "N'EV-12',              1, NULL")).Select(Problem).Should().Contain(x => x != null);
        Parse(Script.Replace("'09:00', 1)", "NULL, 1)")).Select(Problem).Should().Contain(x => x != null);
    }

    /// <summary>Chạy lặp không trùng, không đè bản đã sửa: đúng MỘT câu INSERT có NOT EXISTS theo (HotelId, TriggerCode, Channel), không UPDATE / DELETE quy tắc; CreatedUser 0; giờ UTC+7; mặc định chạy thử, bắt xác nhận CSDL; thiếu mẫu ⇒ dừng.</summary>
    [Fact]
    public void Script_ChiThem_ChayThuMacDinh_DungKhiThieuMau()
    {
        var code = Comments().Replace(Script, string.Empty);

        var inserts = Regex.Matches(code, @"INSERT\s+dbo\.NotificationRule\b[\s\S]*?;");
        inserts.Should().ContainSingle();
        inserts[0].Value.Should().MatchRegex(@"WHERE NOT EXISTS \(SELECT 1 FROM dbo\.NotificationRule x[^\n]*x\.HotelId = n\.HotelId AND x\.TriggerCode = r\.TriggerCode AND x\.Channel = r\.Channel");
        inserts[0].Value.Should().Contain("@Now, 0");
        Regex.IsMatch(code, @"\b(UPDATE|DELETE( FROM)?|MERGE|TRUNCATE TABLE)\s+dbo\.", RegexOptions.IgnoreCase).Should().BeFalse();
        code.Should().MatchRegex(@"@DryRun\s+bit\s+=\s+1;").And.MatchRegex(@"@ConfirmDb\s+sysname\s+=\s+N'';").And.Contain("DATEADD(HOUR, 7, SYSUTCDATETIME())");
        code.Should().Contain("THROW 52705", "khách sạn thiếu mẫu cần thiết thì dừng, không tạo quy tắc trỏ sai");
        code.Should().Contain("t.TriggerCode = r.TriggerCode AND t.Channel = r.Channel", "mẫu phải cùng loại và kênh");
        code.Should().NotContain("NotificationBatchItem", "đợt 2 không đụng tới");
    }

    /// <summary>
    /// Script đăng ký SSO: đúng ba hành động Index · Edit · Delete cho NotificationRule, menu theo cấu trúc hai vùng sso-096 «Thiết lập» ▸ «Thông báo» (A-140 C1 — không khai vùng gốc cũ TBAO),
    /// route notification-rule, không Export / Import, không cấp quyền (không ghi RoleDetail).
    /// </summary>
    [Fact]
    public void ScriptSso_BaHanhDong_KhongCapQuyen()
    {
        var code = Comments().Replace(File.ReadAllText(Path.Combine(RepoPaths.Sql, SsoScriptName)).Replace("\r\n", "\n"), string.Empty);

        Regex.Matches(code, @"\(N'NotificationRule', N'(?<action>\w+)'").Select(m => m.Groups["action"].Value).Should().Equal("Index", "Edit", "Delete");
        code.Should().Contain("('TL', NULL, N'Thiết lập', N'settings'").And.Contain("('TB', 'TL', N'Thông báo', N'notifications'")
            .And.Contain("(N'NotificationRule', 'TB',").And.Contain("N'notification-rule'");
        code.Should().NotContain("('TBAO', NULL", "không khai nhóm gốc cũ (A-140 C1)");
        code.Should().NotContain("Export").And.NotContain("Import");
        Regex.IsMatch(code, @"\b(INSERT|UPDATE|DELETE)\s+(INTO\s+)?adm\.RoleDetail\b", RegexOptions.IgnoreCase).Should().BeFalse();
        code.Should().MatchRegex(@"DECLARE @AppCode\s+nvarchar\(64\)\s+=\s+N'hms';").And.MatchRegex(@"@DryRun\s+bit\s+=\s+1");
    }

    private static string? Problem(SeedRule row)
    {
        var trigger = NotificationRuleRules.TriggerOf(row.Trigger);
        if (trigger is null)
            return row.Trigger + ": loại lạ";
        var error = NotificationRuleRules.CheckChannel(trigger.Value, row.Channel)
                    ?? NotificationRuleRules.CheckLeadOffset(trigger.Value, row.Lead)
                    ?? NotificationRuleRules.CheckSendAt(trigger.Value, row.SendAt, out _);
        return error is null ? null : $"{row.Trigger}/{row.Channel}: {error.Message}";
    }

    private static List<string> Differences(List<SeedRule> source, List<SeedRule> script)
    {
        var differences = source.Except(script).Select(x => $"SRS có mà script thiếu hoặc khác: {x.Trigger}/{x.Channel}").ToList();
        differences.AddRange(script.Except(source).Select(x => $"script khác SRS: {x.Trigger}/{x.Channel}"));
        if (script.Count != source.Count)
            differences.Add($"số dòng: SRS {source.Count}, script {script.Count}");
        return differences;
    }

    private static List<SeedRule> DocumentRows()
    {
        var path = Path.Combine(RepoPaths.Software, "doc", "modules", "MOD-14_thong-bao-tu-dong", "05_du-lieu.md");
        File.Exists(path).Should().BeTrue($"cần bảng dữ liệu khởi tạo của SRS tại {path} để đối chiếu");

        // Hàng bảng: | `Code` | Name | `TriggerCode` | Kênh (n) | Subject | BodyTemplate | Quy tắc chung mặc định |
        return File.ReadAllLines(path)
            .Where(line => line.StartsWith("| `TPL_", StringComparison.Ordinal))
            .Select(line => line.Split('|').Skip(1).Select(cell => cell.Trim()).ToArray())
            .Select(cells =>
            {
                var rule = cells[6];
                var lead = Regex.Match(rule, @"`LeadOffset` (\d+) (?:ngày|phút)");
                var sendAt = Regex.Match(rule, @"`SendAtTime` (\d\d:\d\d)");
                return new SeedRule(cells[0].Trim('`'), cells[2].Trim('`'), (ENotificationChannel)byte.Parse(Regex.Match(cells[3], @"\((\d)\)").Groups[1].Value, CultureInfo.InvariantCulture),
                    lead.Success ? int.Parse(lead.Groups[1].Value, CultureInfo.InvariantCulture) : null, sendAt.Success ? sendAt.Groups[1].Value : null, rule.StartsWith("Hoạt động", StringComparison.Ordinal));
            })
            .ToList();
    }

    private static List<SeedRule> Parse(string script)
        => Row().Matches(script)
            .Select(m => new SeedRule(m.Groups["code"].Value, m.Groups["trigger"].Value, (ENotificationChannel)byte.Parse(m.Groups["channel"].Value, CultureInfo.InvariantCulture),
                m.Groups["lead"].Value == "NULL" ? null : int.Parse(m.Groups["lead"].Value, CultureInfo.InvariantCulture),
                m.Groups["send"].Value == "NULL" ? null : m.Groups["send"].Value.Trim('\''), m.Groups["active"].Value == "1"))
            .ToList();

    [GeneratedRegex(@"\(\s*\d+,\s*N'(?<code>[^']*)',\s*N'(?<trigger>[^']*)',\s*(?<channel>\d),\s*(?<lead>NULL|\d+),\s*(?<send>NULL|'[^']*'),\s*(?<active>[01])\)")]
    private static partial Regex Row();

    [GeneratedRegex(@"/\*[\s\S]*?\*/|--[^\n]*")]
    private static partial Regex Comments();
}
