using System.Reflection;
using PTCore.AspNetCore;
using PTCore.Modules.ReportCenter.Controllers;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Canh bằng CHỮ script <c>2026-12-23_sso-137_report-setup-actions.sql</c> (chạy trên CSDL SSO): quyền «Soạn báo cáo» và «Thiết kế mẫu in» nay là HÀNH ĐỘNG của <c>ReportSetup</c> («Quản lý báo cáo»).
/// Script đăng ký bốn hành động mới và SAO quyền từ mã cũ (không cấp cho ai chưa từng có quyền tương đương), giữ nguyên quyền cũ để bản lõi cũ vẫn chạy.
/// </summary>
public sealed class Sso137ScriptTests
{
    private const string ScriptName = "2026-12-23_sso-137_report-setup-actions.sql";

    private static string Code => ReportScriptFiles.StripComments(ReportScriptFiles.Sql(ScriptName));

    [Fact]
    public void Dang_ky_cho_phan_mem_hms_theo_dung_dang_may_kiem_R84_doc_duoc()
    {
        Code.Should().MatchRegex(@"DECLARE @AppCode\s+nvarchar\(64\)\s*=\s*N'hms';");
    }

    [Fact]
    public void Bon_hanh_dong_moi_nam_o_ReportSetup_dung_ten_va_thu_tu_noi_tiep_bon_hanh_dong_cu()
    {
        var actions = Rows("INSERT @Act").ToList();

        actions.Select(r => (Controller: r[0], Action: r[1], Name: r[2], Order: r[3], IsShow: r[4])).Should().Equal(
            ("N'ReportSetup'", "N'Author'", "N'Soạn báo cáo bằng truy vấn (tạo, sửa nháp, kiểm, chạy thử trên dữ liệu thật, thư viện ô lọc)'", "5", "1"),
            ("N'ReportSetup'", "N'AuthorPublish'", "N'Phát hành báo cáo tự tạo'", "6", "1"),
            ("N'ReportSetup'", "N'Design'", "N'Thiết kế và lưu nháp bản riêng của mẫu in'", "7", "1"),
            ("N'ReportSetup'", "N'DesignPublish'", "N'Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in'", "8", "1"));
    }

    /// <summary>
    /// Điểm mấu chốt: quyền nào controller của lõi đòi mà không script nào đăng ký thì không ai cấp được ⇒ mọi người 403; đăng ký thừa là quyền chết.
    /// Hợp của ba controller dùng mã chức năng <c>ReportSetup</c> phải BẰNG các hành động sso-133 (Index · Add · Edit · Export) + bốn hành động của sso-137.
    /// </summary>
    [Fact]
    public void Quyen_ma_ba_controller_cua_loi_dung_phai_khop_dung_cac_hanh_dong_da_dang_ky_cho_ReportSetup()
    {
        var used = new[] { typeof(ReportSetupController), typeof(ReportAuthorController), typeof(ReportDesignerController) }
            .SelectMany(controller => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .SelectMany(method => method.GetCustomAttributes<AuthorizePermissionAttribute>())
            .Select(attribute => (RoleType)attribute.Arguments![0])
            .ToList();

        // ReportSetupController không khai mã chức năng (theo đường dẫn = ReportSetup); hai controller kia PHẢI khai tường minh "ReportSetup".
        used.Select(role => role.Controller ?? "ReportSetup").Distinct().Should().Equal(new[] { "ReportSetup" }, "mọi quyền của ba màn nằm ở MỘT mã chức năng — không còn ReportAuthor / ReportDesigner");

        var registered = ReportScriptFiles.InsertRows(ReportScriptFiles.StripComments(ReportScriptFiles.Sql("2026-12-20_sso-133_report-center.sql")), "INSERT @Act")
            .Where(r => r[0] == "N'ReportSetup'")
            .Concat(Rows("INSERT @Act"))
            .Select(r => r[1].Trim('N', '\''));

        registered.Order(StringComparer.Ordinal).Should().Equal(
            used.Select(role => role.Action).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal),
            "sso-133 + sso-137 phải đăng ký ĐÚNG tập hành động mà ReportSetup / ReportAuthor / ReportDesigner của lõi đòi");
    }

    [Fact]
    public void Sao_quyen_theo_dung_bang_tuong_duong_va_Author_can_du_ba_quyen_soan_cu()
    {
        Rows("INSERT @Map").Select(r => (r[0], r[1], r[2])).Should().Equal(
            ("N'ReportAuthor'", "N'Index'", "N'Index'"),
            ("N'ReportDesigner'", "N'Index'", "N'Index'"),
            ("N'ReportAuthor'", "N'Publish'", "N'AuthorPublish'"),
            ("N'ReportDesigner'", "N'Edit'", "N'Design'"),
            ("N'ReportDesigner'", "N'Publish'", "N'DesignPublish'"));

        var code = Code;
        code.Should().Contain("ReportAuthor' AND o.ActionName IN (N'Add', N'Edit', N'Preview')", "Author chỉ sao cho vai trò có ĐỦ ba quyền soạn cũ")
            .And.Contain("HAVING COUNT(DISTINCT o.ActionName) = 3");
    }

    [Fact]
    public void Chi_sao_quyen_va_khong_dong_den_quyen_cu()
    {
        var code = ReportScriptFiles.StripStrings(Code);

        code.Should().NotMatchRegex(@"(?i)\b(UPDATE\s+adm\.RoleDetail|DELETE\s+(FROM\s+)?adm\.RoleDetail|MERGE\s+(INTO\s+)?adm\.RoleDetail)\b", "chỉ THÊM dòng quyền — gỡ quyền cũ là việc của sso-138");
        code.Should().NotMatchRegex(@"(?i)\bDELETE\s+(FROM\s+)?adm\.(RoleAction|RoleController)\b");
        Code.Should().Contain("THROW 52194", "quyền mới chỉ ở vai trò có quyền cũ tương đương")
            .And.Contain("THROW 52195", "adm.RoleDetail chỉ tăng đúng số dòng sao")
            .And.Contain("THROW 52196", "quyền cũ không đổi");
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
        ReportScriptFiles.StripStrings(code).Should().NotMatchRegex(@"(?i)\b(DROP\s+(TABLE|VIEW|SCHEMA)|TRUNCATE)\b");
    }

    private static IEnumerable<string[]> Rows(string insertPrefix) => ReportScriptFiles.InsertRows(Code, insertPrefix);
}
