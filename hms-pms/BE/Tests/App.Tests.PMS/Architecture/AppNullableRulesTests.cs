using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Nullable (R71) cho mã C# của PHẦN MỀM PMS (<c>BE</c>: host + module + test) — không <c>#nullable disable|restore</c>, không tắt <c>&lt;Nullable&gt;</c> ở csproj, cảnh báo nullable là LỖI build.
/// Luật ở <see cref="NullableRulesBase"/> (lõi); FE là Angular nên ngoài phạm vi.
/// </summary>
public sealed class AppNullableRulesTests : NullableRulesBase
{
    /// <summary>Vùng quét (từ <c>src/</c>): <c>Apps/PMS/BE</c>.</summary>
    protected override string[] KhuVuc { get; } = [RepoPaths.BeArea];
}
