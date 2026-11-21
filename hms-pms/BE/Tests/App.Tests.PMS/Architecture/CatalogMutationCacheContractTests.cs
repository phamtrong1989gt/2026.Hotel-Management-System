using System.Reflection;
using PTCore.Domain.Core;
using PTCore.Tests.Framework;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Hợp đồng "mutation danh mục phải đi qua cache" (R51) cho danh mục của PHẦN MỀM PMS: MỌI entity gắn <c>[CategorySql]</c> trong module <c>App.Modules.PMS</c> phải có <c>{Entity}Service</c> mà Create / Edit / Delete gọi
/// <c>ICategoryCacheService.ExecuteAsync(ECacheAction.…)</c> — không thì <c>CatalogVersion</c> không bump và tab khác giữ danh mục cũ. Luật ở <see cref="CatalogMutationCacheRules"/> (lõi, gọi lại từ dự án).
/// Danh sách entity DÒ TỰ ĐỘNG theo <c>[CategorySql]</c> (không khai tay — module sau thêm danh mục là được canh ngay).
/// </summary>
public sealed class CatalogMutationCacheContractTests
{
    /// <summary>
    /// Hàm làm gì: liệt kê (tên module = tên assembly, tên entity) của mọi thực thể <c>[CategorySql]</c> trong assembly module PMS — nguồn dữ liệu cho phép kiểm bên dưới.
    /// Tham số: không. Trả về: các cặp (module, entity). Tác dụng phụ: phản chiếu assembly.
    /// </summary>
    /// <returns>Các bộ đối số cho <see cref="MutationDanhMuc_PhaiDiQuaCategoryCache"/>.</returns>
    public static IEnumerable<object[]> Catalogs()
    {
        var assembly = typeof(App.Modules.PMS.PmsModule).Assembly;
        foreach (var type in assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.GetCustomAttribute<CategorySqlAttribute>() is not null))
            yield return [assembly.GetName().Name!, type.Name];
    }

    /// <summary>Hàm làm gì: kiểm Create / Edit / Delete của dịch vụ danh mục vá cache. Trả về: không (xUnit). Tác dụng phụ: đọc tệp mã nguồn dịch vụ.</summary>
    /// <param name="module">Tên module (= tên assembly), vd <c>App.Modules.PMS</c>.</param>
    /// <param name="entity">Tên entity danh mục, vd <c>GuestClass</c>.</param>
    [Theory]
    [MemberData(nameof(Catalogs))]
    public void MutationDanhMuc_PhaiDiQuaCategoryCache(string module, string entity) => CatalogMutationCacheRules.AssertMutationsGoThroughCache(module, entity);

    /// <summary>Hàm làm gì: chống gate mù — phải dò được ít nhất một danh mục (PMS đã có <c>GuestClass</c>). Trả về: không (xUnit).</summary>
    [Fact]
    public void DoDuocItNhatMotDanhMuc() => Catalogs().Should().NotBeEmpty("không dò được entity [CategorySql] nào thì phép kiểm trên vô nghĩa (xanh giả)");
}
