using System.Text.RegularExpressions;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Canh chữ máy chủ trả ra (A-238, K1-10): chuỗi là CÂU (có dấu cách) trong module PMS — đi vào câu trả lời hoặc nhật ký thao tác — không mang mã quy tắc (MOD-n, NA-n, EV-n, GATE-n, ERR-),
/// Id / tên trường tiếng Anh, «phòng-đơn», «MAIN», số enum trần. Danh sách bỏ qua mỗi mục có lý do; mục không còn khớp mã thì test đỏ ⇒ danh sách chỉ được ngắn đi.
/// </summary>
public sealed partial class UserTextRulesTests
{
    /// <summary>Trần số mục bỏ qua: chỉ được HẠ.</summary>
    private const int MaxIgnored = 12;

    /// <summary>(Tệp, đoạn chữ trong chuỗi, lý do).</summary>
    private static readonly (string File, string Fragment, string Reason)[] Ignored =
    [
        ("ReservationBatchRules.cs", "Thứ tự phòng-đơn", "tên cột tệp nhập khách người dùng đã tải — đổi thì tệp cũ không nhập được"),
        ("ReservationGuestImportReader.cs", "Thứ tự phòng-đơn", "tiêu đề cột và câu hướng dẫn của tệp mẫu nhập khách (như trên)"),
        ("DeclarationRefresher.cs", "ERR-BUSY:", "mã trong lý do làm mới khai báo — chỉ đi vào log kỹ thuật"),
        ("NotificationCustomerAnonymizedHandler.cs", "EV-24 mang", "ngoại lệ của trình xử lý sự kiện nền, chỉ vào log kỹ thuật"),
        ("NotificationCustomerMergedHandler.cs", "EV-30 mang", "ngoại lệ của trình xử lý sự kiện nền, chỉ vào log kỹ thuật"),
        ("HotelDefaultsHotelCreatedHandler.cs", "EV-18 trỏ", "ngoại lệ của trình xử lý sự kiện nền, chỉ vào log kỹ thuật"),
        ("NightAuditHotelCreatedHandler.cs", "EV-18 trỏ", "ngoại lệ của trình xử lý sự kiện nền, chỉ vào log kỹ thuật"),
        ("RoomPlanBlockOverdueNightAuditCheck.cs", "NA-35:", "ngoại lệ chặn truy cập chéo khách sạn, người dùng không thấy"),
        ("NightAuditScanService.cs", "(M11-F06-RUN_SCAN)", "mã chức năng trong nhật ký rà soát — sổ nợ MOD-11"),
        ("NightAuditScanService.Read.cs", "(M11-F06-EXPORT)", "mã chức năng trong nhật ký rà soát — sổ nợ MOD-11"),
        ("ReservationHistoryRules.cs", "phòng-đơn {id}", "mẫu tìm dòng nhật ký CŨ theo phòng — bỏ thì lịch sử cũ không lọc được"),
        ("NotificationLogRules.cs", "(byte)channel.Value", "khoá chống gửi trùng, không phải chữ cho người dùng"),
    ];

    [Fact]
    public void ChuoiTraNguoiDungVaNhatKy_KhongLoMaKyThuat()
    {
        var root = Path.Combine(RepoPaths.Modules, "App.Modules.PMS");
        var files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !x.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        files.Should().HaveCountGreaterThan(500, "không thấy mã module — gate sẽ xanh giả");

        var used = new HashSet<int>();
        var wrong = new List<string>();
        foreach (var path in files)
        {
            var name = Path.GetFileName(path);
            foreach (var line in File.ReadLines(path))
            {
                var code = line.TrimStart();
                if (code.StartsWith("//", StringComparison.Ordinal) || code.Contains("ogger.Log", StringComparison.Ordinal) || code.Contains("GeneratedRegex", StringComparison.Ordinal))
                    continue;
                foreach (System.Text.RegularExpressions.Match literal in Literal().Matches(line))
                {
                    var text = literal.Groups[1].Value;
                    // Chỉ là câu khi có dấu cách NGOÀI chỗ chèn: khoá nội bộ kiểu «{a}|{(int)b}» không phải chữ cho người dùng.
                    if (!Hole().Replace(text, string.Empty).Contains(' ') || !Forbidden().IsMatch(text))
                        continue;
                    var index = Array.FindIndex(Ignored, x => x.File == name && text.Contains(x.Fragment, StringComparison.Ordinal));
                    if (index < 0)
                        wrong.Add($"{name}: {text}");
                    else
                        used.Add(index);
                }
            }
        }

        string.Join("\n", wrong).Should().BeEmpty("chữ cho người dùng phải dùng tên đang hiện trên màn (PmsText, PmsRoomLabels)");
        used.Should().HaveCount(Ignored.Length, "mục bỏ qua không còn khớp mã thì phải xoá khỏi danh sách");
        Ignored.Length.Should().BeLessThanOrEqualTo(MaxIgnored);
        Ignored.Should().OnlyContain(x => x.Reason.Length > 10);
    }

    [Theory]
    [InlineData("Đơn không còn phòng-đơn nào")]
    [InlineData("Bill (Folio MAIN, trang 1)")]
    [InlineData("Status: 0 → 2")]
    [InlineData("RoomId: trống → 101")]
    [InlineData("phòng {code}: CheckInTime: {a} → {b}")]
    [InlineData("Severity: → {(byte)x}")]
    [InlineData("không kiểm tra được (GATE-08)")]
    [InlineData("Lỗi ERR-BUSY khi ghi")]
    [InlineData("Khách đang ở phòng của đơn của đơn BK-1")]
    [InlineData("Tiền phòng của phòng của đơn 5 đã ghi")]
    [InlineData("trang 1, Total {FolioRules.FormatMoney(x)}")]
    [InlineData("IsAllowed ({channel.ToDisplayName()}): {Flag(a)} → {Flag(b)}")]
    [InlineData("Đã huỷ: false → true")]
    [InlineData("Dịch vụ này chỉ ghi ở hộp thoại Huỷ hoặc NoShow")]
    public void MauCam_BatDung(string text) => Forbidden().IsMatch(text).Should().BeTrue();

    /// <summary>Chuỗi trong dấu nháy kép của MỘT dòng mã.</summary>
    [GeneratedRegex("\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex Literal();

    [GeneratedRegex(@"\b(MOD|NA|EV|GATE|M\d\d)-[A-Z]?\d|ERR-|[a-z]Id\b\)?:|(?i:phòng-đơn)|(đánh dấu|hoặc|/) NoShow\b|phòng của đơn của đơn|của phòng của đơn|\bTotal \{|\bMAIN\b|\((byte|int)\)[a-zA-Z_]|\b(Status|Severity|Type|Page|Total|Note|Reason|Amount|Difference|RoomId|CheckInTime|CheckOutTime|IsActive|IsDefaultPrice|IsEffective|IsHold|Name|Subject|Folio|ExpectedCash|CountedCash|OpeningCash|IsAllowed|ConsentSource)( \([^:]*\))?: [^A-ZĐ]?(\{|'|\d|trống|\(|đã |→)|\b(true|false) →|→ (true|false)\b")]
    private static partial Regex Forbidden();

    [GeneratedRegex(@"\{[^{}]*\}")]
    private static partial Regex Hole();
}
