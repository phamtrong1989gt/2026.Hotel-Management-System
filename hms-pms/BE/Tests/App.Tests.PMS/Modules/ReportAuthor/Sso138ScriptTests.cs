namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Canh bằng CHỮ script <c>2026-12-23_sso-138_report-old-codes-remove.sql</c> (chạy trên CSDL SSO SAU khi bản lõi mới đã chạy ổn): gỡ hai mã ẩn <c>ReportAuthor</c> / <c>ReportDesigner</c>.
/// Chỉ xoá khi MỌI vai trò đang giữ quyền cũ đã có quyền mới tương đương ở <c>ReportSetup</c> (sso-137) — nếu không thì dừng, không xoá gì.
/// </summary>
public sealed class Sso138ScriptTests
{
    private const string ScriptName = "2026-12-23_sso-138_report-old-codes-remove.sql";

    private static string Code => ReportScriptFiles.StripComments(ReportScriptFiles.Sql(ScriptName));

    [Fact]
    public void Go_cho_phan_mem_hms_theo_dung_dang_may_kiem_R84_doc_duoc()
    {
        Code.Should().MatchRegex(@"DECLARE @AppCode\s+nvarchar\(64\)\s*=\s*N'hms';");
    }

    [Fact]
    public void Chi_go_dung_hai_controller_cu_va_khong_dung_ReportSetup_hay_ReportCenter()
    {
        Rows("INSERT @OldCtl").Select(r => r[0]).Should().Equal("N'ReportAuthor'", "N'ReportDesigner'");

        // Mọi lệnh DELETE chỉ nhắm theo @OldActions / @OldCtl, không bao giờ theo tên controller được giữ lại.
        Code.Should().NotMatchRegex(@"DELETE[^;]*N'ReportSetup'")
            .And.NotMatchRegex(@"DELETE[^;]*N'ReportCenter'");
    }

    [Fact]
    public void Bang_tuong_duong_cu_sang_moi_khop_sso_137()
    {
        var map = Rows("INSERT @Map").Select(r => (r[0], r[1], r[2])).ToList();

        map.Should().Equal(
            ("N'ReportAuthor'", "N'Index'", "N'Index'"),
            ("N'ReportDesigner'", "N'Index'", "N'Index'"),
            ("N'ReportAuthor'", "N'Publish'", "N'AuthorPublish'"),
            ("N'ReportDesigner'", "N'Edit'", "N'Design'"),
            ("N'ReportDesigner'", "N'Publish'", "N'DesignPublish'"));

        var sso137 = ReportScriptFiles.StripComments(ReportScriptFiles.Sql("2026-12-23_sso-137_report-setup-actions.sql"));
        ReportScriptFiles.InsertRows(sso137, "INSERT @Map").Select(r => (r[0], r[1], r[2])).Should().Equal(map, "hai script phải dùng CÙNG bảng tương đương — lệch là xoá quyền mà chưa sao");
    }

    [Fact]
    public void Kiem_truoc_roi_moi_xoa_va_xoa_theo_thu_tu_quyen_hanh_dong_controller()
    {
        var code = Code;

        var firstDelete = code.IndexOf("DELETE FROM adm.RoleDetail", StringComparison.Ordinal);
        firstDelete.Should().BePositive();
        foreach (var guard in new[] { "THROW 52197", "THROW 52198", "THROW 52200" })
        {
            code.IndexOf(guard, StringComparison.Ordinal).Should().BeInRange(0, firstDelete - 1, $"{guard} phải đứng TRƯỚC lệnh xoá đầu tiên");
        }

        var detail = code.IndexOf("DELETE FROM adm.RoleDetail", StringComparison.Ordinal);
        var action = code.IndexOf("DELETE FROM adm.RoleAction", StringComparison.Ordinal);
        var controller = code.IndexOf("DELETE FROM adm.RoleController", StringComparison.Ordinal);
        (detail < action && action < controller).Should().BeTrue("xoá quyền → hành động → controller");
        code.Should().Contain("THROW 52199", "số dòng xoá phải bằng số đã đếm").And.Contain("THROW 52201", "kiểm lại sau xoá, lệch ⇒ ROLLBACK");

        var stripped = ReportScriptFiles.StripStrings(code);
        System.Text.RegularExpressions.Regex.Matches(stripped, @"(?i)\bDELETE\b").Should().HaveCount(3, "chỉ ba lệnh xoá: RoleDetail · RoleAction · RoleController");
        stripped.Should().NotMatchRegex(@"(?i)\b(DROP\s+(TABLE|VIEW|SCHEMA)|TRUNCATE)\b");
    }

    [Fact]
    public void Co_du_chot_an_toan_va_chay_thu_mac_dinh()
    {
        var code = Code;

        code.Should().Contain("DECLARE @DryRun").And.Contain("DECLARE @ConfirmDb").And.Contain("THROW 52003");
        code.Should().MatchRegex(@"DECLARE @DryRun\s+bit\s*=\s*1;", "mặc định chạy thử");
        code.Should().MatchRegex(@"DECLARE @ConfirmDb\s+sysname\s*=\s*N'';", "tên CSDL để trống — phải sửa tay trước khi chạy");
        code.Should().Contain("WHERE Id = 1 AND Code = N'sso'", "tự từ chối khi không phải CSDL SSO");
        code.Should().Contain("UPDATE adm.SchemaVersion").And.Contain("INSERT INTO adm.SchemaVersion");
        code.Should().Contain(ScriptName, "ghi sổ đúng tên tệp");
    }

    private static IEnumerable<string[]> Rows(string insertPrefix) => ReportScriptFiles.InsertRows(Code, insertPrefix);
}
