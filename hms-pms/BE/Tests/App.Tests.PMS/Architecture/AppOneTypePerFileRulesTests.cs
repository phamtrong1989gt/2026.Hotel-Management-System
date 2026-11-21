using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// MỘT kiểu cấp cao nhất MỘT tệp, tên tệp = tên kiểu, DTO / Command không nằm trong <c>Controllers/</c> (R80) cho mọi module <c>App.Modules.*</c> của PMS — luật ở <see cref="OneTypePerFileRulesBase"/> (lõi).
/// Khung mới nên không có danh sách ngoại lệ (<c>Allow</c> rỗng).
/// </summary>
public sealed class AppOneTypePerFileRulesTests : OneTypePerFileRulesBase
{
    /// <summary>Thư mục chứa các module, tính từ <c>src/</c>: <c>Apps/PMS/BE/Modules</c>.</summary>
    protected override string ModulesRoot => RepoPaths.ModulesArea;

    /// <summary>Mẫu tên thư mục module: <c>App.Modules.*</c>.</summary>
    protected override string ModulePattern => "App.Modules.*";
}
