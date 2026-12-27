using System.Text.Json;
using System.Text.RegularExpressions;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Canh bảng kê <c>scripts/sql/install-order.json</c> (A-236): mọi script SQL phải được xếp loại, trình tự cài mới trỏ tới tệp có thật và không lẫn script chỉ dành cho máy dev,
/// danh sách của <c>kiem-thieu-script.sql</c> khớp bảng kê.
/// </summary>
public sealed class SqlInstallOrderTests
{
    private const string CheckScript = "kiem-thieu-script.sql";

    private static readonly string SqlFolder = RepoPaths.Sql;

    private static readonly JsonElement Order = JsonDocument.Parse(File.ReadAllText(Path.Combine(SqlFolder, "install-order.json"))).RootElement;

    private static readonly IReadOnlyList<(string File, string Db, string Use)> Scripts = Order.GetProperty("scripts").EnumerateArray()
        .Select(x => (x.GetProperty("file").GetString()!, x.GetProperty("db").GetString()!, x.GetProperty("use").GetString()!)).ToList();

    [Fact]
    public void MoiScript_DeuCoTrongBangKe_VaNguocLai()
    {
        var onDisk = Directory.GetFiles(SqlFolder, "*.sql").Select(x => Path.GetFileName(x)!).Where(x => x != CheckScript).ToList();

        onDisk.Should().HaveCountGreaterThan(100, "đọc nhầm thư mục là xanh giả");
        Scripts.Select(x => x.File).Should().OnlyHaveUniqueItems().And.BeEquivalentTo(onDisk, "script mới phải thêm một dòng vào install-order.json");
    }

    [Fact]
    public void LoaiVaCsdl_HopLe_KhopTenTep()
    {
        var uses = Order.GetProperty("_use").EnumerateObject().Select(x => x.Name).ToList();

        Scripts.Should().OnlyContain(x => uses.Contains(x.Use));
        Scripts.Should().OnlyContain(x => (x.Db == "sso") == x.Use.StartsWith("sso-") && (x.Db == "sso") == x.File.Contains("_sso-"));
    }

    [Fact]
    public void TrinhTuCaiMoi_ChiGomTepCoThat_DuScriptBatBuoc_KhongLanScriptDev()
    {
        var steps = Order.GetProperty("freshInstall").EnumerateArray().Select(x => x.GetString()!).ToList();
        var own = steps.Where(x => x.StartsWith("scripts/sql/")).Select(x => Path.GetFileName(x)!).ToList();
        var root = RepoPaths.Root;
        var core = Path.GetDirectoryName(RepoPaths.Src)!;

        steps[0].Should().EndWith("schema.current.sql");
        steps[^1].Should().EndWith(CheckScript);
        steps.Where(x => !x.StartsWith("0.Core/")).Should().OnlyContain(x => File.Exists(Path.Combine(root, x)));
        steps.Where(x => x.StartsWith("0.Core/")).Should().NotBeEmpty().And.OnlyContain(x => File.Exists(Path.Combine(core, x.Substring("0.Core/".Length))), "script lõi đổi tên thì phải sửa bảng kê và tài liệu cài đặt");
        own.Where(x => x != CheckScript).Should().BeEquivalentTo(Scripts.Where(x => x.Use == "install").Select(x => x.File));
    }

    [Fact]
    public void KiemThieuScript_LietKeDungCacScriptPhaiCo()
    {
        var listed = Regex.Matches(File.ReadAllText(Path.Combine(SqlFolder, CheckScript)), @"\(N'([^']+\.sql)', '(install|schema)'\)")
            .Select(x => (x.Groups[1].Value, x.Groups[2].Value)).ToList();

        listed.Should().BeEquivalentTo(Scripts.Where(x => x.Db == "app" && (x.Use == "install" || x.Use == "schema")).Select(x => (x.File, x.Use)));
    }
}
