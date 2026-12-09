using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Một «request» của <see cref="NightAuditRig"/>: DbContext, ngữ cảnh khách sạn H1, repository THẬT, bộ phát + bên nhận dựng từ đăng ký của <c>AddPmsModule</c>, và <c>HotelService</c> THẬT (K77).</summary>
public sealed class NightAuditRequest : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    /// <summary>Dựng request.</summary>
    /// <param name="rig">Giàn thử chung.</param>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="map">Ánh xạ đơn vị → khách sạn.</param>
    public NightAuditRequest(NightAuditRig rig, int departmentId, Dictionary<int, int> map)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        Db = rig.NewDb();
        HotelContext = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), new FakeHotelResolver(map), NullLogger<HotelContext>.Instance);
        HotelContext.PrefetchAsync().GetAwaiter().GetResult();
        Db.Ambient = HotelContext;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IHotelRepository>(_ => new HotelRepository(Db, cache));
        services.AddScoped<ITimeSystemRepository>(_ => new TimeSystemRepository(Db, cache, HotelContext));
        // Đăng ký THẬT của module cho bộ phát, bên nhận, VW-01, dịch vụ đọc — không khai lại bằng tay.
        // Đợt 2 (A-114): INightAuditService nay đăng ký bằng AddRoleService (dịch vụ GHI) ⇒ dựng tay ở NightAudit bên dưới bằng repository THẬT.
        foreach (var descriptor in new ServiceCollection().AddPmsModule().Where(d => d.ServiceType == typeof(IEventPublisher) || (d.ServiceType == typeof(IEventHandler<HotelCreatedEvent>) && d.ImplementationType == typeof(NightAuditHotelCreatedHandler)) || d.ServiceType == typeof(ITimeSystemView)))
            ((IServiceCollection)services).Add(descriptor);
        services.AddScoped<IHotelContext>(_ => HotelContext);
        _provider = services.BuildServiceProvider(validateScopes: true);
        _scope = _provider.CreateScope();

        var currentUser = new FakeCurrentUserService(departmentId) { UserId = 7 };
        Log = new SwitchableLogService(new LogService(new LogRepository(Db, cache), currentUser));
        Transaction = new TransactionExecutor(Db);
        Hotels = _scope.ServiceProvider.GetRequiredService<IHotelRepository>();
        Service = new HotelService(
            NullLogger<HotelService>.Instance,
            Hotels,
            new TaxAndServiceChargeRepository(Db, cache, HotelContext),
            new WarehouseRepository(Db, cache, HotelContext),
            Log,
            Mock.Of<IResponseService>(),
            new HookableCurrentUserService(departmentId) { UserId = 7 },
            PTCoreMapping.CreateMapper(new PmsMappingProfile()),
            Transaction,
            new NoOpUserMappingService(),
            rig.Departments,
            new HotelServiceRig.FakeReferenceCounter(),
            new HotelResolverCache(),
            _scope.ServiceProvider.GetRequiredService<IEventPublisher>());
        Rig = rig;
    }

    private NightAuditRig Rig { get; }

    /// <summary>DbContext của request.</summary>
    public ProbeOperationalContext Db { get; }

    /// <summary>Ngữ cảnh khách sạn của request.</summary>
    public HotelContext HotelContext { get; }

    /// <summary>Nhật ký bọc LogService thật — đặt <c>Fail</c> để giả sự cố sau bước phát sự kiện.</summary>
    public SwitchableLogService Log { get; }

    /// <summary>Bộ thực thi giao dịch của request.</summary>
    public TransactionExecutor Transaction { get; }

    /// <summary>Repository khách sạn của request.</summary>
    public IHotelRepository Hotels { get; }

    /// <summary>Dịch vụ khách sạn THẬT.</summary>
    public HotelService Service { get; }

    /// <summary>Dịch vụ của MOD-11 dựng bằng repository THẬT của request (VW-01 lấy từ đăng ký thật); không kiểm đăng ký nào.</summary>
    public INightAuditService NightAudit
    {
        get
        {
            var cache = new MemoryCache(new MemoryCacheOptions());
            var timeSystems = new TimeSystemRepository(Db, cache, HotelContext);
            var users = new NoOpUserMappingService();
            return new NightAuditService(
                NullLogger<NightAuditService>.Instance, TimeSystemView, Hotels, HotelContext, timeSystems, timeSystems, new NightAuditLogRepository(Db, cache, HotelContext),
                new NightAuditAvailabilityRepository(Db, cache), new RoomRepository(Db, cache, HotelContext), new ZoneRepository(Db, cache, HotelContext), new RoomBlockRepository(Db, cache, HotelContext),
                new NightAuditGateRunner([], NullLogger<NightAuditGateRunner>.Instance),
                new NightAuditPreviewStore(new Microsoft.Extensions.Caching.Distributed.MemoryDistributedCache(Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()))),
                _scope.ServiceProvider.GetRequiredService<IEventPublisher>(), Log, new FakeCurrentUserService(99) { UserId = 7 }, Transaction, users, new CommandRequestRepository(Db, cache, HotelContext));
        }
    }

    /// <summary>VW-01 lấy từ đăng ký thật.</summary>
    public ITimeSystemView TimeSystemView => _scope.ServiceProvider.GetRequiredService<ITimeSystemView>();

    /// <summary>Bên nhận EV-18 lấy từ đăng ký thật.</summary>
    public IEventHandler<HotelCreatedEvent> Handler => _scope.ServiceProvider.GetServices<IEventHandler<HotelCreatedEvent>>().Single();

    /// <summary>Thêm đơn vị rồi chạy K77 với ngày hệ thống bắt đầu <paramref name="startDate"/> (mặc định hôm nay).</summary>
    /// <param name="code">Mã khách sạn.</param>
    /// <param name="departmentId">Đơn vị gắn với khách sạn.</param>
    /// <param name="startDate">Ngày hệ thống bắt đầu.</param>
    /// <returns>Phản hồi của K77.</returns>
    public Task<APIResponse<HotelDTO>> CreateHotelAsync(string code = "KS01", int departmentId = 21, DateTime? startDate = null)
    {
        Rig.Departments.Add(departmentId, code, "Khach san " + code);
        var command = HotelServiceRig.ValidCreate(code, "Khach san " + code);
        if (startDate is not null) command.InitialBusinessDate = startDate;
        return Service.CreateHotel(command);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
        Db.Dispose();
    }
}
