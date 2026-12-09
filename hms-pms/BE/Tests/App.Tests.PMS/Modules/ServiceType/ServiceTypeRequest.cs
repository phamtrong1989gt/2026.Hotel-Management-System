using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using ServiceTypeEntity = App.Modules.PMS.Domain.ServiceType;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// MỘT request của người dùng ở một khách sạn (xem <see cref="ServiceTypeRig.As"/>): <c>OperationalContext</c> thật + <c>HotelContext</c> thật đã phân giải (đơn vị → khách sạn qua resolver giả) + ba repository thật (<c>ServiceTypeRepository</c> có phạm vi,
/// <c>ServiceRepository</c>) + <c>TransactionExecutor</c> · <c>LogService</c> · <c>BatchActionExecutor</c> THẬT. Chỉ giả những thứ ngoài tầm: ánh xạ người dùng, <c>IResponseService</c> (<see cref="FakeResponseService"/> — chỉ <c>WithSearchPaged</c> thật), bộ dựng tệp .xlsx của lõi, bộ nhớ đệm / kho idempotency của lô.
/// </summary>
public sealed class ServiceTypeRequest : IDisposable
{
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    /// <summary>Dựng request ở đơn vị <paramref name="department"/> trên CSDL của <paramref name="rig"/>.</summary>
    /// <param name="rig">Giàn thử (CSDL dùng chung).</param>
    /// <param name="department">Đơn vị của vai trò đang dùng.</param>
    public ServiceTypeRequest(ServiceTypeRig rig, int department)
    {
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [ServiceTypeRig.Dept1] = ServiceTypeRig.Hotel1, [ServiceTypeRig.Dept2] = ServiceTypeRig.Hotel2 });
        HotelCtx = new HotelContext(new FakeCurrentUserService(department), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        HotelCtx.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter ở đầu action: đường ĐỒNG BỘ của repository chỉ ĐỌC giá trị đã nhớ
        Db = rig.NewDb();
        Db.Ambient = HotelCtx;

        var currentUser = new FakeCurrentUserService(department) { UserId = 7 };
        var log = new LogService(new LogRepository(Db, _cache), currentUser);
        var transaction = new App.Tests.PMS.Modules.Service.BeforeTransactionHook(
            new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(Db), rig.Isolations, () => { var inside = rig.InsideNextTransaction; rig.InsideNextTransaction = null; inside?.Invoke(Db); }),
            () => { var before = rig.BeforeNextTransaction; rig.BeforeNextTransaction = null; before?.Invoke(Db); });
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var response = new FakeResponseService(mapper);
        Repository = new ServiceTypeRepository(Db, _cache, HotelCtx);
        var batch = new BatchActionExecutor(
            Db, currentUser, log, new Moq.Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, NullLogger<BatchActionExecutor>.Instance);

        Service = new ServiceTypeService(
            ServiceLog, Repository, new ServiceRepository(Db, _cache, HotelCtx), log, response, currentUser, mapper, transaction, batch, new NoOpUserMappingService());
        Import = new ServiceTypeImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), Service, Repository, NullLogger<ServiceTypeImportService>.Instance);

        // Xuất Excel: ExportService THẬT của lõi (hai chế độ bộ lọc / SelectedIds); chỉ giả bộ dựng tệp .xlsx và cấu hình cột. Chế độ SelectedIds lấy repository có phạm vi từ DI như ở host.
        var excel = new Moq.Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("ServiceType", "export")).Returns(new AutoExportConfig { FileName = "DanhSachLoaiDichVu", Columns = [new() { PropertyName = "Code", Header = "Mã" }] });
        var provider = new ServiceCollection().AddSingleton<IEntityBaseRepository<ServiceTypeEntity>>(Repository).BuildServiceProvider();
        Exporter = new ExportService(provider, response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), log);
    }

    /// <summary>Dịch vụ xuất Excel của lõi (thật), cấu hình cột giả — dùng với <c>Service</c> làm nguồn tìm kiếm.</summary>
    public ExportService Exporter { get; }

    /// <summary>Ngữ cảnh khách sạn của request — <c>Violation</c> cho biết repository có ghi vi phạm (403 / 400) hay không.</summary>
    public HotelContext HotelCtx { get; }

    /// <summary><c>OperationalContext</c> thật của request.</summary>
    public ProbeOperationalContext Db { get; }

    /// <summary>Repository có phạm vi khách sạn (để kiểm đọc trực tiếp).</summary>
    public ServiceTypeRepository Repository { get; }

    /// <summary>Dịch vụ cần thử.</summary>
    public ServiceTypeService Service { get; }

    /// <summary>Bộ nhập Excel (keyed <c>"ServiceType"</c> ở host) — đường ghi từng dòng là <c>Service.Create</c>.</summary>
    public ServiceTypeImportService Import { get; }

    /// <summary>Nhật ký kỹ thuật của dịch vụ — lộ ngoại lệ mà <c>LogErrorAndReturn</c> đổi thành thông báo chung.</summary>
    public ListLogger<ServiceTypeService> ServiceLog { get; } = new();

    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));

    /// <summary>Lệnh Thêm loại Doanh thu hợp lệ (Gắn phòng = Có, không Loại thanh toán) — điểm xuất phát cho test.</summary>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateServiceTypeCommand Revenue(string code, string name) => new()
    {
        Code = code,
        Name = name,
        Nature = EServiceTypeNature.Revenue,
        RequireRoom = true,
    };

    /// <summary>Lệnh Thêm loại Thanh toán hợp lệ (Gắn phòng = Không, Loại thanh toán <paramref name="kind"/>).</summary>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="kind">Loại thanh toán.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateServiceTypeCommand Payment(string code, string name, EServiceTypePaymentKind kind = EServiceTypePaymentKind.Payment) => new()
    {
        Code = code,
        Name = name,
        Nature = EServiceTypeNature.Payment,
        RequireRoom = false,
        PaymentKind = kind,
    };

    /// <summary>Thêm loại qua <c>Service.Create</c> và khẳng định thành công.</summary>
    /// <param name="command">Lệnh thêm.</param>
    /// <returns>Id loại vừa tạo.</returns>
    public async Task<int> CreateAsync(CreateServiceTypeCommand command)
    {
        var response = await Service.Create(command);
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + Errors);
        return response.Data!.Id;
    }

    /// <summary>Lệnh Sửa KHÔNG ĐỔI GÌ so với bản ghi hiện có (giá trị đọc từ CSDL) — test sửa đúng MỘT trường rồi gửi.</summary>
    /// <param name="id">Id loại.</param>
    /// <returns>Lệnh sửa giữ nguyên mọi giá trị.</returns>
    public async Task<EditServiceTypeCommand> UnchangedEditAsync(int id)
    {
        var current = (await Service.GetById(id)).Data ?? throw new InvalidOperationException("Không đọc được loại " + id + " " + Errors);
        return new EditServiceTypeCommand
        {
            Id = id,
            Code = current.Code,
            Name = current.Name,
            Nature = current.Nature,
            RequireRoom = current.RequireRoom,
            PaymentKind = current.PaymentKind,
            Status = current.Status,
        };
    }

    /// <summary>Hàm làm gì: gọi Sửa như giao diện — gửi lại mốc ĐANG lưu (<c>UpdatedDate ?? CreatedDate</c>) khi lệnh chưa gán <c>ExpectedUpdatedDate</c> (A-140 C2). Tham số: <paramref name="model"/> — lệnh sửa. Trả về: phản hồi của dịch vụ. Tác dụng phụ: một câu SELECT + lệnh Sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <returns>Phản hồi Sửa.</returns>
    public Task<PTCore.Domain.Core.APIResponse<App.Modules.PMS.Application.DTO.ServiceTypeDTO>> EditStamped(EditServiceTypeCommand model)
    {
        model.ExpectedUpdatedDate ??= App.Tests.PMS.Modules.Zone.EditStampReader.Of<ServiceTypeEntity>(Db, model.Id);
        return Service.Edit(model);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Db.Dispose();
        _cache.Dispose();
    }
}
