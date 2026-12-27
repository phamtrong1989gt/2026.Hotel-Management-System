using System.Globalization;
using System.Reflection;
using App.Modules.PMS;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Mọi khoá cấu hình RIÊNG của PMS phải được khai ở <c>BE/App.Api.PMS/.env.example</c> (review kiến trúc K5-4: khoá không ai biết thì máy thật chạy lặng lẽ bằng mặc định).
/// Quét mọi lớp <c>*Options</c> của module có hằng <c>Section</c> (gồm mọi mục <c>Pms:…</c>): mỗi thuộc tính có <c>set</c> ⇒ một dòng GHI CHÚ <c># Mục__Khoá=giá-trị-mặc-định-của-mã</c>.
/// </summary>
public sealed class EnvExampleCoversPmsOptionsTests
{
    private static IReadOnlyList<(Type Options, string Section)> Options()
        => typeof(PmsModule).Assembly.GetTypes()
            .Where(t => t.IsClass && t.Name.EndsWith("Options", StringComparison.Ordinal))
            .Select(t => (t, Section: t.GetField("Section", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string))
            .Where(x => x.Section is not null)
            .Select(x => (x.t, x.Section!))
            .ToList();

    [Fact]
    public void MoiThuocTinhCuaOptions_CoDongGhiChuVoiGiaTriMacDinh()
    {
        var lines = File.ReadAllLines(Path.Combine(RepoPaths.Api, ".env.example"));
        var missing = new List<string>();
        var keys = 0;

        foreach (var (type, section) in Options())
        {
            var defaults = Activator.CreateInstance(type)!;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.SetMethod?.IsPublic == true))
            {
                keys++;
                var key = $"{section}:{property.Name}".Replace(":", "__", StringComparison.Ordinal);
                var value = property.GetValue(defaults) switch
                {
                    null => string.Empty,
                    bool flag => flag ? "true" : "false",
                    var other => Convert.ToString(other, CultureInfo.InvariantCulture),
                };
                var expected = $"# {key}={value}";
                if (!lines.Any(line => line.TrimEnd() == expected))
                    missing.Add(expected);
            }
        }

        missing.Should().BeEmpty(".env.example thiếu (hoặc sai mặc định) các dòng:\n" + string.Join("\n", missing));
        Options().Count(x => x.Section.StartsWith("Pms:", StringComparison.Ordinal)).Should().BeGreaterThanOrEqualTo(3, "bộ quét ra thiếu nghĩa là xanh giả");
        keys.Should().BeGreaterThanOrEqualTo(11);
    }
}
