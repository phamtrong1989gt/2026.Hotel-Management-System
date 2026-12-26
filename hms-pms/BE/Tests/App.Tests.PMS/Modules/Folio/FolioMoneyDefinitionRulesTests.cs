using System.Text;
using System.Text.RegularExpressions;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Gate kiến trúc «tiền của bill chỉ có MỘT định nghĩa» (A-232, F-08-03 R-08-03-13, review K1-2): mã của module Folio ở <c>Application/</c> (tệp tên chứa «Folio», NGOÀI <c>FolioRules.Money.cs</c> — nơi định nghĩa; các tệp <c>FolioRules*</c> khác vẫn bị quét) KHÔNG được tự cộng tiền có lọc
/// <c>PaymentKind</c> — mọi con số «tiền DV · tiền thật đã thu ròng · công nợ · số dư · trần hoàn» đi qua <c>FolioRules.MoneyOf</c>. Cấm: <c>.Where(… PaymentKind …).Sum(</c>, <c>Sum(… PaymentKind …)</c>, và <c>biến.Sum(</c> khi biến vừa
/// được gán từ <c>.Where(… PaymentKind …)</c>. Có DANH SÁCH CHO PHÉP kèm lý do cho chỗ lọc không để cộng «Đã thu» (bảng tách theo từng loại để hiển thị…). Bộ quét tự kiểm trên mã mẫu (xem các ca <c>BoQuet_*</c>) nên đột biến (thêm một chỗ cộng)
/// làm gate ĐỎ. Giới hạn đã biết: chỉ nhìn một tệp, một chuỗi gọi hoặc một biến cục bộ; không theo dấu qua tham số hàm.
/// </summary>
public sealed class FolioMoneyDefinitionRulesTests
{
    /// <summary>Chỗ được phép lọc <c>PaymentKind</c> rồi cộng (tệp, đoạn mã nhận diện, LÝ DO). Thêm chỗ mới phải có lý do được dev duyệt.</summary>
    private static readonly (string File, string Snippet, string Reason)[] Allowed =
    [
        ("FolioTransactionView.cs", "(x.PaymentKind ?? 0) == k",
            "Bảng tách tiền theo TỪNG loại PaymentKind 0..3 để hiển thị (ByKind của MOD-06 B3/B4, số dương theo loại); KHÔNG phải số «Đã thu» — số Đã thu (PaidNet) của cùng hàm lấy từ FolioRules.MoneyOf."),
    ];

    /// <summary>Tệp DUY NHẤT được định nghĩa tiền (loại trừ khỏi quét). Mọi tệp <c>FolioRules*</c> khác (Dot2, Dot3…) cũng bị quét; chỗ hợp lệ phải có trong <see cref="Allowed"/> kèm lý do.</summary>
    private const string MoneyDefinitionFile = "FolioRules.Money.cs";

    private static string ApplicationDir => Path.Combine(RepoPaths.Modules, "App.Modules.PMS", "Application");

    private static IEnumerable<string> FolioFiles()
        => Directory.GetFiles(ApplicationDir, "*Folio*.cs", SearchOption.AllDirectories)
            .Where(x => !string.Equals(Path.GetFileName(x), MoneyDefinitionFile, StringComparison.Ordinal))
            .OrderBy(x => x, StringComparer.Ordinal);

    [Fact]
    public void MaNguonFolio_KhongTuCongTienLocPaymentKind_NgoaiFolioRules()
    {
        var files = FolioFiles().ToList();
        files.Count.Should().BeGreaterThan(60, "đường dẫn quét phải trúng thư mục Application của module PMS (không quét rỗng)");
        File.ReadAllText(Path.Combine(ApplicationDir, "FolioRules.Money.cs")).Should().Contain("MoneyOf(", "hàm tiền DUY NHẤT nằm ở FolioRules.Money.cs");

        var violations = new List<string>();
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            foreach (var found in FindViolations(File.ReadAllText(file)))
            {
                if (Allowed.Any(a => a.File == name && found.Contains(a.Snippet, StringComparison.Ordinal)))
                    continue;
                violations.Add($"{name}: {found}");
            }
        }

        violations.Should().BeEmpty("mọi cách cộng tiền theo loại thanh toán phải gọi FolioRules.MoneyOf (A-232); chỗ không phải tiền «Đã thu» thì thêm vào danh sách cho phép kèm lý do");
    }

    [Fact]
    public void DanhSachChoPhep_MoiMucConKhopMaThatVaCoLyDo()
    {
        foreach (var (file, snippet, reason) in Allowed)
        {
            reason.Length.Should().BeGreaterThan(30, "mỗi chỗ cho phép phải có lý do");
            var path = FolioFiles().SingleOrDefault(x => Path.GetFileName(x) == file);
            path.Should().NotBeNull($"{file} phải còn trong phạm vi quét");
            FindViolations(File.ReadAllText(path!)).Should().Contain(x => x.Contains(snippet, StringComparison.Ordinal), $"mục cho phép «{snippet}» của {file} phải còn khớp mã thật (xoá mục thừa)");
        }
    }

    // ───────────── Bộ quét tự kiểm trên mã mẫu (đột biến ở mức quét) ─────────────

    [Theory]
    [InlineData("var x = rows.Where(r => r.Nature == 1 && r.PaymentKind == 3).Sum(r => r.Total);")]
    [InlineData("var x = rows.Where(r => r.PaymentKind is 0 or 1).Sum(r => r.Total);")]
    [InlineData("var x = rows.Sum(r => r.PaymentKind == 2 ? r.Total : 0m);")]
    [InlineData("var x = rows\n    .Where(r => r.Nature == 1)\n    .Where(r => r.PaymentKind == KindRefund)\n    .Select(r => r.Total).Sum();")]
    [InlineData("var debt = rows.Where(r => r.PaymentKind == KindReceivable).ToList();\nvar x = debt.Sum(r => r.Total);")]
    [InlineData("var x = g.Where(r => r.Nature == 1 && r.PaymentKind == 1).Sum(r => r.Total);")]
    public void BoQuet_BatDuocCachCongTienLocPaymentKind(string code)
        => FindViolations("class C { void M() { " + code + " } }").Should().NotBeEmpty();

    [Theory]
    [InlineData("var x = rows.Sum(r => r.Total);")]
    [InlineData("var x = rows.Where(r => r.Nature == 0).Sum(r => r.Total);")]
    [InlineData("var x = FolioRules.MoneyOf(rows.Select(r => (r.Nature, r.PaymentKind, r.Total))).CashNet;")]
    [InlineData("var x = rows.Any(r => r.Nature == 1 && r.PaymentKind == 1);")]
    [InlineData("// var x = rows.Where(r => r.PaymentKind == 3).Sum(r => r.Total);")]
    [InlineData("var s = \"rows.Where(r => r.PaymentKind == 3).Sum(r => r.Total)\";")]
    [InlineData("/* rows.Where(r => r.PaymentKind == 3).Sum(r => r.Total) */ var x = 1;")]
    [InlineData("var money = FolioRules.MoneyOf(rows.Where(r => r.PaymentKind == 3).Select(r => (r.Nature, r.PaymentKind, r.Total)));\nvar y = money.Receivable + rows.Sum(r => r.Total);")]
    public void BoQuet_KhongBatNhamMaHopLe(string code)
        => FindViolations("class C { void M() { " + code + " } }").Should().BeEmpty();

    /// <summary>
    /// Hàm làm gì: tìm mọi biểu thức cộng (<c>.Sum(</c>) có <c>PaymentKind</c> / hằng loại ở chuỗi nhận, ở đối số, hoặc ở biến vừa gán từ <c>.Where(… PaymentKind …)</c> (không qua <c>MoneyOf</c>).
    /// Tham số: <paramref name="source"/> — mã nguồn một tệp. Trả về: đoạn mã vi phạm (chuỗi nhận + đối số, gọn khoảng trắng). Tác dụng phụ: không.
    /// </summary>
    internal static List<string> FindViolations(string source)
    {
        var text = StripNoise(source);
        var kind = new Regex(@"PaymentKind|\bKind(?:Payment|Deposit|Refund|Receivable)\b", RegexOptions.CultureInvariant);

        // Biến «nhiễm»: gán từ .Where(… loại …) mà không đi qua MoneyOf.
        var tainted = new HashSet<string>(StringComparer.Ordinal);
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(text, @"\b([A-Za-z_]\w*)\s*(?<![=!<>])=(?![=>])\s*([^;{}]+);", RegexOptions.CultureInvariant))
        {
            var rhs = m.Groups[2].Value;
            if (rhs.Contains(".Where(", StringComparison.Ordinal) && kind.IsMatch(rhs) && !rhs.Contains("MoneyOf(", StringComparison.Ordinal))
                tainted.Add(m.Groups[1].Value);
        }

        var result = new List<string>();
        foreach (System.Text.RegularExpressions.Match sum in Regex.Matches(text, @"\.\s*Sum\s*\(", RegexOptions.CultureInvariant))
        {
            var dot = sum.Index;
            var receiverStart = ReceiverStart(text, dot);
            var receiver = text[receiverStart..dot];
            var open = sum.Index + sum.Length - 1;
            var close = MatchRight(text, open);
            var argument = close > open ? text[(open + 1)..close] : string.Empty;
            var firstName = Regex.Match(receiver.TrimStart(), @"^[A-Za-z_]\w*").Value;
            var bad = kind.IsMatch(receiver) || kind.IsMatch(argument) || (firstName.Length > 0 && tainted.Contains(firstName));
            if (bad)
                result.Add(Regex.Replace(receiver + ".Sum(" + argument + ")", @"\s+", " ").Trim());
        }

        return result;
    }

    /// <summary>Bỏ chú thích (<c>//</c>, <c>/* */</c>) và nội dung chuỗi / ký tự (giữ cặp nháy) để quét không bắt nhầm chữ.</summary>
    private static string StripNoise(string source)
    {
        var sb = new StringBuilder(source.Length);
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];
            if (c == '/' && i + 1 < source.Length && source[i + 1] == '/')
            {
                while (i < source.Length && source[i] != '\n')
                    i++;
                sb.Append('\n');
            }
            else if (c == '/' && i + 1 < source.Length && source[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/'))
                    i++;
                i++;
                sb.Append(' ');
            }
            else if (c == '"' || c == '\'')
            {
                var quote = c;
                sb.Append(quote);
                i++;
                while (i < source.Length && source[i] != quote)
                {
                    if (source[i] == '\\')
                        i++;
                    i++;
                }

                sb.Append(quote);
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>Vị trí đóng ngoặc tương ứng với ngoặc mở ở <paramref name="open"/>; -1 nếu không thấy.</summary>
    private static int MatchRight(string text, int open)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ')' && --depth == 0) return i;
        }

        return -1;
    }

    /// <summary>Đi ngược từ dấu chấm của <c>.Sum(</c> qua chuỗi gọi <c>a.b(…).c(…)</c> tới đầu biểu thức nhận.</summary>
    private static int ReceiverStart(string text, int dot)
    {
        var pos = dot - 1;
        while (true)
        {
            while (pos >= 0 && char.IsWhiteSpace(text[pos])) pos--;
            if (pos < 0) return 0;
            if (text[pos] == ')' || text[pos] == ']')
            {
                var close = text[pos];
                var open = close == ')' ? '(' : '[';
                var depth = 0;
                for (; pos >= 0; pos--)
                {
                    if (text[pos] == close) depth++;
                    else if (text[pos] == open && --depth == 0) break;
                }

                pos--;
                while (pos >= 0 && char.IsWhiteSpace(text[pos])) pos--;
            }

            if (pos >= 0 && (char.IsLetterOrDigit(text[pos]) || text[pos] == '_'))
            {
                while (pos >= 0 && (char.IsLetterOrDigit(text[pos]) || text[pos] == '_')) pos--;
                var look = pos;
                while (look >= 0 && char.IsWhiteSpace(text[look])) look--;
                if (look >= 0 && text[look] == '.')
                {
                    pos = look - 1;
                    continue;
                }

                return pos + 1;
            }

            return pos + 1;
        }
    }
}
