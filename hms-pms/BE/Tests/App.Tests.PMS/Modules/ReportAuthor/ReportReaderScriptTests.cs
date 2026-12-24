using System.Text.RegularExpressions;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Canh bằng CHỮ script <c>2026-12-21_report-reader.sql</c> (không cần CSDL): tài khoản chỉ đọc chỉ được SELECT trên schema <c>rpt</c>, bị DENY mọi thứ còn lại, script KHÔNG tạo login / không chứa mật khẩu,
/// không gỡ vai trò của ai, có kiểm lại bằng chính user đó, và có khối hướng dẫn kiểm tay kèm kết quả mong đợi.
/// </summary>
public sealed partial class ReportReaderScriptTests
{
    private const string ScriptName = "2026-12-21_report-reader.sql";

    private static string Script => ReportScriptFiles.Sql(ScriptName);

    private static string Code => ReportScriptFiles.StripComments(Script);

    [Fact]
    public void Nhan_ten_login_qua_bien_dau_script_mac_dinh_hms_report_reader()
    {
        var code = Code;
        var login = LoginDeclaration().Match(code);
        var confirm = code.IndexOf("DECLARE @ConfirmDb", StringComparison.Ordinal);

        login.Success.Should().BeTrue("@LoginName sysname mặc định hms_report_reader");
        confirm.Should().BeGreaterThan(login.Index, "tên login khai ở đầu script, trước @ConfirmDb");
        code.Should().MatchRegex(@"DECLARE @DryRun\s+bit\s+= 1;", "mặc định chạy thử");
    }

    [Fact]
    public void Khong_tao_login_va_khong_chua_mat_khau()
    {
        var statements = ReportScriptFiles.StripStrings(Code);

        statements.Should().NotMatchRegex(@"(?i)\b(CREATE|ALTER|DROP)\s+LOGIN\b", "login là mức máy chủ — người điều phối tạo riêng");
        statements.Should().NotMatchRegex(@"(?i)\bsp_(addlogin|password|addsrvrolemember)\b");
        statements.Should().NotMatchRegex(@"(?i)\bPASSWORD\b");
        // Ở chú thích và thông báo chỉ được nhắc mật khẩu dưới dạng chỗ giữ chỗ <…>, không có giá trị thật.
        PasswordWithValue().IsMatch(Script).Should().BeFalse("không có giá trị mật khẩu thật trong script");
    }

    [Fact]
    public void Chi_cap_SELECT_tren_schema_rpt_va_khong_cap_gi_khac()
    {
        var grants = StatementStrings("GRANT").ToList();

        grants.Should().ContainSingle().Which.Should().StartWith("GRANT SELECT ON SCHEMA::rpt TO ");
        var outsideStrings = ReportScriptFiles.StripStrings(Code);
        outsideStrings.Should().NotMatchRegex(@"(?i)\bGRANT\b", "GRANT chỉ nằm trong chuỗi động đã kiểm ở trên");
        outsideStrings.Should().NotMatchRegex(@"(?i)\b(ADD\s+MEMBER|DROP\s+MEMBER|sp_addrolemember|sp_droprolemember|ALTER\s+ROLE)\b", "không đụng vai trò — cũng không tự gỡ vai trò của tài khoản khác");
        Code.Should().NotMatchRegex(@"(?i)\bWITH\s+GRANT\s+OPTION\b");
    }

    [Fact]
    public void Deny_du_tam_quyen_tren_moi_schema_con_lai_va_che_ghi_tren_rpt()
    {
        var denies = StatementStrings("DENY").ToList();

        denies.Should().Contain(d => d.StartsWith("DENY INSERT, UPDATE, DELETE, EXECUTE, ALTER, REFERENCES ON SCHEMA::rpt TO "));
        denies.Should().Contain(d => d.StartsWith("DENY SELECT, INSERT, UPDATE, DELETE, EXECUTE, ALTER, VIEW DEFINITION, REFERENCES ON SCHEMA::"), "đủ 8 quyền bị DENY trên mọi schema còn lại");
        Code.Should().Contain("FROM sys.schemas WHERE name NOT IN (N'rpt', N'sys', N'INFORMATION_SCHEMA', N'guest') AND name NOT LIKE N'db[_]%'", "DENY quét MỌI schema người dùng (dbo, adm, và schema thêm sau), không chỉ hai tên");
    }

    [Fact]
    public void Dung_lai_khi_tai_khoan_la_sysadmin_hoac_da_co_vai_tro_hoac_quyen_khac()
    {
        var code = Code;

        code.Should().Contain("IS_SRVROLEMEMBER(N'sysadmin', @LoginName)").And.Contain("THROW 52932");
        code.Should().Contain("sys.database_role_members").And.Contain("THROW 52934");
        code.Should().Contain("sys.database_permissions").And.Contain("THROW 52935");
        code.Should().Contain("THROW 52931", "chưa có login ⇒ dừng và nhắc cách tạo");
        code.Should().Contain("THROW 52937", "schema rpt phải cùng chủ dbo (chuỗi quyền sở hữu)").And.Contain("THROW 52936", "rpt chỉ chứa view");
        Script.Should().Contain("AUTHORIZATION dbo");
    }

    [Fact]
    public void Kiem_lai_ngay_bang_chinh_user_do_va_chay_mot_giao_dich()
    {
        var code = Code;

        code.Should().Contain("EXECUTE AS USER = @UserName").And.Contain("REVERT;").And.Contain("HAS_PERMS_BY_NAME").And.Contain("THROW 52938");
        code.Should().Contain("IF @DryRun = 1").And.Contain("ROLLBACK TRAN").And.Contain("COMMIT TRAN");
        code.Should().Contain("DECLARE @ConfirmDb").And.Contain("THROW 52003");
        code.Should().Contain("adm.IdpSession", "tự từ chối khi chạy nhầm CSDL của máy chủ SSO").And.Contain("THROW 52002");
        code.Should().Contain("UPDATE adm.SchemaVersion").And.Contain("INSERT INTO adm.SchemaVersion", "ghi sổ như các script khác");
    }

    [Fact]
    public void Co_khoi_kiem_tay_sau_khi_chay_voi_ket_qua_mong_doi()
    {
        var tail = Script[Script.LastIndexOf("KIỂM SAU KHI CHẠY THẬT", StringComparison.Ordinal)..];

        tail.Should().Contain("SQLCMDPASSWORD", "không gõ mật khẩu trên dòng lệnh");
        tail.Should().Contain("Msg 229").And.Contain("dbo.Reservation").And.Contain("dbo.[Transaction]").And.Contain("adm.SchemaVersion");
        tail.Should().Contain("INSERT INTO dbo.Payment").And.Contain("UPDATE dbo.Hotel").And.Contain("DELETE FROM dbo.Reservation");
        tail.Should().Contain("sp_set_session_context").And.Contain("15664").And.Contain("@read_only = 1");
        tail.Should().Contain("SELECT COUNT(*) AS SoDong FROM rpt.Reservation;").And.Contain("→ 0");
        tail.Should().Contain("IS_SRVROLEMEMBER").And.Contain("IS_MEMBER(N'db_owner')");
        tail.Should().Contain("OrdererPhone").And.Contain("Msg 207");
    }

    /// <summary>Các chuỗi động (<c>N'…'</c>) bắt đầu bằng động từ cấp quyền — để kiểm đúng câu lệnh thật mà script ghép và chạy.</summary>
    private static IEnumerable<string> StatementStrings(string verb)
        => Regex.Matches(Code, @"N'(?<s>" + verb + @" [^']*(?:''[^']*)*)'").Select(m => m.Groups["s"].Value.Replace("''", "'"));

    [GeneratedRegex(@"DECLARE @LoginName\s+sysname\s*=\s*N'hms_report_reader';")]
    private static partial Regex LoginDeclaration();

    [GeneratedRegex(@"PASSWORD\s*=\s*N?'{1,2}(?![<'])", RegexOptions.IgnoreCase)]
    private static partial Regex PasswordWithValue();
}
