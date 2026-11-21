using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Namespace = tên project + đường dẫn thư mục (R72) cho mã của PHẦN MỀM PMS: module nghiệp vụ (<c>App.Modules.*</c>), host API (<c>App.Api.PMS</c>) và dự án test (<c>App.Tests.PMS</c>) — luật ở
/// <see cref="NamespaceRulesBase"/> (lõi). Đường dẫn quét tính từ <c>src/</c> theo <see cref="RepoPaths"/> (bố cục tách kho: lõi dịch <c>src/Apps/PMS/…</c> sang repo phần mềm).
/// </summary>
public sealed class AppNamespaceRulesTests : NamespaceRulesBase
{
    /// <summary>Khu vực áp luật: thư mục module, host API (con trực tiếp của <c>BE</c>) và dự án test.</summary>
    protected override string[] KhuVucTheoDuongDan { get; } = [RepoPaths.ModulesArea, RepoPaths.BeArea, RepoPaths.BeArea + "/Tests"];
}
