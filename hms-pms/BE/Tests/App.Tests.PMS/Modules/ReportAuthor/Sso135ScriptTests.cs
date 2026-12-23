namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Canh bằng CHỮ script đăng ký quyền <c>2026-12-22_sso-135_report-designer.sql</c> (chạy trên CSDL SSO): đúng phần mềm <c>hms</c>, đúng một controller ẩn <c>ReportDesigner</c> + ba hành động theo thứ tự,
/// KHÔNG cấp quyền cho vai trò nào (cấp ở màn Vai trò khi dev nói) và có đủ chốt an toàn như các script đăng ký khác.
/// <para>
/// Script LỊCH SỬ: từ 2026-12-23 lõi không còn mã <c>ReportDesigner</c> — quyền «Thiết kế mẫu in» là hành động của <c>ReportSetup</c> (sso-137 đăng ký + sao quyền, sso-138 gỡ mã cũ).
/// Việc «controller của lõi đòi đúng các quyền đã đăng ký» được canh ở <see cref="Sso137ScriptTests"/> trên toàn bộ <c>ReportSetup</c>.
/// </para>
/// </summary>
public sealed class Sso135ScriptTests
{
    private const string ScriptName = "2026-12-22_sso-135_report-designer.sql";

    private static string Script => ReportScriptFiles.Sql(ScriptName);

    private static string Code => ReportScriptFiles.StripComments(Script);

    [Fact]
    public void Dang_ky_cho_phan_mem_hms_theo_dung_dang_may_kiem_R84_doc_duoc()
    {
        Code.Should().MatchRegex(@"DECLARE @AppCode\s+nvarchar\(64\)\s*=\s*N'hms';");
    }

    [Fact]
    public void Controller_ReportDesigner_la_controller_an_trong_nhom_BAOCAO_khong_co_duong_dan_man_hinh()
    {
        var controllers = Rows("INSERT @Ctl").ToList();

        controllers.Should().ContainSingle("chỉ đăng ký MỘT controller");
        var row = controllers.Single();
        row[0].Should().Be("N'ReportDesigner'");
        row[1].Should().Be("'BAOCAO'", "cùng nhóm «Báo cáo» với ReportCenter / ReportSetup");
        row[2].Should().Be("N'Thiết kế mẫu in'");
        row[^3].Should().Be("N''", "RouterLink rỗng — không có trang riêng");
        row[^2].Should().Be("0", "IsSystem = 0");
        row[^1].Should().Be("0", "IsShow = 0 — controller ẩn, hộp mở bằng nút «Thiết kế mẫu» ở màn «Quản lý báo cáo»");
    }

    [Fact]
    public void Ba_hanh_dong_dung_ten_va_thu_tu()
    {
        var actions = Rows("INSERT @Act").ToList();

        actions.Select(r => (Controller: r[0], Action: r[1], Name: r[2], Order: r[3])).Should().Equal(
            ("N'ReportDesigner'", "N'Index'", "N'Xem mẫu in, vị trí in và lịch sử bản riêng'", "1"),
            ("N'ReportDesigner'", "N'Edit'", "N'Thiết kế và lưu nháp bản riêng của mẫu in'", "2"),
            ("N'ReportDesigner'", "N'Publish'", "N'Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in'", "3"));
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
        code.Should().Contain("2026-12-22_sso-135_report-designer.sql", "ghi sổ đúng tên tệp");
        ReportScriptFiles.StripStrings(code).Should().NotMatchRegex(@"(?i)\b(DROP\s+(TABLE|VIEW|SCHEMA)|TRUNCATE)\b");
    }

    private static IEnumerable<string[]> Rows(string insertPrefix) => ReportScriptFiles.InsertRows(Code, insertPrefix);
}
