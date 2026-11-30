using System.Reflection;
using System.Text.RegularExpressions;
using App.Api.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using App.Modules.PMS;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// GATE KIẾN TRÚC của H1 (A-82 mục 8 + điểm dễ thủng d; A-84): chặn module SAU quên phạm vi khách sạn.
/// <list type="number">
/// <item>MỌI entity của module có thuộc tính <c>HotelId</c> phải cài ĐÚNG dạng — <c>int</c> ⇒ <see cref="IHotelScoped"/>, <c>int?</c> ⇒ <see cref="ISharedOrHotelScoped"/>.</item>
/// <item>Repository của entity đó PHẢI kế thừa <see cref="HotelScopedRepository{T, TRepo}"/>.</item>
/// <item>Repository có phạm vi (QUÉT MỌI TỆP khai lớp, kể cả <c>partial</c>) KHÔNG được tự đụng <c>_context</c> / <c>FromSql</c> / <c>Database()</c> / <c>UnitOfWork</c> / <c>IgnoreQueryFilters</c> (đi vòng phạm vi) — truy vấn riêng bắt đầu từ <c>ScopedQueryAsync</c>; dòng đã rà tay ghi <c>// hotel-scope-ok: lý do</c>.</item>
/// <item>MỌI dịch vụ / controller (<c>Application/**</c> + <c>Controllers/**</c>, không xét có nhắc tên entity hay không) KHÔNG tiêm <c>IPmsDbContext</c> / <c>IDbContext</c>, không gọi <c>Database()</c> / <c>UnitOfWork.SaveEntitiesAsync()</c> / <c>IgnoreQueryFilters</c> / <c>ExecuteUpdate|Delete</c> / SQL thô / <c>PermitSharedWrites</c> (A-84 mục 6; vòng ba mục 1).</item>
/// <item>Entity có phạm vi KHÔNG gắn <c>[CategorySql]</c> và KHÔNG dùng <c>ICategoryCacheService&lt;T&gt;</c> / <c>AddOperationalCategoryCache&lt;T&gt;</c>: cache danh mục của lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo (A-84 mục 3).</item>
/// <item><c>IgnoreQueryFilters</c> chỉ được có trong lớp nền <c>HotelScope</c> (gỡ được bộ lọc trung tâm); <c>OperationalContext</c> phải kế thừa <see cref="HotelScopedDbContext"/> và gọi <c>ApplyHotelScope</c> CUỐI <c>OnModelCreating</c>.</item>
/// </list>
/// </summary>
public sealed class HotelScopeArchitectureTests
{
    private static readonly Assembly ModuleAssembly = typeof(PmsModule).Assembly;

    /// <summary>
    /// Mô hình CHỈ ĐỌC (luật B1–B2) đã có cột <c>HotelId</c> từ trước H1 — module chủ (MOD-06 / 13) chưa sinh, hiện chỉ để catalog MOD-01 ĐẾM tham chiếu (không controller, không dịch vụ). Khi module chủ sinh,
    /// nó PHẢI chuyển sang <see cref="IHotelScoped"/> + <see cref="HotelScopedRepository{T, TRepo}"/> và gỡ mục ở đây (test <see cref="DanhSachNo_KhongCoMucThua"/> đỏ nếu quên gỡ).
    /// Lưu ý cho module chủ: đếm tham chiếu của danh mục dùng chung đếm TOÀN hệ thống (BR-M01-015) — sau khi có phạm vi, hàm đếm đó cần đường đếm tường minh liên khách sạn.
    /// </summary>
    private static readonly Dictionary<Type, string> OutstandingReadOnlyModels = new()
    {
        [typeof(Complaint)] = "MOD-13 (khiếu nại) — mô hình chỉ đọc để đếm Complaint.ComplaintCategoryId; module Khiếu nại chưa sinh",
    };

    /// <summary>Mẫu truy cập ĐI VÒNG phạm vi trong tệp nguồn repository có phạm vi.</summary>
    private static readonly Regex Bypass = new(@"\b_context\b|\bDatabase\s*\(\s*\)|\bFromSql|\bExecuteSql|\bSqlQuery|\bUnitOfWork\b|\bIgnoreQueryFilters\b", RegexOptions.Compiled);

    /// <summary>
    /// Mẫu dịch vụ (Application) / controller đi vòng phạm vi: tiêm <c>IPmsDbContext</c> hoặc <c>IDbContext</c> (cửa hẹp <c>Set&lt;T&gt;()</c>, kể cả bản có khoá), <c>Database()</c> / <c>.Database</c>, lưu qua <c>UnitOfWork</c>, gỡ bộ lọc,
    /// lệnh ghi hàng loạt / SQL thô (<c>ExecuteUpdate</c> · <c>ExecuteDelete</c> · <c>ExecuteSql</c> · <c>FromSql</c> · <c>SqlQuery</c>) — và <c>PermitSharedWrites</c> / <c>IsSharedWritePermitted</c> (công khai trên <c>IHotelContext</c> nhưng CHỈ lớp repository / DbContext có phạm vi được gọi).
    /// Quét MỌI tệp ở <c>Application/**</c> + <c>Controllers/**</c> — KHÔNG phụ thuộc tệp có nhắc tên entity hay không (A-84 vòng ba mục 1: dịch vụ viết <c>_db.Reservations</c> số nhiều từng lọt).
    /// </summary>
    private static readonly Regex ServiceBypass = new(
        @"\bIPmsDbContext\b|\bIDbContext\b|\bDatabase\s*\(|\.Database\b|\bUnitOfWork\s*\.\s*SaveEntitiesAsync|\bIgnoreQueryFilters\b|\bExecuteUpdate(?:Async)?\b|\bExecuteDelete(?:Async)?\b|\bExecuteSql|\bFromSql|\bSqlQuery|\bPermitSharedWrites\b|\bIsSharedWritePermitted\b",
        RegexOptions.Compiled);

    private const string Marker = "hotel-scope-ok:";

    /// <summary>Gốc mã nguồn module PMS (<c>BE/Modules/App.Modules.PMS</c>).</summary>
    private static string ModuleRoot => Path.Combine(RepoPaths.Modules, "App.Modules.PMS");

    /// <summary>(đường dẫn tương đối dấu <c>/</c>, nội dung) mọi tệp .cs của module (bỏ bin / obj).</summary>
    private static List<(string Rel, string Text)> ModuleSources()
    {
        Directory.Exists(ModuleRoot).Should().BeTrue("không thấy thư mục module — gate sẽ xanh giả");
        return Directory.EnumerateFiles(ModuleRoot, "*.cs", SearchOption.AllDirectories)
            .Select(f => (Rel: Path.GetRelativePath(ModuleRoot, f).Replace('\\', '/'), Text: File.ReadAllText(f)))
            .Where(f => !f.Rel.StartsWith("obj/", StringComparison.Ordinal) && !f.Rel.StartsWith("bin/", StringComparison.Ordinal))
            .ToList();
    }

    // ═══ bộ kiểm dùng chung (chạy cả trên mẫu giả để chứng minh bắt được) ═══════════════════════════

    /// <summary>Entity (lớp cụ thể là <c>IAggregateRoot</c> hoặc nằm trong namespace Domain) có thuộc tính công khai <c>HotelId</c>.</summary>
    private static bool IsEntityWithHotelId(Type t)
        => t is { IsClass: true, IsAbstract: false }
           && t.GetProperty("HotelId", BindingFlags.Public | BindingFlags.Instance) is not null
           && (typeof(IAggregateRoot).IsAssignableFrom(t) || t.Namespace?.StartsWith("App.Modules.PMS.Domain", StringComparison.Ordinal) == true);

    /// <summary>Entity mà repository (lớp cụ thể kế thừa <c>EntityBaseRepository&lt;X&gt;</c>) phục vụ; null nếu không phải repository.</summary>
    private static Type? EntityServedBy(Type repository)
    {
        if (repository is not { IsClass: true, IsAbstract: false }) return null;
        for (var t = repository.BaseType; t is not null; t = t.BaseType)
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(EntityBaseRepository<>)) return t.GetGenericArguments()[0];
        return null;
    }

    private static bool IsHotelScopedRepository(Type repository)
    {
        for (var t = repository.BaseType; t is not null; t = t.BaseType)
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(HotelScopedRepository<,>)) return true;
        return false;
    }

    /// <summary>Hàm làm gì: tìm vi phạm quy tắc 1 + 2 trong tập kiểu đã cho. Trả về: (kiểu vi phạm, mô tả).</summary>
    private static List<(Type Type, string Problem)> FindEntityViolations(IReadOnlyCollection<Type> types)
    {
        var result = new List<(Type, string)>();
        var repositories = types.Select(t => (Repo: t, Entity: EntityServedBy(t))).Where(x => x.Entity is not null).ToList();
        foreach (var entity in types.Where(IsEntityWithHotelId))
        {
            var property = entity.GetProperty("HotelId", BindingFlags.Public | BindingFlags.Instance)!;
            var plain = typeof(IHotelScoped).IsAssignableFrom(entity);
            var shared = typeof(ISharedOrHotelScoped).IsAssignableFrom(entity);
            if (property.PropertyType == typeof(int) && !(plain && !shared))
                result.Add((entity, "HotelId là int nhưng entity không cài (đúng) IHotelScoped"));
            else if (property.PropertyType == typeof(int?) && !(shared && !plain))
                result.Add((entity, "HotelId là int? nhưng entity không cài (đúng) ISharedOrHotelScoped"));
            else if (property.PropertyType != typeof(int) && property.PropertyType != typeof(int?))
                result.Add((entity, $"HotelId có kiểu {property.PropertyType.Name} — phải là int hoặc int?"));

            foreach (var repo in repositories.Where(x => x.Entity == entity).Select(x => x.Repo).Where(r => !IsHotelScopedRepository(r)))
                result.Add((entity, $"repository {repo.Name} không kế thừa HotelScopedRepository<,> (đọc / ghi KHÔNG lọc khách sạn)"));
        }
        return result;
    }

    /// <summary>Hàm làm gì: trả số dòng (1-based) trong <paramref name="source"/> đi vòng phạm vi (theo <paramref name="pattern"/>, mặc định mẫu của repository) mà không có dấu <c>// hotel-scope-ok:</c>.</summary>
    internal static List<int> FindBypassLines(string source, Regex? pattern = null)
    {
        pattern ??= Bypass;
        var lines = source.Split('\n');
        var hits = new List<int>();
        for (var i = 0; i < lines.Length; i++)
        {
            var code = lines[i];
            if (code.Contains(Marker, StringComparison.Ordinal)) continue;
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0) code = code[..comment];
            if (pattern.IsMatch(code)) hits.Add(i + 1);
        }
        return hits;
    }

    /// <summary>
    /// Hàm làm gì: tìm lời gọi <c>ExistsInSameHotelAsync(…)</c> dùng như CÂU LỆNH TRẦN (dòng bắt đầu bằng <c>[await] biểu_thức.ExistsInSameHotelAsync(</c>): kết quả <c>bool</c> bị BỎ — nên Id khác khách sạn thì ném 403 nhưng Id KHÔNG TỒN TẠI lọt âm thầm.
    /// Dùng <c>RequireSameHotelAsync</c> (ném cả hai trường hợp) hoặc gán / <c>if</c> / <c>return</c> kết quả. Tham số: <paramref name="source"/> — nội dung tệp. Trả về: số dòng (1-based). Chỉ nhận câu lệnh MỘT dòng (chú thích bỏ qua).
    /// </summary>
    internal static List<int> FindBareExistsInSameHotelCalls(string source)
    {
        var bare = new Regex(@"^\s*(?:await\s+)?[A-Za-z_][\w.]*\s*\.\s*ExistsInSameHotelAsync\s*\(", RegexOptions.Compiled);
        var lines = source.Split('\n');
        var hits = new List<int>();
        for (var i = 0; i < lines.Length; i++)
        {
            var code = lines[i];
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0) code = code[..comment];
            if (bare.IsMatch(code)) hits.Add(i + 1);
        }
        return hits;
    }

    /// <summary>Hàm làm gì: trả số dòng (1-based) dùng <c>ICategoryCacheService&lt;X&gt;</c> hoặc <c>AddOperationalCategoryCache&lt;X&gt;</c> với X thuộc <paramref name="scopedNames"/> (bỏ dòng chú thích thuần).</summary>
    internal static List<int> FindCategoryCacheUses(string source, IEnumerable<string> scopedNames)
    {
        var names = string.Join('|', scopedNames.Select(Regex.Escape));
        if (names.Length == 0) return [];
        var pattern = new Regex($@"\b(?:ICategoryCacheService|CategoryCacheService|AddOperationalCategoryCache)\s*<\s*(?:[\w.]+\.)?(?:{names})\s*>");
        var lines = source.Split('\n');
        var hits = new List<int>();
        for (var i = 0; i < lines.Length; i++)
        {
            var code = lines[i];
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0) code = code[..comment];
            if (pattern.IsMatch(code)) hits.Add(i + 1);
        }
        return hits;
    }

    // ═══ mẫu giả để chứng minh bộ kiểm bắt được ═══════════════════════════════════════════════════

    private sealed class BadNoInterface : IAggregateRoot { public int HotelId { get; set; } }
    private sealed class BadNullableNoInterface : IAggregateRoot { public int? HotelId { get; set; } }
    private sealed class BadIntButSharedInterface : IAggregateRoot, ISharedOrHotelScoped { int? ISharedOrHotelScoped.HotelId { get; set; } public int HotelId { get; set; } }
    private sealed class GoodEntity : IHotelScoped, IAggregateRoot { public int HotelId { get; set; } }
    private sealed class GoodShared : ISharedOrHotelScoped, IAggregateRoot { public int? HotelId { get; set; } }
    private sealed class PlainNoHotel : IAggregateRoot { public int Id { get; set; } }

    private sealed class UnscopedRepoOfGood : EntityBaseRepository<GoodEntity>
    {
        public UnscopedRepoOfGood() : base(null!, null!) { }
    }

    // ═══ GATE THẬT trên assembly module ═════════════════════════════════════════════════════════════

    [Fact]
    public void BoKiem_BatDuocEntityThieuGiaoDien_VaRepositoryKhongCoPhamVi()
    {
        var violations = FindEntityViolations([typeof(BadNoInterface), typeof(BadNullableNoInterface), typeof(BadIntButSharedInterface), typeof(GoodEntity), typeof(GoodShared), typeof(PlainNoHotel), typeof(UnscopedRepoOfGood)]);

        var byType = violations.Select(v => v.Type).ToList();
        byType.Should().Contain([typeof(BadNoInterface), typeof(BadNullableNoInterface), typeof(BadIntButSharedInterface)]);
        violations.Should().Contain(v => v.Type == typeof(GoodEntity) && v.Problem.Contains("UnscopedRepoOfGood"), "entity đúng giao diện nhưng repository không kế thừa HotelScopedRepository cũng phải bị bắt");
        byType.Should().NotContain(typeof(GoodShared)).And.NotContain(typeof(PlainNoHotel));
    }

    [Fact]
    public void BoQuetMa_BatTruyCapDiVongPhamVi_BoQuaDongDaRaTay()
    {
        const string source = """
            public class XRepository : HotelScopedRepository<X, IXRepository>
            {
                public Task<int> A() => _context.Set<X>().CountAsync();
                public Task<int> B() => Task.FromResult(0); // _context nhắc trong chú thích thì không tính
                public void C() => _context.Database.ExecuteSqlRaw("x");
                public void D() => Database().ExecuteSqlRaw("x");
                public void E() => _context.Set<X>().Add(null!); // hotel-scope-ok: dòng đã rà tay
                public Task F() => UnitOfWork.SaveEntitiesAsync();
                public IQueryable<X> G() => _context.Set<X>().FromSqlRaw("select 1");
            }
            """;

        FindBypassLines(source).Should().Equal(3, 5, 6, 8, 9);
    }

    [Fact]
    public void MoiEntityCoHotelId_CaiDungGiaoDien_VaRepositoryKeThuaHotelScopedRepository()
    {
        var types = ModuleAssembly.GetTypes();
        types.Count(IsEntityWithHotelId).Should().BeGreaterThanOrEqualTo(OutstandingReadOnlyModels.Count, "bộ quét phải thấy các mô hình chỉ đọc đã biết — thấy ít hơn nghĩa là bộ quét hỏng (xanh giả)");

        var offenders = FindEntityViolations(types)
            .Where(v => !OutstandingReadOnlyModels.ContainsKey(v.Type))
            .Select(v => $"{v.Type.FullName}: {v.Problem}")
            .ToList();

        offenders.Should().BeEmpty("entity có cột HotelId phải cài IHotelScoped / ISharedOrHotelScoped và repository kế thừa HotelScopedRepository<,> (A-82 mục 8)");
    }

    [Fact]
    public void DanhSachNo_KhongCoMucThua()
    {
        var violating = FindEntityViolations(ModuleAssembly.GetTypes()).Select(v => v.Type).ToHashSet();
        var stale = OutstandingReadOnlyModels.Keys.Where(k => !violating.Contains(k)).Select(k => k.Name).ToList();

        stale.Should().BeEmpty("mô hình đã chuyển sang phạm vi khách sạn thì GỠ khỏi danh sách nợ (nếu không, entity cùng tên sau này sẽ lọt)");
        OutstandingReadOnlyModels.Values.Should().OnlyContain(reason => reason.Length > 20);
    }

    [Fact]
    public void RepositoryCoPhamVi_KhongDiVongBangContextTho_QuetMoiTepKhaiLop()
    {
        var sources = ModuleSources();
        var offenders = new List<string>();
        foreach (var repository in ModuleAssembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && IsHotelScopedRepository(t)))
        {
            // MỌI tệp khai lớp (kể cả partial nằm ở tệp khác tên), không chỉ {Tên}.cs
            var declaring = sources.Where(s => Regex.IsMatch(s.Text, $@"\bclass\s+{Regex.Escape(repository.Name)}\b")).ToList();
            if (declaring.Count == 0) { offenders.Add($"{repository.Name}: không thấy tệp nguồn khai lớp để quét"); continue; }
            foreach (var (rel, text) in declaring)
                foreach (var line in FindBypassLines(text))
                    offenders.Add($"{rel}:{line} đi vòng phạm vi (dùng ScopedQueryAsync hoặc ghi // hotel-scope-ok: lý do)");
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void BoQuetPartial_ThayLopKhaiBaoONhieuTep()
    {
        const string partA = "public partial class XRepository : HotelScopedRepository<X, IX> { }";
        const string partB = "public partial class XRepository { Task F() => _context.Set<X>().ToListAsync(); }";
        var files = new[] { ("A.cs", partA), ("XRepository.Extra.cs", partB) };

        files.Where(f => Regex.IsMatch(f.Item2, @"\bclass\s+XRepository\b")).SelectMany(f => FindBypassLines(f.Item2)).Should().Equal([1], "tệp phần phụ khai partial ở tệp khác tên cũng phải bị quét");
    }

    [Fact]
    public void MoiDichVuVaController_KhongDiVongRepository_TiemDbContext_SqlTho_PermitSharedWrites()
    {
        // KHÔNG còn điều kiện «tệp nhắc tên entity có phạm vi» (có thể lách bằng _db.Reservations số nhiều): quét MỌI tệp Application/** + Controllers/** (bỏ Application/HotelScope — hạ tầng H1).
        var scanned = ModuleSources()
            .Where(s => (s.Rel.StartsWith("Application/", StringComparison.Ordinal) && !s.Rel.StartsWith("Application/HotelScope/", StringComparison.Ordinal)) || s.Rel.StartsWith("Controllers/", StringComparison.Ordinal))
            .ToList();
        scanned.Count.Should().BeGreaterThan(10, "bộ quét phải thấy các dịch vụ / controller đã có — ít hơn nghĩa là bộ quét hỏng (xanh giả)");

        var offenders = scanned
            .SelectMany(s => FindBypassLines(s.Text, ServiceBypass).Select(line => $"{s.Rel}:{line} đi vòng repository có phạm vi (IPmsDbContext / IDbContext / Database / UnitOfWork / IgnoreQueryFilters / ExecuteUpdate|Delete / SQL thô / PermitSharedWrites) — ghi // hotel-scope-ok: lý do nếu đã rà tay"))
            .ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void PermitSharedWrites_ChiLopRepositoryVaDbContextCoPhamViDuocGoi()
    {
        // IHotelContext.PermitSharedWrites là công khai (repository ở Persistence gọi) — mọi nơi khác ngoài thư mục HotelScope (định nghĩa + lớp nền) KHÔNG được nhắc tới, kể cả repository thường.
        var offenders = ModuleSources()
            .Where(s => !s.Rel.Contains("/HotelScope/", StringComparison.Ordinal))
            .SelectMany(s => FindBypassLines(s.Text, new Regex(@"\bPermitSharedWrites\b|\bIsSharedWritePermitted\b")).Select(line => $"{s.Rel}:{line}"))
            .ToList();

        offenders.Should().BeEmpty("chỉ HotelScopedRepository / HotelScopedDbContext (và định nghĩa) được gọi — dịch vụ tự mở quyền ghi mẫu chung sẽ lách chặn mặc định");
    }

    [Fact]
    public void BoQuetDichVu_BatTiemDbContext_SqlTho_VaPermitSharedWrites_KhongBatChuThich()
    {
        const string source = """
            public class XService
            {
                private readonly IPmsDbContext _db;
                private readonly IDbContext _any;
                public Task A() => _repo.UnitOfWork.SaveEntitiesAsync();
                public void B() => _repo.Database().ExecuteSqlRaw("x");
                public IQueryable<R> C() => _db.Reservations.Where(x => x.Status == 1);
                public Task D() => _db.Set<R>().ExecuteUpdateAsync(s => s);
                public Task E() => _db.Set<R>().ExecuteDeleteAsync();
                public void F() => _hotel.PermitSharedWrites(typeof(R));
                public string G() => _db.Database.GetConnectionString();
                public Task H() => _repo.GetByIdAsync(1);   // IPmsDbContext chỉ nhắc trong chú thích
                public IQueryable<X> I() => _repo.Query().IgnoreQueryFilters(); // hotel-scope-ok: đã rà tay
            }
            """;

        // dòng 3 IPmsDbContext · 4 IDbContext · 5 UnitOfWork · 6 Database() · 7 chỉ có _db.Reservations (KHÔNG trúng mẫu riêng — tiêm IPmsDbContext ở dòng 3 là chỗ bị bắt) · 8 ExecuteUpdate · 9 ExecuteDelete · 10 PermitSharedWrites · 11 .Database
        FindBypassLines(source, ServiceBypass).Should().Equal(3, 4, 5, 6, 8, 9, 10, 11);
    }

    [Fact]
    public void DichVuVietDbSetSoNhieuNhungKhongNhacTenEntity_VanBiBatQuaViecTiemDbContext()
    {
        // ca review nêu: dịch vụ chỉ viết «_db.Reservations» (số nhiều) không chứa «Reservation» / «IReservationRepository» — bộ quét cũ bỏ qua. Nay bộ quét không xét tên entity.
        const string source = """
            public sealed class ReportService(IPmsDbContext db)
            {
                public Task<int> Count() => db.Reservations.CountAsync();
            }
            """;

        FindBypassLines(source, ServiceBypass).Should().Equal(1);
        Regex.IsMatch(source, @"\bReservation\b|\bIReservationRepository\b").Should().BeFalse("đây đúng là kiểu tệp mà điều kiện «nhắc tên entity» cũ để lọt");
    }

    [Fact]
    public void EntityCoPhamVi_KhongGanCategorySql_VaKhongDungCacheDanhMuc()
    {
        // Cache danh mục của lõi (ICategoryCacheService<T>) khoá theo TÊN KIỂU và dùng chung mọi khách sạn: entity theo khách sạn qua đó sẽ lộ dữ liệu chéo (A-84 mục 3).
        var entities = ModuleAssembly.GetTypes().Where(IsEntityWithHotelId).ToList();
        entities.Should().NotBeEmpty("bộ quét phải thấy entity có HotelId — thấy rỗng nghĩa là bộ quét hỏng");

        var withAttribute = entities.Where(t => t.GetCustomAttribute<CategorySqlAttribute>() is not null).Select(t => t.FullName).ToList();
        withAttribute.Should().BeEmpty("entity theo khách sạn KHÔNG được gắn [CategorySql] (⇒ categoryData dùng chung mọi khách sạn); nạp ô chọn theo khách sạn qua API có phạm vi: dịch vụ → repository có phạm vi (GetAll / Search) rồi trả DTO nhỏ");

        var names = entities.Select(t => t.Name).ToList();
        var offenders = ModuleSources()
            .SelectMany(s => FindCategoryCacheUses(s.Text, names).Select(line => $"{s.Rel}:{line}"))
            .ToList();
        offenders.Should().BeEmpty("entity theo khách sạn KHÔNG được dùng ICategoryCacheService<T> / AddOperationalCategoryCache<T> — cache theo tên kiểu, mọi khách sạn dùng chung");
    }

    [Fact]
    public void BoQuetCache_BatKieuCoPhamVi_KhongBatKieuDungChung()
    {
        const string source = """
            services.AddOperationalCategoryCache<Reservation>(services);
            private readonly ICategoryCacheService<Reservation> _a;
            private readonly ICategoryCacheService<GuestClass> _shared;
            // ICategoryCacheService<Reservation> nhắc trong chú thích thì không tính
            services.AddRoleService<ICategoryCacheService<App.Modules.PMS.Domain.Reservation>, CategoryCacheService<App.Modules.PMS.Domain.Reservation>>(role);
            """;

        FindCategoryCacheUses(source, ["Reservation"]).Should().Equal(1, 2, 5);
    }

    [Fact]
    public void ExistsInSameHotelAsync_KhongDuocGoiNhuCauLenhTran_BoQuaKetQua()
    {
        // Bản bool PHẢI được dùng kết quả; bỏ qua ⇒ tham chiếu Id không tồn tại lọt âm thầm (chỉ khách sạn khác mới ném). Quét MỌI tệp module (trừ thư mục HotelScope — định nghĩa + tài liệu).
        var offenders = ModuleSources()
            .Where(s => !s.Rel.Contains("/HotelScope/", StringComparison.Ordinal))
            .SelectMany(s => FindBareExistsInSameHotelCalls(s.Text).Select(line => $"{s.Rel}:{line}"))
            .ToList();

        offenders.Should().BeEmpty("dùng RequireSameHotelAsync (ném cả «khác khách sạn» lẫn «không tồn tại») hoặc dùng kết quả bool của ExistsInSameHotelAsync");
    }

    [Fact]
    public void BoQuetExistsTran_BatCauLenhTran_KhongBatGanIfReturnVaChuThich()
    {
        const string source = """
            public async Task Create()
            {
                await _customers.ExistsInSameHotelAsync(command.CustomerId, ct);
                _customers.ExistsInSameHotelAsync(command.CustomerId);
                var ok = await _customers.ExistsInSameHotelAsync(command.CustomerId, ct);
                if (!await _customers.ExistsInSameHotelAsync(command.CustomerId, ct)) return;
                _ = await _customers.ExistsInSameHotelAsync(command.CustomerId, ct);
                return await _customers.ExistsInSameHotelAsync(command.CustomerId, ct);
                await _customers.RequireSameHotelAsync(command.CustomerId, ct);
                // await _customers.ExistsInSameHotelAsync(command.CustomerId, ct);
                var all = await Task.WhenAll(_a.ExistsInSameHotelAsync(1), _b.ExistsInSameHotelAsync(2));
            }
            """;

        FindBareExistsInSameHotelCalls(source).Should().Equal(3, 4);
    }

    [Fact]
    public void IgnoreQueryFilters_ChiCoTrongLopNenHotelScope()
    {
        var offenders = ModuleSources()
            .Where(s => !s.Rel.StartsWith("Persistence/HotelScope/", StringComparison.Ordinal))
            .SelectMany(s => FindBypassLines(s.Text, new Regex(@"\bIgnoreQueryFilters\b")).Select(line => $"{s.Rel}:{line}"))
            .ToList();

        offenders.Should().BeEmpty("IgnoreQueryFilters gỡ bộ lọc trung tâm theo khách sạn — chỉ lớp nền HotelScope được dùng (thăm dò 403 và đọc chéo tường minh)");
    }

    // ═══ H1b — đường ghi HẸP cho khách sạn mới (K77 + bên nhận EV-18) ═══════════════════════════════════════════════
    // Gate dò mã nguồn của đường ghi chéo khách sạn KHÔNG có lối thoát bằng chú thích (khác `// hotel-scope-ok:` của các gate trên) và TỰ KIỂM bằng chuỗi nguồn giả (H1b vòng hai, minor 4):
    // (a) miễn trừ theo DANH SÁCH TỆP hạ tầng cụ thể, không miễn cả thư mục HotelScope · (b) cắt chú thích biết chuỗi · (c) quét entity đích trên TOÀN VĂN (generic xuống dòng / lồng nhau) · (d) quét cả App.Api.PMS và mọi module khác.

    /// <summary>BA tệp được gọi <c>AddForNewHotelAsync</c> (thêm tệp thứ ba <c>HotelDefaultsHotelCreatedHandler</c> — A-107, 2026-11-29): dịch vụ của module Hotel #7 (K77) và bên nhận EV-18 của MOD-11 (#24, F-11-01 R-11-01-3 — chạy ĐỒNG BỘ trong giao dịch K77; thêm 2026-11-26, A-95). Thêm người gọi nữa là quyết định bảo mật — phải qua review, không tự sửa gate.</summary>
    private static readonly string[] NewHotelWriteCallers = ["Application/HotelService.cs", "Application/NightAuditHotelCreatedHandler.cs", "Application/HotelDefaultsHotelCreatedHandler.cs"];

    /// <summary>Danh sách người gọi dạng chữ — dùng cho thông điệp mong đợi của các ca tự kiểm.</summary>
    private static string CallerList => string.Join(", ", NewHotelWriteCallers);

    /// <summary>Danh sách đích dạng chữ — dùng cho thông điệp mong đợi của các ca tự kiểm.</summary>
    private static string EntityList => string.Join(" / ", NewHotelWriteEntities);

    /// <summary>
    /// MƯỜI BẢY đích BỔ SUNG của bên nhận EV-18 thứ hai <c>HotelDefaultsHotelCreatedHandler</c> (A-107 — dev chốt 2026-11-29: khách sạn mới tự có bộ danh mục + cấu hình chuẩn): sáu danh mục MOD-01, khu vực / tầng, loại phòng, loại dịch vụ / dịch vụ / gán dịch vụ cấu hình, ca, nhóm đối tác / đối tác, mẫu / quy tắc thông báo.
    /// Cộng với <c>TaxAndServiceCharge</c> / <c>Warehouse</c> (đích có sẵn của K77; bên nhận này chỉ ghi phần BỔ SUNG) thành bộ đích của cặp. Thêm đích là quyết định bảo mật — phải qua review.
    /// </summary>
    private static readonly string[] DefaultsOnlyEntities =
    [
        "GuestClass", "Unit", "BookingStatus", "AdvancedNote", "ComplaintCategory", "Payment", "Zone", "Floor", "RoomType", "ServiceType", "Service", "HotelServiceBinding",
        "ShiftDefinition", "PartnerGroup", "Partner", "NotificationTemplate", "NotificationRule",
    ];

    /// <summary>BA entity được làm đích của <c>ICrossHotelWriteRepository&lt;T&gt;</c> và có repository <c>override AllowNewHotelWrites</c>: hai bảng K77 ghi cho khách sạn mới (PRD Hotel §5.4 bước 6, R-02-01-30 / 32) và <c>TimeSystem</c> do bên nhận EV-18 ghi (F-11-01 R-11-01-3). Thêm đích nữa cũng là quyết định bảo mật.</summary>
    private static readonly string[] NewHotelWriteEntities = ["TaxAndServiceCharge", "Warehouse", "TimeSystem", .. DefaultsOnlyEntities];

    /// <summary>Ba tệp repository (của <c>TaxAndServiceCharge</c> / <c>Warehouse</c> / <c>TimeSystem</c>) được <c>override AllowNewHotelWrites => true</c>.</summary>
    private static readonly string[] NewHotelWriteRepositoryFiles = ["Persistence/TaxAndServiceChargeRepository.cs", "Persistence/WarehouseRepository.cs", "Persistence/TimeSystemRepository.cs", .. DefaultsOnlyEntities.Select(e => $"Persistence/{e}Repository.cs")];

    /// <summary>
    /// DANH SÁCH TỆP hạ tầng H1 (đường dẫn tương đối của module PMS) được nhắc tới các từ khoá của đường ghi hẹp — KHÔNG miễn cả thư mục HotelScope: một tệp MỚI đặt vào thư mục đó (vd <c>Application/HotelScope/Evil.cs</c>) vẫn bị quét.
    /// Đổi tên / thêm tệp hạ tầng ⇒ gate đỏ ⇒ người sửa phải cập nhật danh sách này có chủ đích.
    /// </summary>
    private static readonly string[] HotelScopeInfraFiles =
    [
        "Domain/HotelScope/IHotelContext.cs",
        "Domain/HotelScope/NewHotelWriteLedger.cs",
        "Domain/HotelScope/NewHotelGrant.cs",
        "Application/HotelScope/HotelContext.cs",
        "Persistence/HotelScope/HotelScopedDbContext.cs",
        "Persistence/HotelScope/HotelScopedRepository.cs",
        "Persistence/HotelScope/ICrossHotelWriteRepository.cs",
    ];

    /// <summary>
    /// CẶP người gọi ↔ đích: mỗi người gọi (MỌI tệp khai lớp đó, kể cả tệp <c>partial</c>) CHỈ được nhắc entity / repository của đường ghi hẹp CỦA MÌNH — K77 (<c>HotelService</c>) không chạm <c>TimeSystem</c>; bên nhận EV-18 không chạm <c>TaxAndServiceCharge</c> / <c>Warehouse</c>.
    /// Không có cặp thì hai danh sách «người gọi» và «đích» rời nhau cho phép MỌI người gọi ghi MỌI đích. Thêm cặp / đích cho một người gọi là quyết định bảo mật — phải qua review.
    /// </summary>
    private static readonly (string CallerClass, string[] Entities)[] NewHotelWritePairs =
    [
        ("HotelService", ["TaxAndServiceCharge", "Warehouse"]),
        ("NightAuditHotelCreatedHandler", ["TimeSystem"]),
        ("HotelDefaultsHotelCreatedHandler", ["TaxAndServiceCharge", "Warehouse", .. DefaultsOnlyEntities]),   // A-107: bộ danh mục chuẩn của khách sạn MỚI — không chạm TimeSystem (bên nhận riêng)
    ];

    private const string ApiRelPrefix = "App.Api.PMS/";

    /// <summary>
    /// Hàm làm gì: bỏ chú thích C# (<c>//</c>, <c>/* */</c>) khỏi <paramref name="source"/> NHƯNG nhận biết chuỗi: <c>//</c> nằm trong chuỗi thường / nguyên văn (<c>@"…"</c>) / nội suy (<c>$"…"</c>) / chuỗi thô (<c>"""…"""</c>) / ký tự (<c>'"'</c>)
    /// KHÔNG phải chú thích — phần mã sau chuỗi vẫn được giữ. Nội dung chuỗi được GIỮ NGUYÊN (từ khoá trong chuỗi vẫn bị quét: bảo thủ). Mọi dấu xuống dòng được giữ nên số dòng không lệch. Tham số: <paramref name="source"/> — mã nguồn. Trả về: mã đã bỏ chú thích.
    /// </summary>
    internal static string StripComments(string source)
    {
        var sb = new System.Text.StringBuilder(source.Length);
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            var next = i + 1 < source.Length ? source[i + 1] : '\0';
            if (c == '/' && next == '/')
            {
                while (i < source.Length && source[i] != '\n') i++;   // giữ '\n' cho vòng sau
                continue;
            }
            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < source.Length && !(source[i] == '*' && i + 1 < source.Length && source[i + 1] == '/'))
                {
                    if (source[i] == '\n') sb.Append('\n');
                    i++;
                }
                i = Math.Min(i + 2, source.Length);
                sb.Append(' ');
                continue;
            }
            if (c == '\'')
            {
                sb.Append(c);
                i++;
                while (i < source.Length && source[i] != '\n')
                {
                    if (source[i] == '\\' && i + 1 < source.Length) { sb.Append(source[i]).Append(source[i + 1]); i += 2; continue; }
                    sb.Append(source[i]);
                    if (source[i++] == '\'') break;
                }
                continue;
            }
            if (c == '"')
            {
                var quotes = 1;
                while (i + quotes < source.Length && source[i + quotes] == '"') quotes++;
                var verbatim = (i > 0 && source[i - 1] == '@') || (i > 1 && source[i - 1] == '$' && source[i - 2] == '@');
                if (quotes >= 3 && !verbatim)
                {
                    // chuỗi thô: kết thúc ở cụm >= quotes dấu "
                    sb.Append('"', quotes);
                    i += quotes;
                    while (i < source.Length)
                    {
                        if (source[i] != '"') { sb.Append(source[i++]); continue; }
                        var run = 0;
                        while (i + run < source.Length && source[i + run] == '"') run++;
                        sb.Append('"', run);
                        i += run;
                        if (run >= quotes) break;
                    }
                    continue;
                }
                sb.Append(c);
                i++;
                if (verbatim)
                {
                    while (i < source.Length)
                    {
                        if (source[i] == '"')
                        {
                            if (i + 1 < source.Length && source[i + 1] == '"') { sb.Append("\"\""); i += 2; continue; }
                            sb.Append('"');
                            i++;
                            break;
                        }
                        sb.Append(source[i++]);
                    }
                    continue;
                }
                while (i < source.Length && source[i] != '\n')
                {
                    if (source[i] == '\\' && i + 1 < source.Length) { sb.Append(source[i]).Append(source[i + 1]); i += 2; continue; }
                    sb.Append(source[i]);
                    if (source[i++] == '"') break;
                }
                continue;
            }
            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    /// <summary>Số dòng (1-based) khớp <paramref name="pattern"/> sau khi bỏ chú thích biết chuỗi (<see cref="StripComments"/>) — KHÔNG nhận dấu <c>// hotel-scope-ok:</c> (gate bảo mật của đường ghi chéo khách sạn không có lối thoát bằng chú thích).</summary>
    internal static List<int> FindStrictLines(string source, Regex pattern)
    {
        var lines = StripComments(source).Split('\n');
        var hits = new List<int>();
        for (var i = 0; i < lines.Length; i++)
            if (pattern.IsMatch(lines[i])) hits.Add(i + 1);
        return hits;
    }

    /// <summary>
    /// Hàm làm gì: tìm MỌI chỗ nhắc <c>ICrossHotelWriteRepository</c> và entity đích của nó, quét trên TOÀN VĂN (đã bỏ chú thích) nên generic xuống dòng (<c>ICrossHotelWriteRepository&lt;\n Reservation&gt;</c>) vẫn bắt được; đối số lồng nhau / rỗng
    /// (<c>List&lt;Warehouse&gt;</c>, <c>typeof(ICrossHotelWriteRepository&lt;&gt;)</c>) cho đích «(…)» — không bao giờ nằm trong danh sách cho phép. Trả về: (số dòng 1-based, tên đích).
    /// </summary>
    internal static List<(int Line, string Target)> FindCrossWriteTargets(string source)
    {
        var code = StripComments(source);
        var result = new List<(int, string)>();
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(code, @"\bICrossHotelWriteRepository\b"))
        {
            var line = 1;
            for (var k = 0; k < m.Index; k++) if (code[k] == '\n') line++;
            var j = m.Index + m.Length;
            while (j < code.Length && char.IsWhiteSpace(code[j])) j++;
            var target = "(không có đối số kiểu)";
            if (j < code.Length && code[j] == '<')
            {
                var depth = 0;
                var end = j;
                for (; end < code.Length; end++)
                {
                    if (code[end] == '<') depth++;
                    else if (code[end] == '>' && --depth == 0) break;
                }
                var argument = code.Substring(j + 1, Math.Max(0, end - j - 1)).Trim();
                var simple = Regex.Match(argument, @"^(?:\w+\s*(?:\.|::)\s*)*(\w+)$");
                target = simple.Success ? simple.Groups[1].Value : $"({argument})";
            }
            result.Add((line, target));
        }
        return result;
    }

    private static bool IsRepositoryInterfaceFile(string rel) => Regex.IsMatch(rel, @"^Persistence/I[^/]*Repository\.cs$");

    /// <summary>
    /// Hàm làm gì: với tệp thuộc một người gọi của <see cref="NewHotelWritePairs"/> (đúng đường dẫn người gọi, hoặc tệp bất kỳ KHAI lớp đó), tìm chỗ nhắc entity / repository của đích KHÔNG thuộc cặp (quét sau khi bỏ chú thích, không có lối thoát bằng chú thích).
    /// Tham số: <paramref name="rel"/> — đường dẫn tương đối; <paramref name="text"/> — mã nguồn. Trả về: mô tả vi phạm.
    /// </summary>
    internal static List<string> FindNewHotelWritePairViolations(string rel, string text)
    {
        var offenders = new List<string>();
        var code = StripComments(text);
        foreach (var (caller, entities) in NewHotelWritePairs)
        {
            if (rel != $"Application/{caller}.cs" && !Regex.IsMatch(code, $@"\bclass\s+{caller}\b")) continue;
            foreach (var foreign in NewHotelWriteEntities.Except(entities))
                foreach (var name in new[] { foreign, $"I{foreign}Repository", $"{foreign}Repository" })
                    offenders.AddRange(FindStrictLines(text, new Regex($@"\b{name}\b")).Select(line => $"{rel}:{line} {caller} nhắc {name} — người gọi này chỉ được đường ghi hẹp của {string.Join(" / ", entities)}"));
        }
        return offenders;
    }

    /// <summary>
    /// Hàm làm gì: tìm chỗ dùng SAI đường ghi hẹp khách sạn mới. Quét MỌI tệp trừ <see cref="HotelScopeInfraFiles"/> (miễn theo DANH SÁCH TỆP): (a) <c>AddForNewHotelAsync</c> ngoài <see cref="NewHotelWriteCallers"/>; (b) chạm sổ (<c>NewHotelWrites</c> / <c>NewHotelWriteLedger</c> /
    /// <c>NewHotelGrant</c>) — chỉ hạ tầng H1; (e) người gọi nhắc đích của người gọi khác (<see cref="FindNewHotelWritePairViolations"/>); (c) <c>ICrossHotelWriteRepository</c> ngoài tệp giao diện repository (<c>Persistence/I*Repository.cs</c>), hoặc ở đó nhưng đích KHÁC <see cref="NewHotelWriteEntities"/>; (d) <c>AllowNewHotelWrites</c> ngoài <see cref="NewHotelWriteRepositoryFiles"/>.
    /// Tham số: <paramref name="sources"/> — (đường dẫn tương đối dấu <c>/</c> — module PMS tính từ gốc module, nơi khác có tiền tố tên thư mục, nội dung). Trả về: mô tả vi phạm.
    /// </summary>
    internal static List<string> FindNewHotelWriteMisuse(IEnumerable<(string Rel, string Text)> sources)
    {
        var offenders = new List<string>();
        foreach (var (rel, text) in sources.Where(s => !HotelScopeInfraFiles.Contains(s.Rel, StringComparer.Ordinal)))
        {
            offenders.AddRange(FindNewHotelWritePairViolations(rel, text));
            if (!NewHotelWriteCallers.Contains(rel, StringComparer.Ordinal))
                offenders.AddRange(FindStrictLines(text, new Regex(@"\bAddForNewHotelAsync\b")).Select(l => $"{rel}:{l} gọi AddForNewHotelAsync ngoài {string.Join(", ", NewHotelWriteCallers)}"));
            offenders.AddRange(FindStrictLines(text, new Regex(@"\bNewHotelWrites\b|\bNewHotelWriteLedger\b|\bNewHotelGrant\b")).Select(l => $"{rel}:{l} chạm sổ ghi hẹp khách sạn mới (chỉ hạ tầng HotelScope)"));
            if (!NewHotelWriteRepositoryFiles.Contains(rel, StringComparer.Ordinal))
                offenders.AddRange(FindStrictLines(text, new Regex(@"\bAllowNewHotelWrites\b")).Select(l => $"{rel}:{l} nhắc AllowNewHotelWrites ngoài repository của {string.Join(" / ", NewHotelWriteEntities)}"));

            var inInterface = IsRepositoryInterfaceFile(rel);
            foreach (var (line, target) in FindCrossWriteTargets(text))
            {
                if (!inInterface) offenders.Add($"{rel}:{line} nhắc ICrossHotelWriteRepository ngoài giao diện repository");
                else if (!NewHotelWriteEntities.Contains(target, StringComparer.Ordinal))
                    offenders.Add($"{rel}:{line} ICrossHotelWriteRepository<{target}> — đường ghi hẹp chỉ cho {string.Join(" / ", NewHotelWriteEntities)} (K77)");
            }
        }
        return offenders;
    }

    /// <summary>Hàm làm gì: tập nguồn của gate H1b — module PMS (đường dẫn tương đối từ gốc module), MỌI module khác dưới <c>BE/Modules</c> và host <c>App.Api.PMS</c> (tiền tố tên thư mục), bỏ bin / obj. Trả về: (đường dẫn tương đối, nội dung).</summary>
    private static List<(string Rel, string Text)> AllScannedSources()
    {
        var result = new List<(string, string)>();
        bool Skip(string rel) => rel.StartsWith("obj/", StringComparison.Ordinal) || rel.StartsWith("bin/", StringComparison.Ordinal);
        foreach (var dir in Directory.EnumerateDirectories(RepoPaths.Modules))
        {
            var name = Path.GetFileName(dir);
            foreach (var file in Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(dir, file).Replace('\\', '/');
                if (Skip(rel)) continue;
                result.Add((name == "App.Modules.PMS" ? rel : $"{name}/{rel}", File.ReadAllText(file)));
            }
        }
        foreach (var file in Directory.EnumerateFiles(RepoPaths.Api, "*.cs", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(RepoPaths.Api, file).Replace('\\', '/');
            if (Skip(rel)) continue;
            result.Add((ApiRelPrefix + rel, File.ReadAllText(file)));
        }
        return result;
    }

    /// <summary>Hàm làm gì: kiểm quy tắc của <see cref="IHotelRoot"/> trên tập kiểu — chỉ entity <c>Hotel</c> (≤ 1 kiểu) được cài; entity <c>Hotel</c> (nếu có) PHẢI cài. Trả về: mô tả vi phạm.</summary>
    internal static List<string> FindHotelRootViolations(IEnumerable<Type> types)
    {
        var all = types.Where(t => t is { IsClass: true }).ToList();
        var implementors = all.Where(t => typeof(IHotelRoot).IsAssignableFrom(t)).ToList();
        var problems = implementors.Where(t => t.Name != "Hotel").Select(t => $"{t.FullName}: chỉ entity Hotel được cài IHotelRoot (cài cho kiểu khác = tự đúc giấy phép ghi chéo khách sạn)").ToList();
        if (implementors.Count > 1) problems.Add($"{implementors.Count} kiểu cài IHotelRoot ({string.Join(", ", implementors.Select(t => t.FullName))}) — chỉ được MỘT");
        problems.AddRange(all.Where(t => t.Name == "Hotel" && !typeof(IHotelRoot).IsAssignableFrom(t)).Select(t => $"{t.FullName}: entity Hotel phải cài IHotelRoot — nếu không K77 không ghi được bản ghi con của khách sạn mới (H1b)"));
        return problems;
    }

    /// <summary>
    /// Hàm làm gì: kiểm khoá của mọi entity cài <see cref="IHotelRoot"/> TRÊN MÔ HÌNH EF — khoá chính là MỘT cột <c>Id</c> do CSDL cấp (<c>ValueGeneratedOnAdd</c>): <c>HotelScopedDbContext</c> chỉ ghi nhận khách sạn có Id TẠM trước khi lưu nên khoá
    /// <c>ValueGeneratedNever</c> / khoá ghép sẽ làm K77 không bao giờ cấp phép được (hoặc tệ hơn, cho Id gán sẵn). Tham số: <paramref name="model"/> — mô hình EF. Trả về: mô tả vi phạm.
    /// </summary>
    internal static List<string> FindHotelRootKeyProblems(Microsoft.EntityFrameworkCore.Metadata.IModel model)
    {
        var problems = new List<string>();
        foreach (var entityType in model.GetEntityTypes().Where(t => typeof(IHotelRoot).IsAssignableFrom(t.ClrType)))
        {
            var key = entityType.FindPrimaryKey();
            if (key is null || key.Properties.Count != 1 || key.Properties[0].Name != "Id")
                problems.Add($"{entityType.ClrType.Name}: khoá chính phải là MỘT cột Id");
            else if (key.Properties[0].ValueGenerated != Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd)
                problems.Add($"{entityType.ClrType.Name}: khoá Id phải do CSDL cấp (ValueGeneratedOnAdd / IDENTITY), hiện là {key.Properties[0].ValueGenerated}");
        }
        return problems;
    }

    /// <summary>
    /// Hàm làm gì: tìm repository có phạm vi <c>override AllowNewHotelWrites</c> cho entity NGOÀI <paramref name="allowedEntities"/> (kiểm bằng PHẢN CHIẾU trên kiểu thật — bắt cả override ở lớp trung gian / tệp lạ). Tham số: <paramref name="types"/> — tập kiểu;
    /// <paramref name="allowedEntities"/> — tên entity được phép. Trả về: mô tả vi phạm.
    /// </summary>
    internal static List<string> FindNewHotelWriteOverrides(IEnumerable<Type> types, IReadOnlyCollection<string> allowedEntities)
    {
        var problems = new List<string>();
        foreach (var type in types.Where(t => t is { IsClass: true, IsAbstract: false } && IsHotelScopedRepository(t)))
        {
            var property = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(p => p.Name == "AllowNewHotelWrites");
            if (property?.DeclaringType is not { } declaring) continue;
            if (declaring.IsGenericType && declaring.GetGenericTypeDefinition() == typeof(HotelScopedRepository<,>)) continue;   // không override — mặc định false
            var entity = EntityServedBy(type)?.Name ?? "?";
            if (!allowedEntities.Contains(entity)) problems.Add($"{type.FullName}: override AllowNewHotelWrites cho entity {entity} — chỉ {string.Join(" / ", allowedEntities)} (K77)");
        }
        return problems;
    }

    private sealed class FakeOkRoot : IHotelRoot, IAggregateRoot { public int Id { get; set; } }
    private sealed class FakeNeverRoot : IHotelRoot, IAggregateRoot { public int Id { get; set; } }
    private sealed class FakeRootBad : IHotelRoot { public int Id { get; set; } }
    private static class WithoutRoot { public sealed class Hotel { public int Id { get; set; } } }
    private static class WithRoot { public sealed class Hotel : IHotelRoot { public int Id { get; set; } } }

    /// <summary>Mô hình EF giả: một gốc khách sạn khoá do CSDL cấp, một gốc khoá <c>ValueGeneratedNever</c> — để chứng minh bộ kiểm khoá bắt được.</summary>
    private sealed class FakeRootContext(DbContextOptions<FakeRootContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<FakeOkRoot>(b => b.HasKey(x => x.Id));
            modelBuilder.Entity<FakeNeverRoot>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Id).ValueGeneratedNever();
            });
        }
    }

    // ── GATE THẬT ───────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void DuongGhiHepKhachSanMoi_ChiBaNguoiGoiDungCap_SoChiHaTang_DichChiDanhSachDaKhai_QuetCaApiVaMoiModule()
    {
        var offenders = FindNewHotelWriteMisuse(AllScannedSources());

        offenders.Should().BeEmpty("AddForNewHotelAsync chỉ dành cho K77 (HotelService → TaxAndServiceCharge / Warehouse), bên nhận EV-18 của MOD-11 (NightAuditHotelCreatedHandler → TimeSystem) và bên nhận bộ chuẩn (HotelDefaultsHotelCreatedHandler → 19 đích, A-107); sổ ghi hẹp chỉ hạ tầng HotelScope được chạm; ICrossHotelWriteRepository chỉ khai ở giao diện repository của 20 đích đã khai; AllowNewHotelWrites chỉ 20 repository đó (H1b)");
    }

    [Fact]
    public void CapNguoiGoiRepository_TapNguoiGoiDuocPhepTrungTapNguoiGoiCoKhaiCap()
    {
        var paired = NewHotelWritePairs.Select(pair => $"Application/{pair.CallerClass}.cs").ToList();

        NewHotelWriteCallers.Should().BeEquivalentTo(paired,
            "người gọi được phép mà KHÔNG khai cặp thì không bị ràng đích nào (gate fail-open: ghi được mọi entity trong danh sách) — thêm người gọi phải khai cặp ở NewHotelWritePairs, và ngược lại");
    }

    [Fact]
    public void QuetNguonH1b_PhuTatCaHostVaMoiThuMucModule_VaMoiTepHaTangVanTonTai()
    {
        // Không đặt sàn số tệp thật (chưa có HotelService) — chỉ chứng minh PHẠM VI quét: host, từng thư mục module, và đủ tệp hạ tầng trong danh sách miễn trừ (đổi tên tệp ⇒ đỏ thay vì miễn trừ mù).
        var sources = AllScannedSources();
        sources.Should().Contain(s => s.Rel.StartsWith(ApiRelPrefix, StringComparison.Ordinal), "phải quét cả host App.Api.PMS");
        foreach (var dir in Directory.EnumerateDirectories(RepoPaths.Modules))
        {
            var name = Path.GetFileName(dir);
            sources.Should().Contain(s => name == "App.Modules.PMS" ? !s.Rel.StartsWith(ApiRelPrefix, StringComparison.Ordinal) && !s.Rel.Contains("App.Modules.", StringComparison.Ordinal) : s.Rel.StartsWith(name + "/", StringComparison.Ordinal), $"phải quét module {name}");
        }
        HotelScopeInfraFiles.Should().OnlyContain(f => sources.Any(s => s.Rel == f), "mỗi tệp trong danh sách miễn trừ hạ tầng phải còn tồn tại (đổi tên ⇒ cập nhật danh sách có chủ đích)");
    }

    [Fact]
    public void IHotelRoot_ChiEntityHotelCai_ToiDaMotKieu_VaHotelPhaiCai()
    {
        var violations = FindHotelRootViolations(ModuleAssembly.GetTypes());

        violations.Should().BeEmpty("IHotelRoot là «chìa» ghi chéo khách sạn: chỉ Hotel được cài, và Hotel PHẢI cài (H1b)");
    }

    [Fact]
    public void IHotelRoot_KhoaIdDoCsdlCap_TrenMoHinhEfCuaContext_KhongXanhViRong()
    {
        // mô hình THẬT của OperationalContext (qua ProbeOperationalContext = OperationalContext + entity thử): mọi entity cài IHotelRoot — hôm nay chỉ TestHotelRoot, khi module Hotel sinh thì thêm Hotel — phải có khoá Id ValueGeneratedOnAdd.
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite("DataSource=:memory:").Options);
        var roots = db.Model.GetEntityTypes().Where(t => typeof(IHotelRoot).IsAssignableFrom(t.ClrType)).Select(t => t.ClrType).ToList();

        roots.Should().Contain(typeof(TestHotelRoot), "CA THỬ: mô hình thử có sẵn một gốc khách sạn nên bộ kiểm không «xanh vì rỗng»");
        ModuleAssembly.GetTypes().Where(t => t is { IsClass: true } && typeof(IHotelRoot).IsAssignableFrom(t) && !roots.Contains(t)).Should().BeEmpty("entity Hotel của module (khi có) phải được ánh xạ vào mô hình của OperationalContext");
        FindHotelRootKeyProblems(db.Model).Should().BeEmpty("khoá của gốc khách sạn phải do CSDL cấp (IDENTITY) — Id gán sẵn không bao giờ cấp phép được");
    }

    [Fact]
    public void BoKiemKhoaGocKhachSan_BatKhoaKhongDoCsdlCap_KhongBatKhoaDoCsdlCap()
    {
        using var db = new FakeRootContext(new DbContextOptionsBuilder<FakeRootContext>().UseSqlite("DataSource=:memory:").Options);

        var problems = FindHotelRootKeyProblems(db.Model);

        problems.Should().ContainSingle().Which.Should().Contain("FakeNeverRoot").And.Contain("ValueGeneratedOnAdd");
    }

    [Fact]
    public void RepositoryBatDuongGhiHep_ChiEntityTrongDanhSach_KiemBangPhanChieuTrenModuleVaHost()
    {
        var types = ModuleAssembly.GetTypes().Concat(typeof(OperationalContext).Assembly.GetTypes()).ToList();

        FindNewHotelWriteOverrides(types, NewHotelWriteEntities).Should().BeEmpty("chỉ repository của các đích đã khai ở NewHotelWriteEntities được override AllowNewHotelWrites => true");
    }

    [Fact]
    public void BoKiemOverride_BatRepositoryNgoaiDanhSach_KhongBatRepositoryMacDinh()
    {
        // TestHotelRepository / TestSoftDeleteRepository override true; TestHotelDefaultRepository không override.
        Type[] fakes = [typeof(TestHotelRepository), typeof(TestSoftDeleteRepository), typeof(TestHotelDefaultRepository), typeof(TestSharedRepository)];

        var flagged = FindNewHotelWriteOverrides(fakes, ["TaxAndServiceCharge", "Warehouse"]);

        flagged.Should().HaveCount(2);
        flagged.Should().Contain(p => p.Contains(nameof(TestHotelRepository)) && p.Contains("TestHotelEntity"));
        flagged.Should().Contain(p => p.Contains(nameof(TestSoftDeleteRepository)) && p.Contains("TestSoftDeleteEntity"));
        FindNewHotelWriteOverrides(fakes, ["TestHotelEntity", "TestSoftDeleteEntity"]).Should().BeEmpty("khi entity nằm trong danh sách cho phép thì không bắt");
    }

    [Fact]
    public void IHotelRootGate_BatKieuLaVaHotelThieuGiaoDien()
    {
        FindHotelRootViolations([typeof(FakeRootBad), typeof(FakeOkRoot)]).Should().HaveCount(3, "hai kiểu cài IHotelRoot không tên Hotel (2 lỗi tên) + «nhiều hơn một kiểu»");
        FindHotelRootViolations([typeof(WithoutRoot.Hotel)]).Should().ContainSingle().Which.Should().Contain("phải cài IHotelRoot");
        FindHotelRootViolations([typeof(WithRoot.Hotel)]).Should().BeEmpty();
        FindHotelRootViolations([]).Should().BeEmpty();
    }

    // ── TỰ KIỂM của máy quét trên chuỗi nguồn GIẢ (dương: phải bắt · âm: không bắt nhầm) ────────────

    [Fact]
    public void TuKiem_Chung_BatLamDung_KhongNhanChuThichHotelScopeOk_KhongBatChuThich_KhongBatTuGhep()
    {
        var sources = new List<(string Rel, string Text)>
        {
            ("Application/HotelService.cs", "await _tax.AddForNewHotelAsync(hotel, row);"),                                         // người gọi được phép
            ("Application/ReservationService.cs", "await _repo.AddForNewHotelAsync(h, e);\nawait _repo.AddForNewHotelAsync(h, e); // hotel-scope-ok: đã rà tay\n// await _repo.AddForNewHotelAsync(h, e);\nvar t = MyAddForNewHotelAsyncX(h);"),
            ("Controllers/HotelController.cs", "var ledger = _hotelContext.NewHotelWrites;"),
            ("Application/X.cs", "NewHotelGrant g; NewHotelWriteLedger l;"),
            ("Persistence/IWarehouseRepository.cs", "public interface IWarehouseRepository : ICrossHotelWriteRepository<Warehouse> { }"),
            ("Persistence/ITaxAndServiceChargeRepository.cs", "public interface ITaxAndServiceChargeRepository : ICrossHotelWriteRepository<App.Modules.PMS.Domain.TaxAndServiceCharge> { }"),
            ("Persistence/IReservationRepository.cs", "public interface IReservationRepository : ICrossHotelWriteRepository<Reservation> { }\n// ICrossHotelWriteRepository<Customer> trong chú thích không tính"),
            ("Persistence/WarehouseRepository.cs", "class WarehouseRepository : ICrossHotelWriteRepository<Warehouse> { protected override bool AllowNewHotelWrites => true; }"),
        };

        // HotelService được gọi · chú thích không tính · «hotel-scope-ok» KHÔNG cứu · «MyAddForNewHotelAsyncX» không phải từ khoá · sổ chỉ hạ tầng · giao diện repository được khai, lớp cài đặt thì không · AllowNewHotelWrites ở WarehouseRepository.cs được phép
        FindNewHotelWriteMisuse(sources).Should().Equal(
            $"Application/ReservationService.cs:1 gọi AddForNewHotelAsync ngoài {CallerList}",
            $"Application/ReservationService.cs:2 gọi AddForNewHotelAsync ngoài {CallerList}",
            "Controllers/HotelController.cs:1 chạm sổ ghi hẹp khách sạn mới (chỉ hạ tầng HotelScope)",
            "Application/X.cs:1 chạm sổ ghi hẹp khách sạn mới (chỉ hạ tầng HotelScope)",
            $"Persistence/IReservationRepository.cs:1 ICrossHotelWriteRepository<Reservation> — đường ghi hẹp chỉ cho {EntityList} (K77)",
            "Persistence/WarehouseRepository.cs:1 nhắc ICrossHotelWriteRepository ngoài giao diện repository");
    }

    [Fact]
    public void TuKiem_A_MienTruTheoDanhSachTep_KhongMienCaThuMucHotelScope()
    {
        var sources = new List<(string Rel, string Text)>
        {
            ("Persistence/HotelScope/HotelScopedRepository.cs", "_hotelContext.NewHotelWrites.Authorize(e, 1, t); AddForNewHotelAsync; AllowNewHotelWrites"),   // tệp hạ tầng trong danh sách: miễn
            ("Application/HotelScope/Evil.cs", "var l = ctx.NewHotelWrites; await r.AddForNewHotelAsync(h, e);"),                                                  // tệp MỚI trong cùng thư mục: vẫn bị quét
            ("Persistence/HotelScope/Sneaky.cs", "interface I : ICrossHotelWriteRepository<Reservation> { }"),
            ("Domain/HotelScope/NewHotelWriteLedger2.cs", "NewHotelWriteLedger x;"),                                                                               // tên gần giống: không miễn
        };

        FindNewHotelWriteMisuse(sources).Should().Equal(
            $"Application/HotelScope/Evil.cs:1 gọi AddForNewHotelAsync ngoài {CallerList}",
            "Application/HotelScope/Evil.cs:1 chạm sổ ghi hẹp khách sạn mới (chỉ hạ tầng HotelScope)",
            "Persistence/HotelScope/Sneaky.cs:1 nhắc ICrossHotelWriteRepository ngoài giao diện repository",
            "Domain/HotelScope/NewHotelWriteLedger2.cs:1 chạm sổ ghi hẹp khách sạn mới (chỉ hạ tầng HotelScope)");
    }

    [Theory]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "private readonly IWarehouseRepository _w;", "IWarehouseRepository")]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "ITaxAndServiceChargeRepository t; await t.AddForNewHotelAsync(h, x);", "ITaxAndServiceChargeRepository")]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "await _x.AddForNewHotelAsync(h, new Warehouse());", "Warehouse")]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "await _x.AddForNewHotelAsync(h, new TaxAndServiceCharge());", "TaxAndServiceCharge")]
    [InlineData("Application/HotelService.cs", "private readonly ITimeSystemRepository _time;", "ITimeSystemRepository")]
    [InlineData("Application/HotelService.cs", "await _t.AddForNewHotelAsync(h, new TimeSystem());", "TimeSystem")]
    [InlineData("Application/HotelService.cs", "var r = (TimeSystemRepository)_x;", "TimeSystemRepository")]
    [InlineData("Application/HotelService.Read.cs", "public partial class HotelService { private readonly ITimeSystemRepository _t; }", "ITimeSystemRepository")]
    [InlineData("Application/KhachSanThem.cs", "public partial class HotelService { private readonly ITimeSystemRepository _t; }", "ITimeSystemRepository")]
    [InlineData("Application/BenNhanThem.cs", "public sealed partial class NightAuditHotelCreatedHandler { IWarehouseRepository _w; }", "IWarehouseRepository")]
    // A-107 — cặp của bên nhận bộ chuẩn: không chạm TimeSystem; người gọi khác không chạm đích của bộ chuẩn.
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "private readonly ITimeSystemRepository _t;", "ITimeSystemRepository")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "await _x.AddForNewHotelAsync(h, new TimeSystem());", "TimeSystem")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "var r = (TimeSystemRepository)_x;", "TimeSystemRepository")]
    [InlineData("Application/BenNhanBoChuan.cs", "public sealed partial class HotelDefaultsHotelCreatedHandler { ITimeSystemRepository _t; }", "ITimeSystemRepository")]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "private readonly IUnitRepository _u;", "IUnitRepository")]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "await _x.AddForNewHotelAsync(h, new NotificationRule());", "NotificationRule")]
    [InlineData("Application/NightAuditHotelCreatedHandler.cs", "var r = (ServiceRepository)_x;", "ServiceRepository")]
    [InlineData("Application/HotelService.cs", "private readonly IGuestClassRepository _g;", "IGuestClassRepository")]
    [InlineData("Application/HotelService.cs", "await _x.AddForNewHotelAsync(h, new Partner());", "Partner")]
    [InlineData("Application/KhachSanThem.cs", "public partial class HotelService { private readonly IShiftDefinitionRepository _s; }", "IShiftDefinitionRepository")]
    public void TuKiem_F_CapNguoiGoiRepository_NguoiGoiNhacDichCuaNguoiKhac_BiBat(string rel, string text, string name)
    {
        var offenders = FindNewHotelWriteMisuse([(rel, text)]);

        offenders.Should().ContainSingle(o => o.StartsWith($"{rel}:1 ", StringComparison.Ordinal) && o.Contains($" nhắc {name} — ", StringComparison.Ordinal));
    }

    [Fact]
    public void TuKiem_F_CapNguoiGoiRepository_DungCap_ChuThich_VaTepKhongPhaiNguoiGoi_KhongBiBat()
    {
        FindNewHotelWriteMisuse(
        [
            ("Application/HotelService.cs", "IWarehouseRepository w; ITaxAndServiceChargeRepository t; await w.AddForNewHotelAsync(h, new Warehouse()); await t.AddForNewHotelAsync(h, new TaxAndServiceCharge()); // ITimeSystemRepository"),
            ("Application/NightAuditHotelCreatedHandler.cs", "ITimeSystemRepository s; await s.AddForNewHotelAsync(h, new TimeSystem()); // IWarehouseRepository"),
            ("Application/RoomBlockService.cs", "public class RoomBlockService { ITimeSystemRepository s; Warehouse w; }"),
            ("Application/HotelDefaultsHotelCreatedHandler.cs", "IUnitRepository u; INotificationRuleRepository r; IWarehouseRepository w; await u.AddForNewHotelAsync(h, new Unit()); await r.AddForNewHotelAsync(h, new NotificationRule()); // ITimeSystemRepository"),
        ]).Should().BeEmpty();
    }

    /// <summary>Hàm làm gì: tìm chỗ bên nhận bộ chuẩn gọi hàm ghi KHÁC đường ghi hẹp (Add / AddRange / Update / Remove / Delete…, kể cả bản Async và ExecuteUpdate / ExecuteDelete) — chỉ được <c>AddForNewHotelAsync</c>, <c>GetByIdAsync</c>, <c>SaveChangesAsync</c>. Quét sau khi bỏ chú thích, mọi tệp khai lớp đó.</summary>
    /// <param name="rel">Đường dẫn tương đối.</param>
    /// <param name="text">Mã nguồn.</param>
    /// <returns>Mô tả vi phạm.</returns>
    internal static List<string> FindDefaultsHandlerWriteMisuse(string rel, string text)
    {
        if (rel != "Application/HotelDefaultsHotelCreatedHandler.cs" && !Regex.IsMatch(StripComments(text), @"\bclass\s+HotelDefaultsHotelCreatedHandler\b")) return [];
        return FindStrictLines(text, new Regex(@"\.(Add|AddRange|AddAsync|AddRangeAsync|Update|UpdateRange|UpdateAsync|Remove|RemoveRange|Delete|DeleteRange|DeleteAsync|ExecuteUpdate|ExecuteUpdateAsync|ExecuteDelete|ExecuteDeleteAsync)\s*\("))
            .Select(line => $"{rel}:{line} bên nhận bộ chuẩn gọi hàm ghi ngoài đường ghi hẹp — chỉ AddForNewHotelAsync / GetByIdAsync / SaveChangesAsync").ToList();
    }

    [Fact]
    public void BenNhanBoChuan_ChiDungDuongGhiHep_KhongAddUpdateRemoveDelete()
    {
        var offenders = AllScannedSources().SelectMany(s => FindDefaultsHandlerWriteMisuse(s.Rel, s.Text)).ToList();

        offenders.Should().BeEmpty("bên nhận bộ chuẩn chỉ INSERT qua AddForNewHotelAsync (A-107)");
        AllScannedSources().Should().Contain(s => s.Rel == "Application/HotelDefaultsHotelCreatedHandler.cs", "phép quét thấy tệp bên nhận (không xanh vì rỗng)");
    }

    [Theory]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "await _units.AddAsync(x);")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "_units.Add(x);")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "_units.AddRange(list);")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "_units.Update(x);")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "_units.Remove(x);")]
    [InlineData("Application/HotelDefaultsHotelCreatedHandler.cs", "await q.ExecuteDeleteAsync();")]
    [InlineData("Application/BenNhanThemBoChuan.cs", "public sealed partial class HotelDefaultsHotelCreatedHandler { void F() { _x.Delete(1); } }")]
    public void TuKiem_BenNhanBoChuan_HamGhiNgoaiDuongHep_BiBat(string rel, string text)
    {
        FindDefaultsHandlerWriteMisuse(rel, text).Should().ContainSingle(o => o.StartsWith($"{rel}:1 ", StringComparison.Ordinal));
    }

    [Fact]
    public void TuKiem_BenNhanBoChuan_DuongGhiHep_ChuThich_VaTepKhac_KhongBiBat()
    {
        FindDefaultsHandlerWriteMisuse("Application/HotelDefaultsHotelCreatedHandler.cs", "await add(h, i, ct); await _r.AddForNewHotelAsync(h, e); await _h.GetByIdAsync(1); await _h.SaveChangesAsync(); // _x.Update(y); _x.Add(z);").Should().BeEmpty();
        FindDefaultsHandlerWriteMisuse("Application/OtherService.cs", "_x.Update(y); _x.Add(z);").Should().BeEmpty("tệp khác không thuộc phạm vi cấm này");
    }

    [Fact]
    public void BoChuan_CapKhaiDungDich_MoiDichCoRepositoryBatDuongGhiHep_VaNguocLai()
    {
        // Cặp của bên nhận bộ chuẩn = đúng 19 đích; TimeSystem KHÔNG nằm trong đó; mỗi đích khai ở NewHotelWriteEntities có đúng một repository override (phản chiếu) và ngược lại (không có repository bật mà gate không biết).
        var pair = NewHotelWritePairs.Single(p => p.CallerClass == "HotelDefaultsHotelCreatedHandler").Entities;
        pair.Should().HaveCount(19).And.OnlyHaveUniqueItems().And.NotContain("TimeSystem");
        NewHotelWriteEntities.Should().OnlyHaveUniqueItems().And.BeEquivalentTo(["TaxAndServiceCharge", "Warehouse", "TimeSystem", .. DefaultsOnlyEntities]);

        var types = ModuleAssembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && IsHotelScopedRepository(t)).ToList();
        var enabled = types
            .Where(t => t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(p => p.Name == "AllowNewHotelWrites")?.DeclaringType is { IsGenericType: false })
            .Select(t => EntityServedBy(t)?.Name)
            .ToList();
        enabled.Should().BeEquivalentTo(NewHotelWriteEntities, "repository bật đường ghi hẹp ⇔ entity có trong danh sách đích của gate (hai chiều)");
    }

    [Fact]
    public void TuKiem_B_CatChuThichBietChuoi_DoanSauChuoiChuaDauSlashVanBiQuet()
    {
        var call = new Regex(@"\bAddForNewHotelAsync\b");
        var cases = new (string Source, int[] Expected)[]
        {
            ("""var u = "http://x"; await _r.AddForNewHotelAsync(h, e);""", [1]),                          // `//` trong chuỗi thường
            ("""var p = @"C:\a//b"; await _r.AddForNewHotelAsync(h, e);""", [1]),                           // chuỗi nguyên văn
            ("""var s = $"//{x}"; await _r.AddForNewHotelAsync(h, e);""", [1]),                            // chuỗi nội suy
            ("""var q = '"'; await _r.AddForNewHotelAsync(h, e); // c""", [1]),                              // ký tự "
            ("""var e = "a\"//b"; await _r.AddForNewHotelAsync(h, e);""", [1]),                              // dấu " thoát trong chuỗi
            (""""var r = """ x // y """; await _r.AddForNewHotelAsync(h, e);"""", [1]),                      // chuỗi thô
            ("""var v = @"a""//b"; await _r.AddForNewHotelAsync(h, e);""", [1]),                          // "" trong chuỗi nguyên văn
            ("// await _r.AddForNewHotelAsync(h, e);", []),                                                // chú thích dòng
            ("/* await _r.AddForNewHotelAsync(h, e); */ var x = 1;", []),                                  // chú thích khối
            ("/// <see cref=\"AddForNewHotelAsync\"/>", []),                                               // chú thích tài liệu
            ("""var u = "//"; // AddForNewHotelAsync""", []),                                              // từ khoá chỉ nằm trong chú thích sau chuỗi
            ("/* a\n b */\nawait _r.AddForNewHotelAsync(h, e);", [3]),                                     // số dòng không lệch sau chú thích nhiều dòng
            ("""var s = "AddForNewHotelAsync";""", [1]),                                                    // từ khoá trong chuỗi: bảo thủ — vẫn bắt
        };

        foreach (var (source, expected) in cases)
            FindStrictLines(source, call).Should().Equal(expected, $"nguồn giả: {source.Replace("\n", "\\n")}");
    }

    [Fact]
    public void TuKiem_C_QuetEntityDichTrenToanVan_GenericXuongDongLongNhauVaMo()
    {
        const string rel = "Persistence/IFooRepository.cs";
        List<string> Run(string text) => FindNewHotelWriteMisuse([(rel, text)]);

        Run("interface I : ICrossHotelWriteRepository<\n    Reservation> { }").Should().Equal($"{rel}:1 ICrossHotelWriteRepository<Reservation> — đường ghi hẹp chỉ cho {EntityList} (K77)");
        Run("interface I : ICrossHotelWriteRepository <\n    App.Domain.\n    Reservation\n    > { }").Should().ContainSingle().Which.Should().Contain("<Reservation>");
        Run("interface I : ICrossHotelWriteRepository<List<Warehouse>> { }").Should().ContainSingle().Which.Should().Contain("<(List<Warehouse>)>");
        Run("var t = typeof(ICrossHotelWriteRepository<>);").Should().ContainSingle().Which.Should().Contain("<()>");
        Run("interface I : ICrossHotelWriteRepository { }").Should().ContainSingle().Which.Should().Contain("không có đối số kiểu");
        Run("interface I : ICrossHotelWriteRepository<Warehouse>, ICrossHotelWriteRepository<Reservation> { }").Should().ContainSingle().Which.Should().Contain("<Reservation>");

        // âm: đích hợp lệ, dù viết xuống dòng / có không gian tên / global::
        Run("interface I : ICrossHotelWriteRepository<\n    Warehouse\n> { }").Should().BeEmpty();
        Run("interface I : ICrossHotelWriteRepository <\n App.Domain.\n TaxAndServiceCharge\n > { }").Should().BeEmpty();
        Run("interface I : global::App.X.ICrossHotelWriteRepository<global::App.Domain.Warehouse> { }").Should().BeEmpty();
        Run("// interface I : ICrossHotelWriteRepository<Reservation> { }").Should().BeEmpty();
    }

    [Fact]
    public void TuKiem_D_QuetCaHostVaModuleKhac_HotelServiceCuaModuleKhacKhongDuocMien()
    {
        var sources = new List<(string Rel, string Text)>
        {
            ("App.Api.PMS/Controllers/XController.cs", "await _r.AddForNewHotelAsync(h, e);"),
            ("App.Modules.Other/Application/HotelService.cs", "await _r.AddForNewHotelAsync(h, e);"),
            ("App.Modules.Other/Persistence/IWarehouseRepository.cs", "interface I : ICrossHotelWriteRepository<Warehouse> { }"),
            ("App.Api.PMS/Composition/Y.cs", "var l = ctx.NewHotelWrites;"),
            ("Application/HotelService.cs", "await _r.AddForNewHotelAsync(h, e);"),   // đúng chỗ — module PMS
        };

        FindNewHotelWriteMisuse(sources).Should().Equal(
            $"App.Api.PMS/Controllers/XController.cs:1 gọi AddForNewHotelAsync ngoài {CallerList}",
            $"App.Modules.Other/Application/HotelService.cs:1 gọi AddForNewHotelAsync ngoài {CallerList}",
            "App.Modules.Other/Persistence/IWarehouseRepository.cs:1 nhắc ICrossHotelWriteRepository ngoài giao diện repository",
            "App.Api.PMS/Composition/Y.cs:1 chạm sổ ghi hẹp khách sạn mới (chỉ hạ tầng HotelScope)");
    }

    [Fact]
    public void TuKiem_E_AllowNewHotelWrites_ChiTepRepositoryTrongDanhSach()
    {
        var sources = new List<(string Rel, string Text)>
        {
            ("Persistence/ReservationRepository.cs", "protected override bool AllowNewHotelWrites => true;"),
            ("Persistence/TaxAndServiceChargeRepository.cs", "protected override bool AllowNewHotelWrites => true;"),
            ("Persistence/WarehouseRepository.cs", "protected override bool AllowNewHotelWrites => true;"),
            ("Application/Z.cs", "// AllowNewHotelWrites chỉ trong chú thích"),
            ("App.Modules.Other/Persistence/WarehouseRepository.cs", "protected override bool AllowNewHotelWrites => true;"),
        };

        FindNewHotelWriteMisuse(sources).Should().Equal(
            $"Persistence/ReservationRepository.cs:1 nhắc AllowNewHotelWrites ngoài repository của {EntityList}",
            $"App.Modules.Other/Persistence/WarehouseRepository.cs:1 nhắc AllowNewHotelWrites ngoài repository của {EntityList}");
    }

    [Fact]
    public void TuKiem_StripComments_GiuNguyenSoDongVaMaNgoaiChuThich()
    {
        const string source = "a // x\nb /* y\nz */ c\nd \"//\" e";

        var code = StripComments(source);

        code.Split('\n').Should().HaveCount(source.Split('\n').Length, "số dòng không đổi");
        code.Should().Contain("b").And.Contain("c").And.Contain("d \"//\" e").And.NotContain("x").And.NotContain("y");
    }

    [Fact]
    public void OperationalContext_KeThuaHotelScopedDbContext_VaGoiApplyHotelScopeCuoiOnModelCreating()
    {
        typeof(OperationalContext).BaseType.Should().Be(typeof(HotelScopedDbContext), "điểm chặn trung tâm theo khách sạn nằm ở lớp nền này (A-84 mục 1)");

        // bỏ chú thích (cả /// và //) để lời gọi bị comment ra không bị tính là còn gọi
        var source = Regex.Replace(File.ReadAllText(Path.Combine(RepoPaths.Api, "Persistence", "OperationalContext.cs")), @"//[^\r\n]*", string.Empty);
        var rules = source.IndexOf("GlobalModelRules.Apply(builder)", StringComparison.Ordinal);
        var apply = source.IndexOf("ApplyHotelScope(builder)", StringComparison.Ordinal);
        rules.Should().BeGreaterThan(0);
        apply.Should().BeGreaterThan(rules, "ApplyHotelScope phải chạy SAU khi mọi cấu hình entity đã nạp (nếu không, entity chưa có trong mô hình sẽ không có bộ lọc)");
        source.Should().Contain("await SaveChangesAsync(cancellationToken)", "SaveEntitiesAsync phải đi qua SaveChangesAsync đã được lớp nền kiểm, không gọi base.SaveChangesAsync trực tiếp");
    }
}
