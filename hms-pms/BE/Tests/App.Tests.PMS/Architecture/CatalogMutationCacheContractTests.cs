using System.Reflection;
using System.Text.RegularExpressions;
using PTCore.Domain.Core;
using PTCore.Tests.Framework;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Hợp đồng "mutation danh mục phải đi qua cache" (R51) cho danh mục DÙNG CHUNG của PHẦN MỀM PMS: MỌI entity gắn <c>[CategorySql]</c> trong module <c>App.Modules.PMS</c> phải có <c>{Entity}Service</c> mà Create / Edit / Delete gọi
/// <c>ICategoryCacheService.ExecuteAsync(ECacheAction.…)</c> — không thì <c>CatalogVersion</c> không bump và tab khác giữ danh mục cũ. Luật ở <see cref="CatalogMutationCacheRules"/> (lõi, gọi lại từ dự án).
/// Danh sách entity DÒ TỰ ĐỘNG theo <c>[CategorySql]</c> (không khai tay — module sau thêm danh mục là được canh ngay).
/// <para>Từ A-97 (2026-11-26) sáu danh mục MOD-01 theo khách sạn nên PMS có thể KHÔNG còn danh mục nào: tập rỗng là hợp lệ. Chống gate mù bằng hai ca khác: phép dò được chứng minh trên danh mục THẬT của lõi, và mọi entity PMS được đăng ký / tiêm cache danh mục
/// phải nằm trong tập dò được (thêm cache mà quên <c>[CategorySql]</c> ⇒ đỏ, không lọt qua luật mutation).</para>
/// </summary>
public sealed class CatalogMutationCacheContractTests
{
    /// <summary>Kiểu dùng cache danh mục của lõi: đối số kiểu là entity được cache (tên đầy đủ hoặc tên ngắn).</summary>
    private static readonly Regex CacheUse = new(@"\b(?:ICategoryCacheService|CategoryCacheService|AddOperationalCategoryCache)\s*<\s*(?:[\w.]+\.)?(\w+)\s*>", RegexOptions.Compiled);

    private static Assembly ModuleAssembly => typeof(App.Modules.PMS.PmsModule).Assembly;

    /// <summary>Hàm làm gì: lọc các lớp cụ thể gắn <c>[CategorySql]</c>. Tham số: <paramref name="types"/> — tập kiểu cần dò. Trả về: các entity danh mục. Tác dụng phụ: không (phản chiếu).</summary>
    /// <param name="types">Tập kiểu cần dò.</param>
    /// <returns>Entity danh mục tìm được.</returns>
    private static List<Type> FindCatalogs(IEnumerable<Type> types)
        => types.Where(t => t.IsClass && !t.IsAbstract && t.GetCustomAttribute<CategorySqlAttribute>() is not null).ToList();

    /// <summary>Hàm làm gì: tên các entity xuất hiện làm đối số của cache danh mục trong MỘT tệp nguồn, bỏ dòng chú thích. Tham số: <paramref name="source"/> — nội dung tệp. Trả về: tên entity (có thể lặp). Tác dụng phụ: không.</summary>
    /// <param name="source">Nội dung tệp .cs.</param>
    /// <returns>Tên entity được cache.</returns>
    private static List<string> FindCachedNames(string source)
        => source.Split('\n')
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .SelectMany(line => CacheUse.Matches(line).Select(m => m.Groups[1].Value))
            .ToList();

    /// <summary>Hàm làm gì: kiểm Create / Edit / Delete (và Batch*) của dịch vụ MỌI danh mục dò được vá cache. Trả về: không (xUnit). Tác dụng phụ: đọc tệp mã nguồn dịch vụ.</summary>
    [Fact]
    public void MutationDanhMuc_PhaiDiQuaCategoryCache()
    {
        foreach (var entity in FindCatalogs(ModuleAssembly.GetTypes()))
            CatalogMutationCacheRules.AssertMutationsGoThroughCache(ModuleAssembly.GetName().Name!, entity.Name);
    }

    /// <summary>Hàm làm gì: chống gate mù — phép dò <c>[CategorySql]</c> phải thấy danh mục thật của module Category ở lõi. Trả về: không (xUnit).</summary>
    [Fact]
    public void PhepDo_ThayDanhMucThatCuaLoi_KhongMu()
        => FindCatalogs(typeof(PTCore.Modules.Category.Domain.City).Assembly.GetTypes()).Select(t => t.Name)
            .Should().Contain("City", "không dò được entity [CategorySql] nào ở assembly chắc chắn có thì phép kiểm mutation vô nghĩa (xanh giả)");

    /// <summary>Hàm làm gì: mọi entity của PMS được đăng ký / tiêm cache danh mục phải gắn <c>[CategorySql]</c> (để luật mutation canh nó). Trả về: không (xUnit). Tác dụng phụ: đọc mọi tệp .cs của module PMS.</summary>
    [Fact]
    public void EntityDuocCache_PhaiGanCategorySql()
    {
        var domain = ModuleAssembly.GetTypes().Where(t => t.Namespace == typeof(App.Modules.PMS.Domain.GuestClass).Namespace).Select(t => t.Name).ToHashSet();
        var catalogs = FindCatalogs(ModuleAssembly.GetTypes()).Select(t => t.Name).ToHashSet();
        var files = Directory.EnumerateFiles(Path.Combine(RepoPaths.Modules, "App.Modules.PMS"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        files.Should().NotBeEmpty("không đọc được mã nguồn module thì phép kiểm vô nghĩa");

        var offenders = files
            .SelectMany(f => FindCachedNames(File.ReadAllText(f)).Where(n => domain.Contains(n) && !catalogs.Contains(n)).Select(n => $"{Path.GetFileName(f)}: {n}"))
            .ToList();

        offenders.Should().BeEmpty("entity được cache danh mục phải gắn [CategorySql] (entity theo khách sạn thì KHÔNG được cache — A-84 mục 4)");
    }

    /// <summary>Hàm làm gì: đột biến thử — bộ quét thấy cả ba cách dùng cache (đăng ký, tiêm, tên đầy đủ) và bỏ qua dòng chú thích. Trả về: không (xUnit).</summary>
    [Fact]
    public void BoQuetCache_ThayDangKyVaTiem_BoQuaChuThich()
    {
        const string source = """
            services.AddRoleService<ICategoryCacheService<Payment>, CategoryCacheService<Payment>>(RepositoryRole.Operational);
            private readonly ICategoryCacheService<App.Modules.PMS.Domain.Zone> _cache;
            /// ICategoryCacheService<Hotel> chỉ nhắc trong chú thích
                // AddOperationalCategoryCache<Floor>(services);
            """;

        FindCachedNames(source).Should().Equal("Payment", "Payment", "Zone");
    }
}
