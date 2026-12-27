using System.Reflection;
using App.Api.PMS.Persistence;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application.Mapping;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Dựng TRỌN bộ đăng ký <c>AddPmsModule</c> bằng DI thật (review kiến trúc K1-7): phần mềm không bật <c>ValidateOnBuild</c> và phần lớn dịch vụ đăng ký bằng hàm tạo ⇒ thiếu một dòng chỉ lộ lúc chạy, riêng tham số TUỲ CHỌN thì
/// KHÔNG BAO GIỜ lộ (nhận <c>null</c>, lặng lẽ bỏ luật). (a) mọi dịch vụ lấy ra được với kiểm scope; (b) mọi tham số tuỳ chọn kiểu interface của lớp dựng qua DI phải có đăng ký thật;
/// (c) mọi controller dựng được (tham số bắt buộc); (d) mọi bản cài của danh sách nhiều bản (<c>IEventHandler&lt;&gt;</c>, <c>IEnumerable&lt;&gt;</c>) đã đăng ký; (e) repository nhận đúng context vai trò Operational.
/// Chỉ phụ thuộc của LÕI / HOST mới được thay bản giả — liệt kê ở <see cref="HostProvided"/>; kiểu của PMS bị cấm trong danh sách đó.
/// </summary>
public sealed class PmsModuleFullWiringTests
{
    private static readonly Assembly Module = typeof(PmsModule).Assembly;

    /// <summary>Tham số tuỳ chọn được miễn đăng ký: <c>Lớp.tham số</c> → lý do.</summary>
    private static readonly IReadOnlyDictionary<string, string> OptionalExempt = new Dictionary<string, string>();

    /// <summary>Bản cài CỐ Ý không đăng ký vào danh sách nhiều bản: <c>Hợp đồng → Lớp</c> → lý do.</summary>
    private static readonly IReadOnlyDictionary<string, string> UnregisteredExempt = new Dictionary<string, string>
    {
        ["INightAuditCheck → NightAuditClockCheck"] = "điều kiện của chính màn Đóng ngày — NightAuditGateRunner.Plan tự new, đăng ký thêm là chạy HAI lần",
        ["INightAuditCheck → NightAuditLagCheck"] = "điều kiện của chính màn Đóng ngày — NightAuditGateRunner.Plan tự new, đăng ký thêm là chạy HAI lần",
        ["INightAuditCheck → NightAuditEventBacklogCheck"] = "điều kiện của chính màn Đóng ngày — NightAuditGateRunner.Plan tự new, đăng ký thêm là chạy HAI lần",
        ["INightAuditCheck → NightAuditReopenTargetCheck"] = "điều kiện của chính màn Đóng ngày — NightAuditGateRunner.Plan tự new, đăng ký thêm là chạy HAI lần",
        ["INightAuditCheck → NightAuditReopenDeadlineCheck"] = "điều kiện của chính màn Đóng ngày — NightAuditGateRunner.Plan tự new, đăng ký thêm là chạy HAI lần",
    };

    /// <summary>Dịch vụ lõi host đăng ký SINGLETON mà module xin (bản giả singleton).</summary>
    private static readonly Type[] HostSingletons =
    [
        typeof(IDbContextFactory<HotelLookupDbContext>),   // ProjectComposition.AddProjectPersistence (singleton)
        typeof(Microsoft.Extensions.Hosting.IHostEnvironment),   // host .NET đăng ký sẵn (singleton)
        typeof(PTCore.Common.IClock),   // PTCore.Host/Composition/SettingsServiceExtensions → AddSingleton<IClock, Clock>
    ];

    /// <summary>Phụ thuộc do LÕI / HOST đăng ký ngoài module (bản giả, scoped — chặt nhất với kiểm vòng đời).</summary>
    private static readonly Type[] HostProvided =
    [
        typeof(PTCore.AspNetCore.IAuthorizedUserResolver),
        typeof(PTCore.Modules.Identity.Persistence.IUserRepository),
        typeof(PTCore.Modules.Reporting.Application.IReportViewer),
        typeof(PTCore.Modules.Reporting.Application.IReportRenderer),
        typeof(PTCore.Application.ICurrentUserService),
        typeof(PTCore.Application.IExcelImportService),
        typeof(PTCore.Application.IMessageDispatcher),
        typeof(PTCore.Modules.Identity.Application.IUserMappingService),
        typeof(Microsoft.Extensions.Caching.Distributed.IDistributedCache),
        typeof(PTCore.Modules.Category.Persistence.INationalityRepository),
        typeof(PTCore.Modules.Platform.Application.Excel.IExcelExportService),
        typeof(PTCore.Application.ILogService),
        typeof(PTCore.Application.IExportService),
        typeof(PTCore.Modules.Identity.Application.IDepartmentDirectory),
        typeof(PTCore.Application.IResponseService),
        typeof(PTCore.Modules.Identity.Persistence.IUserRoleDepartmentRepository),
        typeof(PTCore.Modules.ReportCenter.Application.IReportPrintService),
    ];

    /// <summary>Dịch vụ host đăng ký theo VAI TRÒ Operational (<c>AddRoleKeyedServices</c>): bản giả khoá <see cref="RepositoryRole.Operational"/>.</summary>
    private static readonly Type[] HostRoleKeyed =
    [
        typeof(PTCore.Application.ILogService),
        typeof(PTCore.Persistence.Base.ITransactionExecutor),
        typeof(PTCore.Application.IBatchActionExecutor),
    ];

    private static object Fake(Type type) => ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;

    internal static ServiceCollection Compose(SqliteConnection connection)
    {
        var services = new ServiceCollection();
        services.AddPmsModule();

        services.AddLogging();
        services.AddHttpContextAccessor();   // host: singleton
        services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(_ => new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());   // host: singleton, không khai khoá nào
        services.AddSingleton<IMemoryCache>(_ => new MemoryCache(new MemoryCacheOptions()));
        services.AddSingleton<IMapper>(_ => PTCoreMapping.CreateMapper(new PmsMappingProfile()));
        services.AddScoped<OperationalContext>(_ => new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(connection).Options));
        // Host thật: DbContext KHÔNG khoá là context LÕI (ApplicationContext); context của PMS chỉ tới qua vai trò Operational (AddRoleDbContext) và IPmsDbContext.
        services.AddScoped(_ => new DbContext(new DbContextOptionsBuilder<DbContext>().UseSqlite(connection).Options));
        services.AddKeyedScoped<IRoleContextProvider>(RepositoryRole.Operational, (sp, _) => Mock.Of<IRoleContextProvider>(p => p.Default == sp.GetRequiredService<OperationalContext>()));
        services.AddScoped<IPmsDbContext>(sp => sp.GetRequiredService<OperationalContext>());

        foreach (var type in HostProvided) services.AddScoped(type, _ => Fake(type));
        foreach (var type in HostSingletons) services.AddSingleton(type, _ => Fake(type));
        foreach (var type in HostRoleKeyed) services.AddKeyedScoped(type, RepositoryRole.Operational, (_, _) => Fake(type));
        return services;
    }

    [Fact]
    public void BanGia_KhongCheKieuCuaPms()
    {
        HostProvided.Concat(HostRoleKeyed).Concat(HostSingletons)
            .Where(t => t.Assembly == Module)
            .Should().BeEmpty("thay bản giả cho kiểu của PMS là che đúng loại thiếu sót test này canh");
    }

    [Fact]
    public async Task MoiDichVuCuaModule_DungDuoc_VoiKiemScope()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        var own = new ServiceCollection().AddPmsModule()
            .Where(d => d.ServiceType != typeof(RoleServiceRegistration) && !d.ServiceType.IsGenericTypeDefinition)
            .Where(d => IsOurs(d.ServiceType))
            .Select(d => (d.ServiceType, Key: d.IsKeyedService ? d.ServiceKey : null))
            .Distinct()
            .ToList();

        var services = Compose(connection);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var scope = provider.CreateAsyncScope();

        var failures = new List<string>();
        var built = 0;
        foreach (var (type, key) in own)
        {
            try
            {
                var all = key is null ? scope.ServiceProvider.GetServices(type).ToList() : scope.ServiceProvider.GetKeyedServices(type, key).ToList();
                all.Should().NotBeEmpty();
                built += all.Count;
            }
            catch (Exception ex)
            {
                failures.Add($"{Name(type)} [{key}]: {ex.GetBaseException().Message}");
            }
        }

        failures.Should().BeEmpty("thiếu đăng ký / sai vòng đời:\n" + string.Join("\n", failures));
        built.Should().BeGreaterThanOrEqualTo(MinBuilt, "bộ quét đăng ký ra ít bất thường là xanh giả");
    }

    [Fact]
    public async Task ThamSoTuyChon_CuaLopDungQuaDi_PhaiCoDangKyThat()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        var services = Compose(connection);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var isService = provider.GetRequiredService<IServiceProviderIsService>();

        // Lớp dựng qua DI: khai bằng kiểu + khai theo vai trò + controller (MVC dựng) + kiểu THẬT của bản đăng ký bằng hàm tạo.
        var implementations = new HashSet<Type>();
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == typeof(RoleServiceRegistration))
                implementations.Add(((RoleServiceRegistration)descriptor.ImplementationInstance!).ImplementationType);
            else if (!descriptor.IsKeyedService && descriptor.ImplementationType is { } direct)
                implementations.Add(direct);
            else if (!descriptor.IsKeyedService && descriptor.ImplementationFactory is not null && IsOurs(descriptor.ServiceType) && !descriptor.ServiceType.IsGenericTypeDefinition)
                foreach (var instance in scope.ServiceProvider.GetServices(descriptor.ServiceType))
                    implementations.Add(instance!.GetType());
            else if (descriptor.IsKeyedService && descriptor.KeyedImplementationType is { } keyed)
                implementations.Add(keyed);
        }

        implementations.UnionWith(Module.GetTypes().Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t)));

        var missing = new List<string>();
        var checkedParameters = 0;
        foreach (var type in implementations.Where(t => t.Assembly == Module))
        foreach (var parameter in type.GetConstructors().SelectMany(c => c.GetParameters()))
        {
            if (!parameter.HasDefaultValue || parameter.DefaultValue is not null || !parameter.ParameterType.IsInterface) continue;
            if (typeof(System.Collections.IEnumerable).IsAssignableFrom(parameter.ParameterType)) continue;   // danh sách dữ liệu, không phải dịch vụ
            checkedParameters++;
            var id = $"{type.Name}.{parameter.Name}";
            if (!OptionalExempt.ContainsKey(id) && !isService.IsService(parameter.ParameterType))
                missing.Add($"{id} : {Name(parameter.ParameterType)}");
        }

        missing.Should().BeEmpty("tham số tuỳ chọn không có đăng ký ⇒ nhận null và lặng lẽ bỏ luật — thêm dòng ở PmsModule.cs:\n" + string.Join("\n", missing));
        checkedParameters.Should().BeGreaterThanOrEqualTo(MinOptional, "FolioService một mình đã có hơn mười tham số tuỳ chọn");
    }

    [Fact]
    public async Task MoiController_DungDuoc_VoiThamSoBatBuoc()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        var services = Compose(connection);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        var controllers = Module.GetTypes().Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t)).ToList();
        var failures = new List<string>();
        foreach (var controller in controllers)
        {
            try
            {
                ActivatorUtilities.CreateInstance(scope.ServiceProvider, controller);   // như MVC: tham số bắt buộc (kể cả [FromKeyedServices]) phải lấy ra được
            }
            catch (Exception ex)
            {
                failures.Add($"{controller.Name}: {ex.GetBaseException().Message}");
            }
        }

        failures.Should().BeEmpty("controller không dựng được ⇒ mọi API của nó lỗi 500:\n" + string.Join("\n", failures));
        controllers.Count.Should().BeGreaterThanOrEqualTo(MinControllers);
    }

    [Fact]
    public async Task MoiBanCaiCuaDanhSachNhieuBan_DaDangKy()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        var services = Compose(connection);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        var classes = Module.GetTypes().Where(t => t.IsClass && !t.IsAbstract).ToList();

        // Hợp đồng được tiêm dạng IEnumerable<> (chỉ hợp đồng của PMS) + mọi IEventHandler<TEvent> mà một lớp đang cài.
        var injected = classes.SelectMany(t => t.GetConstructors()).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(t => t.GetGenericArguments()[0])
            .Where(t => t.IsInterface && t.Assembly == Module);
        var handled = classes.SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEventHandler<>));
        var contracts = injected.Concat(handled).Distinct().ToList();

        var missing = new List<string>();
        var pairs = 0;
        var unusedExempt = new HashSet<string>(UnregisteredExempt.Keys);
        foreach (var contract in contracts)
        {
            var registered = scope.ServiceProvider.GetServices(contract).Select(x => x!.GetType()).ToHashSet();
            foreach (var implementation in classes.Where(contract.IsAssignableFrom))
            {
                pairs++;
                var id = $"{Name(contract)} → {implementation.Name}";
                if (registered.Contains(implementation)) continue;
                if (!unusedExempt.Remove(id)) missing.Add(id);
            }
        }

        missing.AddRange(unusedExempt.Select(x => $"{x}: dòng miễn không còn cần (đã đăng ký hoặc không còn lớp) — gỡ khỏi UnregisteredExempt"));
        missing.Should().BeEmpty("có lớp cài nhưng không đăng ký ⇒ luật kiểm / bên nhận sự kiện không bao giờ chạy:\n" + string.Join("\n", missing));
        pairs.Should().BeGreaterThanOrEqualTo(MinPairs);
    }

    [Fact]
    public async Task MoiRepository_NhanContextCuaVaiTroOperational()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        var services = Compose(connection);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var operational = scope.ServiceProvider.GetRequiredService<OperationalContext>();

        var wrong = new List<string>();
        var checkedInstances = 0;
        foreach (var type in services.Where(d => !d.IsKeyedService && !d.ServiceType.IsGenericTypeDefinition && d.ServiceType.Assembly == Module).Select(d => d.ServiceType).Distinct().ToList())
        foreach (var instance in scope.ServiceProvider.GetServices(type))
        {
            var contexts = InstanceFields(instance!.GetType()).Where(f => typeof(DbContext).IsAssignableFrom(f.FieldType)).Select(f => f.GetValue(instance)).ToList();
            if (contexts.Count == 0) continue;
            checkedInstances++;
            if (contexts.Any(c => !ReferenceEquals(c, operational))) wrong.Add($"{Name(type)} → {instance.GetType().Name}");
        }

        wrong.Should().BeEmpty("nhận context LÕI thay vì Operational — đăng ký bằng AddRoutedRepository(..., RepositoryRole.Operational):\n" + string.Join("\n", wrong.Distinct()));
        checkedInstances.Should().BeGreaterThanOrEqualTo(MinRepositories);
    }

    private static IEnumerable<FieldInfo> InstanceFields(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
            foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                yield return field;
    }

    private const int MinControllers = 55;
    private const int MinPairs = 70;
    private const int MinRepositories = 95;
    private const int MinBuilt = 450;
    private const int MinOptional = 15;

    // Chỉ lấy ra dịch vụ của PMS và hợp đồng lõi mà PMS tự cài; hạ tầng khung (IOptions…) không phải việc của test này.
    private static bool IsOurs(Type type)
        => type.Assembly == Module
           || type.GetGenericArguments().Any(IsOurs)
           || type.Namespace?.StartsWith("PTCore", StringComparison.Ordinal) == true
           || type == typeof(Microsoft.Extensions.Hosting.IHostedService);

    private static string Name(Type type)
        => type.IsGenericType ? $"{type.Name.Split('`')[0]}<{string.Join(",", type.GetGenericArguments().Select(Name))}>" : type.Name;
}
