using System.Text.RegularExpressions;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Canh bằng CHỮ script đăng ký quyền <c>2026-12-21_sso-134_report-author.sql</c> (chạy trên CSDL SSO): đúng phần mềm <c>hms</c>, đúng một controller ẩn <c>ReportAuthor</c> + năm hành động theo thứ tự,
/// KHÔNG cấp quyền cho vai trò nào (chỉ quản trị hệ thống được cấp tay) và có đủ chốt an toàn như các script đăng ký khác.
/// </summary>
public sealed partial class Sso134ScriptTests
{
    private const string ScriptName = "2026-12-21_sso-134_report-author.sql";

    private static string Script => ReportScriptFiles.Sql(ScriptName);

    private static string Code => ReportScriptFiles.StripComments(Script);

    [Fact]
    public void Dang_ky_cho_phan_mem_hms_theo_dung_dang_may_kiem_R84_doc_duoc()
    {
        Code.Should().MatchRegex(@"DECLARE @AppCode\s+nvarchar\(64\)\s*=\s*N'hms';");
    }

    [Fact]
    public void Controller_ReportAuthor_la_controller_an_trong_nhom_BAOCAO_khong_co_duong_dan_man_hinh()
    {
        var controllers = Rows("INSERT @Ctl").ToList();

        controllers.Should().ContainSingle("chỉ đăng ký MỘT controller");
        var row = controllers.Single();
        row[0].Should().Be("N'ReportAuthor'");
        row[1].Should().Be("'BAOCAO'", "cùng nhóm «Báo cáo» với ReportCenter / ReportSetup");
        row[2].Should().Be("N'Soạn báo cáo'");
        row[^3].Should().Be("N''", "RouterLink rỗng — không có trang riêng");
        row[^2].Should().Be("0", "IsSystem = 0");
        row[^1].Should().Be("0", "IsShow = 0 — controller ẩn, hộp mở từ màn «Quản lý báo cáo»");
    }

    [Fact]
    public void Nam_hanh_dong_dung_ten_va_thu_tu()
    {
        var actions = Rows("INSERT @Act").ToList();

        actions.Select(r => (Controller: r[0], Action: r[1], Name: r[2], Order: r[3])).Should().Equal(
            ("N'ReportAuthor'", "N'Index'", "N'Xem truy vấn báo cáo'", "1"),
            ("N'ReportAuthor'", "N'Add'", "N'Tạo báo cáo bằng truy vấn'", "2"),
            ("N'ReportAuthor'", "N'Edit'", "N'Sửa truy vấn báo cáo'", "3"),
            ("N'ReportAuthor'", "N'Preview'", "N'Xem thử truy vấn (chạy trên dữ liệu thật)'", "4"),
            ("N'ReportAuthor'", "N'Publish'", "N'Phát hành báo cáo tự tạo'", "5"));
    }

    [Fact]
    public void Khong_cap_quyen_cho_vai_tro_nao()
    {
        var code = ReportScriptFiles.StripStrings(Code);

        code.Should().NotMatchRegex(@"(?i)\b(INSERT\s+(INTO\s+)?adm\.RoleDetail|UPDATE\s+adm\.RoleDetail|DELETE\s+(FROM\s+)?adm\.RoleDetail|MERGE\s+(INTO\s+)?adm\.RoleDetail)\b",
            "script đăng ký cố ý không cấp quyền — người điều phối cấp cho vai trò quản trị hệ thống ở màn Vai trò");
        Code.Should().Contain("THROW 52188", "đếm adm.RoleDetail trước / sau, đổi ⇒ ROLLBACK");
    }

    [Fact]
    public void Co_du_chot_an_toan_cua_script_dang_ky_va_chay_thu_mac_dinh()
    {
        var code = Code;

        code.Should().Contain("DECLARE @DryRun").And.Contain("DECLARE @ConfirmDb").And.Contain("THROW 52003");
        code.Should().MatchRegex(@"DECLARE @DryRun\s+bit\s*=\s*1;", "mặc định chạy thử");
        code.Should().MatchRegex(@"DECLARE @ConfirmDb\s+sysname\s*=\s*N'';", "tên CSDL để trống — phải sửa tay trước khi chạy");
        code.Should().Contain("WHERE Id = 1 AND Code = N'sso'", "tự từ chối khi không phải CSDL SSO");
        code.Should().Contain("UPDATE adm.SchemaVersion").And.Contain("INSERT INTO adm.SchemaVersion");
        code.Should().Contain("2026-12-21_sso-134_report-author.sql", "ghi sổ đúng tên tệp");
        ReportScriptFiles.StripStrings(code).Should().NotMatchRegex(@"(?i)\b(DROP\s+(TABLE|VIEW|SCHEMA)|TRUNCATE)\b");
    }

    /// <summary>Các bộ giá trị của một lệnh <c>INSERT @Bảng (…) VALUES (…), (…);</c> — mỗi dòng là mảng ô đã cắt khoảng trắng (chuỗi giữ nguyên dạng <c>N'…'</c>).</summary>
    private static IEnumerable<string[]> Rows(string insertPrefix)
    {
        // Chuỗi có thể chứa «;» và «(» — nên bước tìm dấu «;» kết thúc lệnh phải bỏ qua nội dung trong nháy.
        var statement = Regex.Match(Code, Regex.Escape(insertPrefix) + @"\s*\([^)]*\)\s*VALUES(?<v>(?:N?'(?:[^']|'')*'|[^;'])*);", RegexOptions.Singleline);
        statement.Success.Should().BeTrue($"script có lệnh {insertPrefix}");
        foreach (System.Text.RegularExpressions.Match tuple in Tuple().Matches(statement.Groups["v"].Value))
        {
            yield return Cell().Matches(tuple.Groups["t"].Value).Select(m => m.Value.Trim()).ToArray();
        }
    }

    /// <summary>Một bộ <c>( … )</c> — nháy đơn có thể chứa ngoặc nên khớp theo chuỗi trước.</summary>
    [GeneratedRegex(@"\((?<t>(?:N?'(?:[^']|'')*'|[^()'])*)\)")]
    private static partial Regex Tuple();

    /// <summary>Một ô: chuỗi <c>N'…'</c> / <c>'…'</c> hoặc số / từ khoá trần, ngăn cách bởi dấu phẩy.</summary>
    [GeneratedRegex(@"N?'(?:[^']|'')*'|[^,\s][^,]*?(?=\s*(?:,|$))")]
    private static partial Regex Cell();
}
