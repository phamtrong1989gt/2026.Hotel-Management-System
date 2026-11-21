using System.Reflection;
using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Ánh xạ danh mục SQL (<c>[CategorySql]</c>) của PHẦN MỀM PMS: mọi thực thể gắn thuộc tính phải có cặp Mapster thực thể → DTO (+ DTO / repository tồn tại, map được <c>List&lt;Entity&gt;</c> → <c>List&lt;DTO&gt;</c>), cặp enum → enum
/// theo tên, lớp con của dịch vụ đính kèm có đủ cặp — luật ở <see cref="MappingRulesBase"/> (lõi). Thiếu cặp = KHÔNG AI ĐĂNG NHẬP ĐƯỢC (gói categoryData dựng lúc đăng nhập).
/// </summary>
public sealed class CategorySqlMappingCoverageTests : MappingRulesBase
{
    /// <summary>
    /// Assembly có lớp <c>IRegister</c> của PMS — đúng danh sách host truyền <c>AddCoreMapping</c> ở <c>ModuleServiceExtensions.AddAppModules</c> (<c>projectMappers</c>: assembly của <c>PmsModule</c>).
    /// </summary>
    protected override IEnumerable<Assembly> ProjectMappingAssemblies { get; } = [typeof(App.Modules.PMS.PmsModule).Assembly];
}
