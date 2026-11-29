using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>
/// Đối chiếu script nạp 17 mẫu mặc định (R-14-01-22, -23, -27) với CHÍNH bộ kiểm của máy chủ: mẫu nạp vào phải sửa / lưu lại được trên màn. Đọc tệp script thật; không chạy SQL.
/// </summary>
public sealed partial class NotificationTemplateSeedScriptTests
{
    private const string ScriptName = "2026-11-29_seed-mau-thong-bao-theo-khach-san.sql";

    private static string Script => File.ReadAllText(Path.Combine(RepoPaths.Sql, ScriptName)).Replace("\r\n", "\n");

    /// <summary>Đủ 17 mã của đặc tả (7 Email · 4 SMS · 6 Internal), mẫu nào cũng qua bộ kiểm Mã / Tên / kênh / Tiêu đề / độ dài / biến và không thiếu {{OptOutText}}.</summary>
    [Fact]
    public void MoiMauNap_QuaBoKiemCuaMayChu()
    {
        var rows = Parse(Script);

        rows.Select(x => x.Code).Should().OnlyHaveUniqueItems().And.BeEquivalentTo(
            "TPL_BOOKING_CONFIRMED_EMAIL", "TPL_CHECKIN_REMINDER_EMAIL", "TPL_WELCOME_CHECKIN_EMAIL", "TPL_INVOICE_ISSUED_EMAIL", "TPL_RESERVATION_CANCELLED_EMAIL",
            "TPL_BIRTHDAY_GREETING_EMAIL", "TPL_RESERVATION_CHANGED_EMAIL", "TPL_WELCOME_CHECKIN_SMS", "TPL_CHECKOUT_REMINDER_SMS", "TPL_BOOKING_CONFIRMED_SMS",
            "TPL_RESERVATION_CANCELLED_SMS", "TPL_STOCK_NEGATIVE_ALERT_INTERNAL", "TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL", "TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL",
            "TPL_HOLD_UNTIL_ALERT_INTERNAL", "TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL", "TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL");
        rows.GroupBy(x => x.Channel).ToDictionary(g => g.Key, g => g.Count()).Should().BeEquivalentTo(new Dictionary<ENotificationChannel, int>
        {
            [ENotificationChannel.Email] = 7, [ENotificationChannel.Sms] = 4, [ENotificationChannel.Internal] = 6,
        });
        rows.Select(Problem).Where(x => x != null).Should().BeEmpty();
        rows.Where(x => x.Channel == ENotificationChannel.Sms).Should().OnlyContain(x => x.Subject == null);
    }

    /// <summary>Script nạp NGUYÊN VĂN bảng dữ liệu khởi tạo của SRS: Code, Name, TriggerCode, Channel, Subject (SMS "-" = NULL), BodyTemplate khớp từng ký tự (R-14-01-22). Đọc <c>doc/</c> chỉ đọc.</summary>
    [Fact]
    public void NoiDungNap_NguyenVanBangDuLieuKhoiTao()
    {
        var source = DocumentRows();

        source.Should().HaveCount(17, "bảng dữ liệu khởi tạo của SRS có đúng mười bảy mẫu");
        Differences(source, Parse(Script)).Should().BeEmpty();
    }

    /// <summary>Đột biến trên BẢN SAO: đổi MỘT chữ ở tên / tiêu đề / nội dung / kênh / loại của script thì phép đối chiếu nguyên văn bắt được.</summary>
    [Theory]
    [InlineData("N'Xác nhận đặt phòng', N'EV-01'", "N'Xác nhận đặt chỗ', N'EV-01'")]
    [InlineData("N'Nhắc lịch nhận phòng tại {{HotelName}}'", "N'Nhắc lịch nhận phòng ở {{HotelName}}'")]
    [InlineData("hẹn gặp lại", "hẹn sớm gặp lại")]
    [InlineData("N'EV-12', 0,", "N'EV-12', 1,")]
    [InlineData("N'EV-14', 2,", "N'EV-10', 2,")]
    public void DotBienNoiDung_BiBat(string find, string replace)
    {
        Script.Should().Contain(find, "đột biến phải trúng chữ thật của script");

        Differences(DocumentRows(), Parse(Script.Replace(find, replace))).Should().NotBeEmpty();
    }

    /// <summary>Đột biến trên BẢN SAO chuỗi: sai tên biến / thêm tiêu đề cho SMS / bỏ {{OptOutText}} đều bị phép đối chiếu bắt (test không mù).</summary>
    [Fact]
    public void DotBienScript_BiBat()
    {
        Parse(Script.Replace("{{LookupCode}}", "{{LookupCod}}")).Select(Problem).Should().Contain(x => x != null);
        Parse(Script.Replace(", 1, NULL,", ", 1, N'Tiêu đề',")).Select(Problem).Should().Contain(x => x != null);
        Parse(Script.Replace("{{OptOutText}}", string.Empty)).Select(Problem).Should().Contain(x => x != null);
    }

    /// <summary>Chạy lặp không trùng, không đè bản đã sửa: đúng MỘT câu INSERT có NOT EXISTS theo (HotelId, Code), không UPDATE / DELETE mẫu; CreatedUser 0; mặc định chạy thử và bắt xác nhận CSDL.</summary>
    [Fact]
    public void Script_ChiThem_ChayThuMacDinh()
    {
        var code = Comments().Replace(Script, string.Empty);

        var inserts = Regex.Matches(code, @"INSERT\s+dbo\.NotificationTemplate\b[\s\S]*?;");
        inserts.Should().ContainSingle();
        inserts[0].Value.Should().MatchRegex(@"WHERE NOT EXISTS \(SELECT 1 FROM dbo\.NotificationTemplate x[^\n]*x\.HotelId = h\.Id AND x\.Code = t\.Code");
        inserts[0].Value.Should().Contain("1, @Now, 0");
        Regex.IsMatch(code, @"\b(UPDATE|DELETE( FROM)?|MERGE|TRUNCATE TABLE)\s+dbo\.", RegexOptions.IgnoreCase).Should().BeFalse();
        code.Should().MatchRegex(@"@DryRun\s+bit\s+=\s+1;").And.MatchRegex(@"@ConfirmDb\s+sysname\s+=\s+N'';").And.Contain("DATEADD(HOUR, 7, SYSUTCDATETIME())");
    }

    private static List<(string Code, string Name, string Trigger, ENotificationChannel Channel, string? Subject, string Body)> DocumentRows()
    {
        var path = Path.Combine(RepoPaths.Software, "doc", "modules", "MOD-14_thong-bao-tu-dong", "05_du-lieu.md");
        File.Exists(path).Should().BeTrue($"cần bảng dữ liệu khởi tạo của SRS tại {path} để đối chiếu nguyên văn script nạp");

        // Hàng bảng: | `Code` | Name | `TriggerCode` | Kênh (n) | Subject | BodyTemplate | Quy tắc chung mặc định |
        return File.ReadAllLines(path)
            .Where(line => line.StartsWith("| `TPL_", StringComparison.Ordinal))
            .Select(line => line.Split('|').Skip(1).Select(cell => cell.Trim()).ToArray())
            .Select(cells => (cells[0].Trim('`'), cells[1], cells[2].Trim('`'),
                (ENotificationChannel)byte.Parse(Regex.Match(cells[3], @"\((\d)\)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                cells[4] == "-" ? null : cells[4], cells[5]))
            .ToList();
    }

    private static List<string> Differences(
        List<(string Code, string Name, string Trigger, ENotificationChannel Channel, string? Subject, string Body)> source,
        List<(string Code, string Name, string Trigger, ENotificationChannel Channel, string? Subject, string Body)> script)
    {
        var differences = source.Except(script).Select(x => $"SRS có mà script thiếu hoặc khác: {x.Code}").ToList();
        differences.AddRange(script.Except(source).Select(x => $"script khác SRS: {x.Code}"));
        if (script.Count != source.Count)
            differences.Add($"số dòng: SRS {source.Count}, script {script.Count}");
        return differences;
    }

    private static string? Problem((string Code, string Name, string Trigger, ENotificationChannel Channel, string? Subject, string Body) row)
    {
        var trigger = NotificationTriggerCodes.FromCode(row.Trigger);
        var error = NotificationTemplateRules.CheckCode(row.Code)
                    ?? NotificationTemplateRules.CheckName(row.Name)
                    ?? NotificationTemplateRules.CheckContent(trigger, row.Channel, row.Subject, row.Body);
        if (error != null)
            return $"{row.Code}: {error.Message}";
        return NotificationTemplateRules.IsMissingOptOut(trigger, row.Body) ? row.Code + ": thiếu OptOutText" : null;
    }

    private static List<(string Code, string Name, string Trigger, ENotificationChannel Channel, string? Subject, string Body)> Parse(string script)
        => Row().Matches(script)
            .Select(m => (Text(m.Groups["code"].Value), Text(m.Groups["name"].Value), Text(m.Groups["trigger"].Value),
                (ENotificationChannel)byte.Parse(m.Groups["channel"].Value, System.Globalization.CultureInfo.InvariantCulture),
                m.Groups["subject"].Success ? Text(m.Groups["subject"].Value) : null, Text(m.Groups["body"].Value)))
            .ToList();

    private static string Text(string literal) => literal.Replace("''", "'");

    [GeneratedRegex(@"\(\d+, N'(?<code>(?:[^']|'')*)', N'(?<name>(?:[^']|'')*)', N'(?<trigger>(?:[^']|'')*)', (?<channel>\d), (?:NULL|N'(?<subject>(?:[^']|'')*)'),\s*N'(?<body>(?:[^']|'')*)'\)")]
    private static partial Regex Row();

    [GeneratedRegex(@"/\*[\s\S]*?\*/|--[^\n]*")]
    private static partial Regex Comments();
}
