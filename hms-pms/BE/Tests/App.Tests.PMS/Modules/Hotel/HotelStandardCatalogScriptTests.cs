using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// ĐỐI CHIẾU danh mục mã <see cref="HotelStandardCatalog"/> (nguồn dữ liệu MỘT chỗ ở mã — A-107) với CHÍNH các script nạp cho khách sạn đang có: cùng mã / tên / giá trị, cùng thứ tự. Đọc tệp thật (script + <c>doc/</c> chỉ đọc); không chạy SQL.
/// Kẻ phá = đổi MỘT chữ ở một bên (script hoặc danh mục) thì test đỏ — chứng minh bằng đột biến trên BẢN SAO chuỗi / bản sao dòng; bản thật nguyên vẹn.
/// </summary>
public sealed class HotelStandardCatalogScriptTests
{
    private const string SeedMod01 = "2026-11-22_seed-danh-muc-khach-san.sql";
    private const string SeedStandard = "2026-11-29_seed-bo-chuan-khach-san.sql";
    private const string SeedTemplates = "2026-11-29_seed-mau-thong-bao-theo-khach-san.sql";
    private const string SeedRules = "2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql";

    private static string Sql(string name) => File.ReadAllText(Path.Combine(RepoPaths.Sql, name)).Replace("\r\n", "\n");

    private static string NoComments(string sql) => Regex.Replace(sql, @"/\*[\s\S]*?\*/|--[^\n]*", string.Empty);

    private static string Cell(string literal) => literal.Replace("''", "'");

    private static string Opt(string? value) => value ?? "∅";

    private static string SqlOpt(string literal) => literal == "NULL" ? "∅" : Cell(literal[2..^1]);   // N'…' → …  (KHÔNG dùng Trim('N'): ăn mất chữ N đầu nội dung như «Nhân viên», «Người»)

    private static string Time(TimeOnly? value) => value is { } time ? time.ToString("HH:mm", CultureInfo.InvariantCulture) : "∅";

    private static string Bit(bool value) => value ? "1" : "0";

    // ═══ phía DANH MỤC MÃ ════════════════════════════════════════════════════════════════════════════════════════

    private static Dictionary<string, List<string>> CatalogRows() => new()
    {
        ["GuestClass"] = HotelStandardCatalog.GuestClasses.Select(x => $"{x.Code}|{x.Name}|{Opt(x.Note)}|{Bit(x.IsHighlighted)}").ToList(),
        ["Unit"] = HotelStandardCatalog.Units.Select(x => $"{x.Code}|{x.Name}").ToList(),
        ["BookingStatus"] = HotelStandardCatalog.BookingSources.Select(x => $"{x.Code}|{x.Name}").ToList(),
        ["Payment"] = HotelStandardCatalog.PaymentMethods.Select(x => $"{x.Code}|{x.Name}").ToList(),
        ["ComplaintCategory"] = HotelStandardCatalog.ComplaintCategories.Select(x => $"{x.Code}|{x.Name}").ToList(),
        ["AdvancedNote"] = HotelStandardCatalog.AdvancedNotes.Select(x => $"{x.Code}|{x.Name}|{(byte)x.Type}").ToList(),
        ["Warehouse"] = HotelStandardCatalog.ExtraWarehouses.Select(x => $"{x.Code}|{x.Name}").ToList(),
        ["Tax"] = HotelStandardCatalog.ExtraTaxPercentages.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToList(),
        ["Zone"] = [$"{HotelStandardCatalog.HotelZone.Code}|{HotelStandardCatalog.HotelZone.Name}|0"],
        ["Floor"] = Enumerable.Range(1, HotelStandardCatalog.FloorCount).Select(n => $"{HotelStandardCatalog.FloorCode(n)}|{HotelStandardCatalog.FloorName(n)}|{n}").ToList(),
        ["RoomType"] = HotelStandardCatalog.RoomTypes.Select(x => $"{x.Code}|{x.Name}|{x.GuestNumber}|{x.Order}").ToList(),
        ["ServiceType"] = HotelStandardCatalog.ServiceTypes.Select(x => $"{x.Code}|{x.Name}|{(byte)x.Nature}|{Bit(x.RequireRoom)}|{(x.PaymentKind is { } k ? ((byte)k).ToString(CultureInfo.InvariantCulture) : "∅")}").ToList(),
        ["Service"] = HotelStandardCatalog.Services.Select(x =>
            $"{x.Code}|{x.Name}|{x.TypeCode}|{Opt(x.UnitName)}|{x.TaxRate.ToString(CultureInfo.InvariantCulture)}|{x.ServiceCharge.ToString(CultureInfo.InvariantCulture)}|{Bit(x.IsNet)}|{Bit(x.IsAllowEditPrice)}|{Bit(x.IsDiscountTrans)}|{Bit(x.IsCash)}|{Bit(x.RequirePaymentRef)}|{(byte)x.BillType}|{Opt(x.WarehouseCode)}").ToList(),
        ["Binding"] = HotelStandardCatalog.Bindings.Select(x => $"{x.BindingCode}|{x.ServiceCode}").ToList(),
        ["Shift"] = HotelStandardCatalog.Shifts.Select(x => $"{x.Name}|{Time(x.StartTime)}|{Time(x.EndTime)}|{x.Order}").ToList(),
        ["PartnerGroup"] = HotelStandardCatalog.PartnerGroups.Select(x => $"{x.Code}|{x.Name}|{Bit(x.IsOta)}").ToList(),
        ["Partner"] = [$"{HotelStandardCatalog.DefaultPartner.Code}|{HotelStandardCatalog.DefaultPartner.Name}|{HotelStandardCatalog.DefaultPartnerGroupCode}|1"],
        ["Template"] = HotelStandardCatalog.NotificationTemplates.Select(x => $"{x.Code}|{x.Name}|{x.TriggerCode}|{(byte)x.Channel}|{Opt(x.Subject)}|{x.Body}").ToList(),
        ["Rule"] = HotelStandardCatalog.NotificationRules.Select(x => $"{x.TemplateCode}|{x.TriggerCode}|{(byte)x.Channel}|{(x.LeadOffset is { } l ? l.ToString(CultureInfo.InvariantCulture) : "∅")}|{Time(x.SendAtTime)}|{Bit(x.IsActive)}").ToList(),
    };

    // ═══ phía SCRIPT (và SRS) ════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Mọi nhóm dòng đọc từ các script (và bảng khởi tạo của SRS cho MOD-01 / mẫu thông báo), cùng khoá với <see cref="CatalogRows"/>.</summary>
    private static Dictionary<string, List<string>> ScriptRows(string mod01, string standard, string templates, string rules, string doc01, string doc14)
    {
        var result = new Dictionary<string, List<string>>();

        // MOD-01 = dòng khởi tạo của SRS (06_tich-hop.md) + dòng của script 2026-11-22, theo thứ tự nạp.
        foreach (var table in new[] { "GuestClass", "Unit", "BookingStatus", "Payment", "ComplaintCategory", "AdvancedNote" })
            result[table] = [];
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(doc01, @"^\| (?:Đơn vị tính|Hình thức thanh toán|Nguồn đặt phòng|Hạng khách) \| `(?<t>Unit|Payment|BookingStatus|GuestClass)` \| \d+ \| `(?<c>[A-Z_]+)` \| (?<n>[^|]+?) \| (?<x>[^|]*?) \|$", RegexOptions.Multiline))
        {
            var table = m.Groups["t"].Value;
            result[table].Add(table == "GuestClass"
                ? $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|∅|{(m.Groups["x"].Value.Contains("`IsHighlighted` true", StringComparison.Ordinal) ? "1" : "0")}"
                : $"{m.Groups["c"].Value}|{m.Groups["n"].Value}");
        }
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(NoComments(mod01), @"\(N'(?<t>GuestClass|Unit|BookingStatus|Payment|ComplaintCategory|AdvancedNote)',\s*N'(?<c>[^']*)',\s*N'(?<n>[^']*)',\s*(?<note>NULL|N'(?:[^']|'')*'),\s*(?<f>NULL|\d)\)"))
        {
            var table = m.Groups["t"].Value;
            result[table].Add(table switch
            {
                "GuestClass" => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{SqlOpt(m.Groups["note"].Value)}|{m.Groups["f"].Value}",
                "AdvancedNote" => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["f"].Value}",
                _ => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}",
            });
        }

        // Bộ chuẩn A-106 theo từng khối đánh số của script.
        string Block(int number)
        {
            // dấu khối nằm trong chú thích (--) nên cắt theo chữ thô rồi mới bỏ chú thích
            var start = standard.IndexOf($"═══════════════ {number}. ", StringComparison.Ordinal);
            start.Should().BeGreaterThan(-1, $"script bộ chuẩn phải có khối {number}");
            var next = standard.IndexOf("═══════════════ ", start + 20, StringComparison.Ordinal);
            return NoComments(next < 0 ? standard[start..] : standard[start..next]);
        }

        result["Warehouse"] = Regex.Matches(Block(1), @"\(N'(?<c>[A-Z_]+)', N'(?<n>[^']+)'\)").Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}").ToList();
        result["Tax"] = Regex.Matches(Block(2), @"CAST\((?<p>\d+) AS decimal\(5,3\)\)").Select(m => m.Groups["p"].Value).ToList();

        var zone = Block(3);
        result["Zone"] = Regex.Matches(zone, @"N'(?<c>KHOI_KHACH_SAN)', N'(?<n>[^']+)', (?<t>\d), 1, @Now").Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["t"].Value}").ToList();
        var floor = Regex.Match(zone, @"N'(?<cp>[^']+)' \+ CAST\(f\.N AS nvarchar\(3\)\), N'(?<np>[^']+)' \+ CAST\(f\.N AS nvarchar\(3\)\), f\.N,");
        var numbers = Regex.Matches(Regex.Match(zone, @"CROSS JOIN \(VALUES (?<v>(?:\(\d+\)(?:, )?)+)\) f \(N\)").Groups["v"].Value, @"\((?<n>\d+)\)").Select(m => int.Parse(m.Groups["n"].Value, CultureInfo.InvariantCulture)).ToList();
        result["Floor"] = numbers.Select(n => $"{floor.Groups["cp"].Value}{n}|{floor.Groups["np"].Value}{n}|{n}").ToList();

        result["RoomType"] = Regex.Matches(Block(4), @"\(N'(?<c>[A-Z_]+)', N'(?<n>[^']+)', (?<g>\d), (?<o>\d)\)").Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["g"].Value}|{m.Groups["o"].Value}").ToList();
        result["ServiceType"] = Regex.Matches(Block(5), @"\(N'(?<c>[A-Z_]+)',\s*N'(?<n>[^']*)',\s*(?<nat>[01]),\s*(?<req>[01]),\s*(?:CAST\()?(?<k>NULL|\d)(?: AS tinyint\))?\)")
            .Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["nat"].Value}|{m.Groups["req"].Value}|{(m.Groups["k"].Value == "NULL" ? "∅" : m.Groups["k"].Value)}").ToList();
        result["Service"] = Regex.Matches(Block(6), @"\(N'(?<c>[A-Z_]+)',\s*N'(?<n>[^']*)',\s*N'(?<t>[A-Z_]+)',\s*(?<u>NULL|N'[^']*'),\s*(?<tax>\d+),\s*(?<svc>\d+),\s*(?<net>[01]),\s*(?<edit>[01]),\s*(?<disc>[01]),\s*(?<cash>[01]),\s*(?<ref>[01]),\s*(?<bill>[01]),\s*(?<wh>NULL|N'[^']*')\)")
            .Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["t"].Value}|{SqlOpt(m.Groups["u"].Value)}|{m.Groups["tax"].Value}|{m.Groups["svc"].Value}|{m.Groups["net"].Value}|{m.Groups["edit"].Value}|{m.Groups["disc"].Value}|{m.Groups["cash"].Value}|{m.Groups["ref"].Value}|{m.Groups["bill"].Value}|{SqlOpt(m.Groups["wh"].Value)}").ToList();
        result["Binding"] = Regex.Matches(Block(7), @"\('(?<b>[A-Z_]+)', N'(?<s>[A-Z_]+)'\)").Select(m => $"{m.Groups["b"].Value}|{m.Groups["s"].Value}").ToList();
        result["Shift"] = Regex.Matches(Block(8), @"\(N'(?<n>[^']+)',\s*CAST\('(?<s>\d\d:\d\d)' AS time\(0\)\),\s*CAST\('(?<e>\d\d:\d\d)' AS time\(0\)\),\s*(?<o>\d)\)").Select(m => $"{m.Groups["n"].Value}|{m.Groups["s"].Value}|{m.Groups["e"].Value}|{m.Groups["o"].Value}").ToList();
        var partners = Block(9);
        result["PartnerGroup"] = Regex.Matches(partners, @"\(N'(?<c>[A-Z_]+)', N'(?<n>[^']+)', (?<o>[01])\)").Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["o"].Value}").ToList();
        result["Partner"] = Regex.Matches(partners, @"SELECT h\.HotelId, pg\.Id, N'(?<c>[^']+)', N'(?<n>[^']+)', (?<d>1), 1, @Now[\s\S]*?pg\.Code = N'(?<g>[^']+)'").Select(m => $"{m.Groups["c"].Value}|{m.Groups["n"].Value}|{m.Groups["g"].Value}|{m.Groups["d"].Value}").ToList();

        // Thông báo: 17 mẫu (script) và 17 quy tắc (script).
        result["Template"] = Regex.Matches(NoComments(templates), @"\(\d+, N'(?<code>(?:[^']|'')*)', N'(?<name>(?:[^']|'')*)', N'(?<trigger>(?:[^']|'')*)', (?<channel>\d), (?<subject>NULL|N'(?:[^']|'')*'),\s*N'(?<body>(?:[^']|'')*)'\)")
            .Select(m => $"{Cell(m.Groups["code"].Value)}|{Cell(m.Groups["name"].Value)}|{Cell(m.Groups["trigger"].Value)}|{m.Groups["channel"].Value}|{SqlOpt(m.Groups["subject"].Value)}|{Cell(m.Groups["body"].Value)}").ToList();
        result["Rule"] = Regex.Matches(NoComments(rules), @"\(\s*\d+,\s*N'(?<code>[^']*)',\s*N'(?<trigger>[^']*)',\s*(?<channel>\d),\s*(?<lead>NULL|\d+),\s*(?<send>NULL|'[^']*'),\s*(?<active>[01])\)")
            .Select(m => $"{m.Groups["code"].Value}|{m.Groups["trigger"].Value}|{m.Groups["channel"].Value}|{(m.Groups["lead"].Value == "NULL" ? "∅" : m.Groups["lead"].Value)}|{(m.Groups["send"].Value == "NULL" ? "∅" : m.Groups["send"].Value.Trim('\''))}|{m.Groups["active"].Value}").ToList();

        // Bảng khởi tạo của SRS MOD-14 (nguyên văn): | `Code` | Name | `Trigger` | Kênh (n) | Subject | Body | Quy tắc mặc định |
        var table14 = doc14.Split('\n').Where(line => line.StartsWith("| `TPL_", StringComparison.Ordinal)).Select(line => line.Split('|').Skip(1).Select(c => c.Trim()).ToArray()).ToList();
        result["TemplateDoc"] = table14.Select(c => $"{c[0].Trim('`')}|{c[1]}|{c[2].Trim('`')}|{Regex.Match(c[3], @"\((\d)\)").Groups[1].Value}|{(c[4] == "-" ? "∅" : c[4])}|{c[5]}").ToList();
        result["RuleDoc"] = table14.Select(c =>
        {
            var lead = Regex.Match(c[6], @"`LeadOffset` (\d+) (?:ngày|phút)");
            var send = Regex.Match(c[6], @"`SendAtTime` (\d\d:\d\d)");
            return $"{c[0].Trim('`')}|{c[2].Trim('`')}|{Regex.Match(c[3], @"\((\d)\)").Groups[1].Value}|{(lead.Success ? lead.Groups[1].Value : "∅")}|{(send.Success ? send.Groups[1].Value : "∅")}|{Bit(c[6].StartsWith("Hoạt động", StringComparison.Ordinal))}";
        }).ToList();
        return result;
    }

    private static string Doc01 => File.ReadAllText(Path.Combine(RepoPaths.Software, "doc", "modules", "MOD-01_danh-muc-dung-chung", "06_tich-hop.md")).Replace("\r\n", "\n");

    private static string Doc14 => File.ReadAllText(Path.Combine(RepoPaths.Software, "doc", "modules", "MOD-14_thong-bao-tu-dong", "05_du-lieu.md")).Replace("\r\n", "\n");

    private static Dictionary<string, List<string>> RealScriptRows() => ScriptRows(Sql(SeedMod01), Sql(SeedStandard), Sql(SeedTemplates), Sql(SeedRules), Doc01, Doc14);

    /// <summary>Hàm làm gì: so danh mục mã với phía script, từng nhóm; mỗi chênh lệch một dòng mô tả. Trả về: danh sách chênh lệch (rỗng = khớp).</summary>
    private static List<string> Differences(Dictionary<string, List<string>> catalog, Dictionary<string, List<string>> script)
    {
        var problems = new List<string>();
        foreach (var (group, rows) in catalog)
        {
            if (!script.TryGetValue(group, out var other)) { problems.Add($"{group}: script không có nhóm này"); continue; }
            problems.AddRange(rows.Except(other).Select(x => $"{group}: mã có mà script thiếu / khác: {x}"));
            problems.AddRange(other.Except(rows).Select(x => $"{group}: script có mà mã thiếu / khác: {x}"));
            if (rows.Count != other.Count) problems.Add($"{group}: số dòng mã {rows.Count} ≠ script {other.Count}");
            else if (!rows.SequenceEqual(other)) problems.Add($"{group}: thứ tự nạp khác nhau");
        }
        // nguyên văn SRS MOD-14: mẫu và quy tắc của script PHẢI bằng bảng khởi tạo của SRS
        problems.AddRange(script["TemplateDoc"].Except(script["Template"]).Select(x => $"SRS có mà script mẫu thiếu / khác: {x}"));
        problems.AddRange(script["Template"].Except(script["TemplateDoc"]).Select(x => $"script mẫu khác SRS: {x}"));
        problems.AddRange(script["RuleDoc"].Except(script["Rule"]).Select(x => $"SRS có mà script quy tắc thiếu / khác: {x}"));
        problems.AddRange(script["Rule"].Except(script["RuleDoc"]).Select(x => $"script quy tắc khác SRS: {x}"));
        return problems;
    }

    // ═══ TEST ════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Số dòng từng nhóm đúng như đã chốt: MOD-01 8 / 19 / 14 / 15 / 12 / 8 (hiện có trên dev), bộ chuẩn A-106, 17 mẫu + 17 quy tắc (11 hoạt động).</summary>
    [Fact]
    public void SoDong_DungVoiDaChot_VaCacNhomKhongRong()
    {
        var rows = CatalogRows();

        new[] { "GuestClass", "Unit", "BookingStatus", "AdvancedNote", "ComplaintCategory", "Payment", "Warehouse", "Tax", "Zone", "Floor", "RoomType", "ServiceType", "Service", "Binding", "Shift", "PartnerGroup", "Partner", "Template", "Rule" }
            .Select(k => rows[k].Count).Should().Equal(8, 19, 14, 15, 12, 8, 2, 2, 1, 5, 5, 10, 23, 6, 3, 4, 1, 17, 17);
        HotelStandardCatalog.NotificationRules.Count(x => x.IsActive).Should().Be(11);
    }

    /// <summary>MỌI nhóm của danh mục mã = nhóm đọc từ script (+ SRS): cùng mã / tên / giá trị / thứ tự. Kẻ phá: sửa MỘT chữ ở bên nào cũng làm test đỏ (xem hai ca đột biến dưới).</summary>
    [Fact]
    public void DanhMucMa_KhopTungChuVoiCacScriptNap_VaVoiSrsMod14()
    {
        var script = RealScriptRows();

        script.Values.Should().OnlyContain(rows => rows.Count > 0, "mỗi nhóm đọc được ít nhất một dòng (regex không «xanh vì rỗng»)");
        Differences(CatalogRows(), script).Should().BeEmpty();
    }

    /// <summary>Đột biến trên BẢN SAO chuỗi script (hoặc SRS): đổi MỘT chữ / số ở từng khối thì phép đối chiếu bắt được. Mỗi ca phải trúng chữ thật của nguồn.</summary>
    [Theory]
    [InlineData(SeedMod01, "N'Khách quen'", "N'Khách thân'")]
    [InlineData(SeedMod01, "N'GIA_CA',     N'Giá cả'", "N'GIA_CA',     N'Giá rẻ'")]
    [InlineData(SeedMod01, "N'KHONG_HUT_THUOC', N'Không hút thuốc',                   NULL, 0", "N'KHONG_HUT_THUOC', N'Không hút thuốc',                   NULL, 1")]
    [InlineData(SeedStandard, "(N'KHO_MINIBAR', N'Kho minibar')", "(N'KHO_MINIBAR', N'Kho mini bar')")]
    [InlineData(SeedStandard, "(CAST(5 AS decimal(5,3)))", "(CAST(6 AS decimal(5,3)))")]
    [InlineData(SeedStandard, "(1), (2), (3), (4), (5)) f (N)", "(1), (2), (3), (4)) f (N)")]
    [InlineData(SeedStandard, "(N'FAMILY', N'Family', 4, 4)", "(N'FAMILY', N'Family', 5, 4)")]
    [InlineData(SeedStandard, "N'Hoàn tiền',             1, 0, 2", "N'Hoàn tiền',             1, 0, 3")]
    [InlineData(SeedStandard, "N'Giặt ủi',                 N'TIEN_ICH',   N'Kg',     8,", "N'Giặt ủi',                 N'TIEN_ICH',   N'Kg',     10,")]
    [InlineData(SeedStandard, "(N'TT_TIEN_MAT',       N'Thanh toán tiền mặt',     N'THANH_TOAN', NULL,      0, 0, 0, 0, 0, 1,", "(N'TT_TIEN_MAT',       N'Thanh toán tiền mặt',     N'THANH_TOAN', NULL,      0, 0, 0, 0, 0, 0,")]
    [InlineData(SeedStandard, "('CANCEL_FEE', N'PHI_HUY_PHONG')", "('CANCEL_FEE', N'DEN_BU')")]
    [InlineData(SeedStandard, "CAST('22:00' AS time(0)), CAST('06:00' AS time(0)), 3", "CAST('22:00' AS time(0)), CAST('07:00' AS time(0)), 3")]
    [InlineData(SeedStandard, "N'OTA (Booking, Agoda, Traveloka…)', 1", "N'OTA (Booking, Agoda, Traveloka…)', 0")]
    [InlineData(SeedStandard, "N'KHACH_LE', N'Khách lẻ', 1, 1, @Now", "N'KHACH_LE', N'Khách lẻ', 0, 1, @Now")]
    [InlineData(SeedTemplates, "hẹn gặp lại", "hẹn sớm gặp lại")]
    [InlineData(SeedTemplates, "N'EV-12', 0,", "N'EV-12', 1,")]
    [InlineData(SeedRules, "N'CHECKIN_REMINDER',   0, 1,    '09:00', 1", "N'CHECKIN_REMINDER',   0, 2,    '09:00', 1")]
    [InlineData(SeedRules, "N'EV-14',              2, NULL, NULL,    1", "N'EV-14',              2, NULL, NULL,    0")]
    public void DotBienScript_BiBat(string scriptName, string find, string replace)
    {
        var mod01 = Sql(SeedMod01);
        var standard = Sql(SeedStandard);
        var templates = Sql(SeedTemplates);
        var rules = Sql(SeedRules);
        var sources = new Dictionary<string, string> { [SeedMod01] = mod01, [SeedStandard] = standard, [SeedTemplates] = templates, [SeedRules] = rules };
        sources[scriptName].Should().Contain(find, "đột biến phải trúng chữ thật của script");
        sources[scriptName] = sources[scriptName].Replace(find, replace);

        var mutated = ScriptRows(sources[SeedMod01], sources[SeedStandard], sources[SeedTemplates], sources[SeedRules], Doc01, Doc14);

        Differences(CatalogRows(), mutated).Should().NotBeEmpty($"đổi «{find.Trim()}» trong {scriptName} phải làm phép đối chiếu đỏ");
    }

    /// <summary>Đột biến phía SRS: đổi một chữ ở bảng khởi tạo MOD-01 / MOD-14 (bản sao chuỗi) thì phép đối chiếu bắt được.</summary>
    [Theory]
    [InlineData("| Đơn vị tính | `Unit` | 4 | `DEM` | Đêm | - |", "| Đơn vị tính | `Unit` | 4 | `DEM` | Đêm đủ | - |", true)]
    [InlineData("| Hạng khách | `GuestClass` | 3 | `VVIP` | VVIP | `IsHighlighted` true |", "| Hạng khách | `GuestClass` | 3 | `VVIP` | VVIP | `IsHighlighted` false |", true)]
    [InlineData("Chúc mừng sinh nhật", "Chúc mừng sinh nhật bạn", false)]
    public void DotBienSrs_BiBat(string find, string replace, bool isMod01)
    {
        var doc01 = Doc01;
        var doc14 = Doc14;
        (isMod01 ? doc01 : doc14).Should().Contain(find, "đột biến phải trúng chữ thật của SRS");
        if (isMod01) doc01 = doc01.Replace(find, replace);
        else doc14 = doc14.Replace(find, replace);

        var mutated = ScriptRows(Sql(SeedMod01), Sql(SeedStandard), Sql(SeedTemplates), Sql(SeedRules), doc01, doc14);

        Differences(CatalogRows(), mutated).Should().NotBeEmpty();
    }

    /// <summary>Đột biến phía DANH MỤC MÃ (bản sao dòng): đổi MỘT chữ / bỏ MỘT dòng ở từng nhóm thì phép đối chiếu bắt được — bộ so sánh không chỉ đúng một chiều.</summary>
    [Fact]
    public void DotBienDanhMucMa_BiBat()
    {
        var script = RealScriptRows();
        foreach (var group in CatalogRows().Keys)
        {
            var changed = CatalogRows();
            changed[group][0] += "x";
            Differences(changed, script).Should().NotBeEmpty($"đổi một chữ ở dòng đầu nhóm {group}");

            var dropped = CatalogRows();
            dropped[group].RemoveAt(dropped[group].Count - 1);
            Differences(dropped, script).Should().NotBeEmpty($"bỏ dòng cuối nhóm {group}");
        }
    }

    /// <summary>Bộ chuẩn KHÔNG nhắc phòng mẫu: danh mục mã không có nhóm phòng, và không dùng cờ <c>@NapPhongMau</c> — phòng mẫu chỉ ở script cho khách sạn dev (A-106 / A-107).</summary>
    [Fact]
    public void DanhMucMa_KhongCoPhongMau_KhongTimeSystem_KhongThietLapDeTrong()
    {
        var names = typeof(HotelStandardCatalog).GetMembers().Select(m => m.Name).ToList();

        names.Should().NotContain(n => n.Contains("Room", StringComparison.OrdinalIgnoreCase) && !n.StartsWith("RoomType", StringComparison.Ordinal), "không nạp phòng mẫu");
        names.Should().NotContain(n => n.Contains("Price", StringComparison.OrdinalIgnoreCase) || n.Contains("TimeSystem", StringComparison.OrdinalIgnoreCase) || n.Contains("Setting", StringComparison.OrdinalIgnoreCase));
    }
}
