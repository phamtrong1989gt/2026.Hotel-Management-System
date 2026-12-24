using System.Text.RegularExpressions;
using App.Modules.PMS;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Canh bằng CHỮ script <c>2026-12-21_report-views.sql</c> (không cần CSDL): mỗi view báo cáo chỉ đọc MỘT bảng, lọc theo khoá khách sạn của phiên, không có cột nhạy cảm, có chú thích nguồn + cột đã loại,
/// cột có thật ở mô hình EF, và tài liệu <c>docs/bao-cao-tu-tao.md</c> liệt kê đủ. Thêm view mới mà quên một trong các điều trên ⇒ đỏ.
/// </summary>
public sealed partial class ReportViewsScriptTests
{
    private const string ScriptName = "2026-12-21_report-views.sql";

    /// <summary>Tên cột bị cấm trong view (so không phân biệt hoa thường, theo chuỗi con). OrdererFullName là ngoại lệ DUY NHẤT về họ tên người — xem <see cref="Chi_mot_cot_ho_ten_nguoi_la_OrdererFullName"/>.</summary>
    private static readonly string[] SensitiveParts =
    [
        "Phone", "Mail", "Address", "Birth", "Passport", "Identif", "IdNumber", "Cccd", "Cmnd", "Password", "Secret", "Token", "ApiKey", "Credential", "Card", "Bank", "Account", "Iban",
        "PaymentRef", "Note", "Remark", "Comment", "Signature", "Salt", "Customer", "OnlineCode", "BookingName", "TaxCode", "Hash", "Key",
    ];

    private sealed record ReportView(string Name, string Comment, string Code, string Table, IReadOnlyList<string> Columns, string Where);

    private static IReadOnlyList<ReportView> Views()
    {
        var script = ReportScriptFiles.Sql(ScriptName);
        var views = new List<ReportView>();
        foreach (System.Text.RegularExpressions.Match m in ViewBlock().Matches(script))
        {
            var body = m.Groups["body"].Value;
            var comment = BlockComment().Match(body).Value;
            var code = BlockComment().Replace(body, string.Empty).Trim();
            var select = SelectShape().Match(code);
            select.Success.Should().BeTrue($"view {m.Groups["name"].Value} phải có dạng SELECT <cột> FROM dbo.<bảng> WHERE <điều kiện>");
            views.Add(new ReportView(
                m.Groups["name"].Value, comment, code, select.Groups["table"].Value.Trim('[', ']'),
                [.. select.Groups["cols"].Value.Split(',').Select(c => c.Trim().Trim('[', ']'))], select.Groups["where"].Value.Trim()));
        }

        return views;
    }

    [Fact]
    public void Script_khai_dung_14_view_khong_trung_ten()
    {
        var names = Views().Select(v => v.Name).ToList();

        names.Should().OnlyHaveUniqueItems().And.BeEquivalentTo(
            "Reservation", "ReservationRoom", "ReservationRoomPrice", "Room", "RoomType", "FolioCharge", "FolioPayment", "Service", "ServiceType", "Partner", "PartnerGroup", "PaymentMethod", "BookingStatus", "TimeSystem");
    }

    [Fact]
    public void Moi_view_chi_doc_mot_bang_va_loc_theo_khoa_khach_san()
    {
        foreach (var view in Views())
        {
            view.Code.Should().NotMatchRegex(@"(?i)\b(JOIN|UNION|APPLY|INTERSECT|EXCEPT|OPENQUERY|OPENROWSET|EXEC)\b", $"rpt.{view.Name}: view một bảng, không nối (nối bảng là đường lẫn khách sạn)");
            view.Code.Should().NotContain("(", $"rpt.{view.Name}: không truy vấn con / hàm trong view");
            view.Columns.Should().NotContain("*", $"rpt.{view.Name}: không SELECT * (cột mới của bảng gốc không tự lộ ra)");
            view.Columns.Should().Contain("HotelId", $"rpt.{view.Name}: có cột HotelId để người viết truy vấn thấy phạm vi");
            view.Where.Should().MatchRegex(@"^HotelId = \{HOTEL\}( AND Nature = [01])?$", $"rpt.{view.Name}: điều kiện PHẢI mở đầu bằng HotelId = khoá phiên (và chỉ được thêm lọc Nature)");
            Regex.Matches(view.Code, @"\{HOTEL\}").Should().ContainSingle($"rpt.{view.Name}: đúng một chỗ lọc khoá khách sạn");
        }
    }

    [Fact]
    public void Body_khong_co_dau_nhay_don_de_khong_vo_chuoi_ghep_cau_lenh()
    {
        foreach (var view in Views())
            (view.Comment + view.Code).Should().NotContain("'", $"rpt.{view.Name}");
    }

    [Fact]
    public void Moi_view_co_chu_thich_nguon_bang_va_cot_da_loai()
    {
        foreach (var view in Views())
        {
            view.Comment.Should().Contain($"rpt.{view.Name}", "chú thích đầu view nêu tên view");
            view.Comment.Should().Contain($"Nguồn: dbo.{(view.Table == "Transaction" ? "[Transaction]" : view.Table)}", $"rpt.{view.Name}: nêu bảng nguồn");
            view.Comment.Should().Contain("ĐÃ LOẠI", $"rpt.{view.Name}: nêu cột đã loại và lý do");
        }
    }

    [Fact]
    public void Khong_view_nao_co_cot_nhay_cam()
    {
        foreach (var view in Views())
            foreach (var column in view.Columns)
                SensitiveParts.Where(part => column.Contains(part, StringComparison.OrdinalIgnoreCase))
                    .Should().BeEmpty($"rpt.{view.Name}.{column} trùng tên cột nhạy cảm (liên hệ / giấy tờ / thẻ / ghi chú tự do / khoá)");
    }

    [Fact]
    public void Chi_mot_cot_ho_ten_nguoi_la_OrdererFullName()
    {
        // «Họ tên» theo tên cột: chỉ OrdererFullName (người đặt) — lý do ở chú thích rpt.Reservation. Tên danh mục (Name, ServiceName) là tên danh mục, không phải tên người dùng.
        var personColumns = Views().SelectMany(v => v.Columns.Select(c => (View: v.Name, Column: c))).Where(x => x.Column.Contains("FullName", StringComparison.OrdinalIgnoreCase)).ToList();

        personColumns.Should().ContainSingle().Which.Should().Be(("Reservation", "OrdererFullName"));
        Views().Single(v => v.Name == "Reservation").Comment.Should().Contain("OrdererFullName").And.Contain("ẨN DANH");
    }

    [Fact]
    public void Moi_cot_co_that_o_thuc_the_EF_va_bang_nguon_co_pham_vi_khach_san()
    {
        var domain = typeof(PmsModule).Assembly;
        foreach (var view in Views())
        {
            var entity = domain.GetType($"App.Modules.PMS.Domain.{view.Table}");
            entity.Should().NotBeNull($"rpt.{view.Name}: bảng dbo.{view.Table} phải là một thực thể của mô hình");
            typeof(IHotelScoped).IsAssignableFrom(entity).Should().BeTrue($"rpt.{view.Name}: bảng nguồn phải là bảng THEO KHÁCH SẠN (IHotelScoped) — nếu không thì cột HotelId không có");
            var properties = entity!.GetProperties().Select(p => p.Name).ToHashSet();
            view.Columns.Where(c => !properties.Contains(c)).Should().BeEmpty($"rpt.{view.Name}: cột phải có ở thực thể {view.Table} (cột có thật trong CSDL)");
        }
    }

    [Fact]
    public void Script_giu_cac_chot_chan_cua_chinh_no()
    {
        var script = ReportScriptFiles.Sql(ScriptName);
        var code = ReportScriptFiles.StripComments(script);

        script.Should().Contain("CREATE SCHEMA rpt AUTHORIZATION dbo", "schema rpt cùng chủ dbo — chuỗi quyền sở hữu");
        code.Should().Contain("CREATE OR ALTER VIEW rpt.", "idempotent");
        code.Should().Contain("DECLARE @DryRun").And.Contain("DECLARE @ConfirmDb").And.Contain("adm.SchemaVersion");
        code.Should().Contain("SESSION_CONTEXT(N''HotelId'')", "kiểm cuối: mọi view phải lọc theo khoá phiên");
        code.Should().Contain("THROW 52924").And.Contain("THROW 52925").And.Contain("THROW 52923");
        code.Should().NotMatchRegex(@"(?i)\bWITH\s+SCHEMABINDING\b", "SCHEMABINDING chặn sửa bảng gốc ở các lần migrate sau");
        code.Should().NotMatchRegex(@"(?i)\b(GRANT|DENY|REVOKE)\b", "script view không cấp quyền — việc của report-reader.sql");
        ReportScriptFiles.StripStrings(code).Should().NotMatchRegex(@"(?i)\b(DROP|DELETE|TRUNCATE|INSERT\s+INTO\s+dbo|UPDATE\s+dbo)\b", "script chỉ thêm view; ghi sổ adm.SchemaVersion là chỗ ghi duy nhất");
    }

    [Fact]
    public void Tai_lieu_liet_ke_du_view_va_cot_cua_script()
    {
        var doc = ReportScriptFiles.Doc();
        foreach (var view in Views())
        {
            var row = doc.Split('\n').FirstOrDefault(line => line.TrimStart().StartsWith($"| `rpt.{view.Name}`", StringComparison.Ordinal));
            row.Should().NotBeNull($"docs/bao-cao-tu-tao.md phải có dòng bảng của rpt.{view.Name}");
            view.Columns.Where(c => !Regex.IsMatch(row!, $@"\b{Regex.Escape(c)}\b")).Should().BeEmpty($"dòng của rpt.{view.Name} ở tài liệu phải liệt kê đủ cột của view");
        }
    }

    [GeneratedRegex(@"INSERT @V \(Name, Body\) VALUES \(N'(?<name>\w+)', N'(?<body>.*?)'\);", RegexOptions.Singleline)]
    private static partial Regex ViewBlock();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    [GeneratedRegex(@"^SELECT\s+(?<cols>.+?)\s+FROM\s+dbo\.(?<table>\[?\w+\]?)\s+WHERE\s+(?<where>.+)$", RegexOptions.Singleline)]
    private static partial Regex SelectShape();
}
