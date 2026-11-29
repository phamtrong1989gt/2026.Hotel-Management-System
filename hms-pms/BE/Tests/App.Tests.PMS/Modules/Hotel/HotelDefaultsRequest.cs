using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Một «request» của <see cref="HotelDefaultsRig"/>: DbContext, ngữ cảnh khách sạn H1, MỌI repository đích của bộ chuẩn (THẬT, cùng DbContext), bộ phát + hai bên nhận EV-18 dựng từ đăng ký của <c>AddPmsModule</c> (không khai lại bằng tay —
/// bỏ đăng ký ở module thì test đỏ) và <c>HotelService</c> THẬT (K77). Nhật ký bọc <c>LogService</c> thật, có công tắc <see cref="Log"/>.Fail để giả sự cố SAU bước phát sự kiện.
/// </summary>
public sealed class HotelDefaultsRequest : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    /// <summary>Dựng request.</summary>
    /// <param name="rig">Giàn thử chung.</param>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="map">Ánh xạ đơn vị → khách sạn.</param>
    public HotelDefaultsRequest(HotelDefaultsRig rig, int departmentId, Dictionary<int, int> map)
    {
        Rig = rig;
        Db = rig.NewDb();
        HotelContext = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), new FakeHotelResolver(map), NullLogger<HotelContext>.Instance);
        HotelContext.PrefetchAsync().GetAwaiter().GetResult();
        Db.Ambient = HotelContext;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IHotelContext>(_ => HotelContext);
        services.AddScoped<IHotelRepository>(_ => new HotelRepository(Db, _cache));
        Repo<IGuestClassRepository, GuestClassRepository>(services);
        Repo<IUnitRepository, UnitRepository>(services);
        Repo<IBookingStatusRepository, BookingStatusRepository>(services);
        Repo<IAdvancedNoteRepository, AdvancedNoteRepository>(services);
        Repo<IComplaintCategoryRepository, ComplaintCategoryRepository>(services);
        Repo<IPaymentRepository, PaymentRepository>(services);
        Repo<IWarehouseRepository, WarehouseRepository>(services);
        Repo<ITaxAndServiceChargeRepository, TaxAndServiceChargeRepository>(services);
        Repo<IZoneRepository, ZoneRepository>(services);
        Repo<IFloorRepository, FloorRepository>(services);
        Repo<IRoomTypeRepository, RoomTypeRepository>(services);
        Repo<IServiceTypeRepository, ServiceTypeRepository>(services);
        Repo<IServiceRepository, ServiceRepository>(services);
        Repo<IHotelServiceBindingRepository, HotelServiceBindingRepository>(services);
        Repo<IShiftDefinitionRepository, ShiftDefinitionRepository>(services);
        Repo<IPartnerGroupRepository, PartnerGroupRepository>(services);
        Repo<IPartnerRepository, PartnerRepository>(services);
        Repo<INotificationTemplateRepository, NotificationTemplateRepository>(services);
        Repo<INotificationRuleRepository, NotificationRuleRepository>(services);
        Repo<ITimeSystemRepository, TimeSystemRepository>(services);

        // Đăng ký THẬT của module cho bộ phát và HAI bên nhận EV-18 (thứ tự đăng ký = thứ tự chạy).
        foreach (var descriptor in new ServiceCollection().AddPmsModule().Where(d => d.ServiceType == typeof(IEventPublisher) || d.ServiceType == typeof(IEventHandler<HotelCreatedEvent>)))
            ((IServiceCollection)services).Add(descriptor);
        _provider = services.BuildServiceProvider(validateScopes: true);
        _scope = _provider.CreateScope();

        Log = new SwitchableLogService(new LogService(new LogRepository(Db, _cache), new FakeCurrentUserService(departmentId) { UserId = UserId }));
        Service = new HotelService(
            ServiceLog,
            _scope.ServiceProvider.GetRequiredService<IHotelRepository>(),
            _scope.ServiceProvider.GetRequiredService<ITaxAndServiceChargeRepository>(),
            _scope.ServiceProvider.GetRequiredService<IWarehouseRepository>(),
            Log,
            Mock.Of<IResponseService>(),
            new HookableCurrentUserService(departmentId) { UserId = UserId },
            PTCoreMapping.CreateMapper(new PmsMappingProfile()),
            new TransactionExecutor(Db),
            new NoOpUserMappingService(),
            rig.Departments,
            new HotelServiceRig.FakeReferenceCounter(),
            new HotelResolverCache(),
            _scope.ServiceProvider.GetRequiredService<IEventPublisher>());
    }

    /// <summary>Người đang tạo khách sạn (Id người dùng) — mọi dòng của bộ chuẩn phải mang Id này (R-02-01-49).</summary>
    public const int UserId = 7;

    /// <summary>Nhật ký kỹ thuật của dịch vụ — lộ ngoại lệ mà <c>LogErrorAndReturn</c> đổi thành thông báo chung.</summary>
    public ListLogger<HotelService> ServiceLog { get; } = new();

    /// <summary>Lỗi kỹ thuật đã ghi (kèm mọi ngoại lệ lồng) — đưa vào thông điệp assertion.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= Microsoft.Extensions.Logging.LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + Flatten(e.Exception))));

    private static string Flatten(Exception exception)
    {
        var text = exception.GetType().Name + ": " + exception.Message;
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
            text += " <- " + inner.GetType().Name + ": " + inner.Message;
        return text + " @ " + exception.StackTrace?.Split((char)10).FirstOrDefault();
    }

    private HotelDefaultsRig Rig { get; }

    /// <summary>DbContext của request.</summary>
    public ProbeOperationalContext Db { get; }

    /// <summary>Ngữ cảnh khách sạn của request.</summary>
    public HotelContext HotelContext { get; }

    /// <summary>Nhật ký bọc LogService thật — đặt <c>Fail</c> để giả sự cố sau bước phát sự kiện.</summary>
    public SwitchableLogService Log { get; }

    /// <summary>Dịch vụ khách sạn THẬT.</summary>
    public HotelService Service { get; }

    /// <summary>Hai bên nhận EV-18 lấy từ đăng ký thật.</summary>
    public IReadOnlyList<IEventHandler<HotelCreatedEvent>> Handlers => _scope.ServiceProvider.GetServices<IEventHandler<HotelCreatedEvent>>().ToList();

    /// <summary>Thêm đơn vị rồi chạy K77 (ngày hệ thống bắt đầu hôm nay).</summary>
    /// <param name="code">Mã khách sạn.</param>
    /// <param name="departmentId">Đơn vị gắn với khách sạn.</param>
    /// <returns>Phản hồi của K77.</returns>
    public Task<APIResponse<HotelDTO>> CreateHotelAsync(string code = "KS01", int departmentId = 21)
    {
        Rig.Departments.Add(departmentId, code, "Khach san " + code);
        return Service.CreateHotel(HotelServiceRig.ValidCreate(code, "Khach san " + code));
    }

    private void Repo<TInterface, TImplementation>(IServiceCollection services) where TInterface : class where TImplementation : class, TInterface
        => services.AddScoped<TInterface>(_ => (TImplementation)Activator.CreateInstance(typeof(TImplementation), Db, _cache, HotelContext)!);

    /// <inheritdoc />
    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
        Db.Dispose();
        _cache.Dispose();
    }
}
