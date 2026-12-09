using System.Data;
using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>
/// Giàn thử cho <c>NotificationTemplateService</c> (#42 — THEO KHÁCH SẠN): SQLite in-memory + <c>OperationalContext</c> thật (qua <see cref="NotificationTemplateTestContext"/>) + ba repository thật + dịch vụ lõi thật.
/// Đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2. Quy tắc / nhật ký gửi nạp bằng SQL thô (#43 / #45 chưa có dịch vụ ghi).
/// </summary>
public sealed class NotificationTemplateServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người dùng đang đăng nhập.</summary>
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    // Bộ nhớ chống gửi trùng dùng CHUNG giữa các request như khi chạy thật (bộ đệm phân tán) — dùng riêng mỗi request thì test không thấy kết quả bị nhớ.
    private readonly BatchIdempotencyStore _idempotency = new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
    private readonly List<IDisposable> _owned = [];
    private int _dedup;

    /// <summary>Dựng giàn thử + schema.</summary>
    public NotificationTemplateServiceRig()
    {
        HttpContextStub.EnsureInit();
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new NotificationTemplateTestContext(Options_());
        schema.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở.</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả.</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả.</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>Mỗi lần dịch vụ đếm quy tắc trỏ tới mẫu: (chỉ đếm quy tắc hoạt động, mức cô lập của giao dịch đang chạy — null = ngoài giao dịch).</summary>
    public List<(bool ActiveOnly, IsolationLevel? Isolation)> RuleCounts { get; } = [];

    /// <summary>Dựng một request của vai trò thuộc đơn vị <paramref name="departmentId"/>.</summary>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="countFailure">Ngoại lệ ném ra khi dịch vụ đếm quy tắc (mô phỏng deadlock trong giao dịch SERIALIZABLE của lượt Tắt — A-140); null = đếm thật.</param>
    /// <returns>Request giả.</returns>
    public NotificationTemplateRequest Request(int departmentId, Exception? countFailure = null)
    {
        var db = new NotificationTemplateTestContext(Options_());
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        var rules = new NotificationRuleRepository(db, _cache, hotel);
        var observedRules = new Mock<INotificationRuleRepository>(MockBehavior.Strict);
        observedRules.Setup(x => x.CountByTemplateAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<int> ids, bool activeOnly, CancellationToken ct) =>
            {
                RuleCounts.Add((activeOnly, transaction.Current));
                if (countFailure is not null)
                    throw countFailure;
                return rules.CountByTemplateAsync(ids, activeOnly, ct);
            });
        var serviceLog = new ListLogger<NotificationTemplateService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            _idempotency,
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new NotificationTemplateService(
            serviceLog, new NotificationTemplateRepository(db, _cache, hotel), observedRules.Object,
            new NotificationLogRepository(db, _cache, hotel), logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        return new NotificationTemplateRequest(db, hotel, service, serviceLog);
    }

    /// <summary>Lệnh Thêm hợp lệ (mẫu Email của EV-01).</summary>
    /// <param name="code">Mã.</param>
    /// <param name="isActive">Hoạt động.</param>
    /// <returns>Lệnh.</returns>
    public static CreateNotificationTemplateCommand NewTemplate(string code, bool isActive = true) => new()
    {
        Code = code,
        Name = "Mẫu " + code,
        TriggerCode = ENotificationTriggerCode.BookingConfirmed,
        Channel = ENotificationChannel.Email,
        Subject = "Xác nhận {{BookingReference}}",
        BodyTemplate = "Kính gửi {{GuestName}}",
        IsActive = isActive,
    };

    /// <summary>Thêm mẫu bằng dịch vụ; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="code">Mã.</param>
    /// <param name="isActive">Hoạt động.</param>
    /// <returns>Id.</returns>
    public async Task<int> CreateAsync(int departmentId, string code, bool isActive = true)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewTemplate(code, isActive));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Lệnh Sửa hợp lệ dựng từ bản đang lưu (nạp qua dịch vụ).</summary>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="id">Id mẫu.</param>
    /// <returns>Lệnh giữ nguyên mọi trường.</returns>
    public async Task<EditNotificationTemplateCommand> EditOfAsync(int departmentId, int id)
    {
        var current = (await Request(departmentId).Service.GetById(id)).Data!;
        return new EditNotificationTemplateCommand
        {
            Id = current.Id,
            Code = current.Code,
            TriggerCode = current.TriggerCode,
            Channel = current.Channel,
            Name = current.Name,
            Subject = current.Subject,
            BodyTemplate = current.BodyTemplate!,
            IsActive = current.IsActive,
            RowVersion = current.RowVersion,
        };
    }

    /// <summary>Nạp thẳng một quy tắc thông báo trỏ tới mẫu.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="templateId">Mẫu.</param>
    /// <param name="active">Hoạt động.</param>
    public void SeedRule(int hotelId, int templateId, bool active = true)
        => Execute($"INSERT INTO \"NotificationRule\" (HotelId, TriggerCode, Channel, TemplateId, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, 'LOAI_{++_dedup}', 0, {templateId}, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp thẳng một dòng nhật ký gửi dùng mẫu.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="templateId">Mẫu.</param>
    public void SeedLog(int hotelId, int templateId)
        => Execute($"INSERT INTO \"NotificationLog\" (HotelId, TriggerCode, Channel, TemplateId, IsAddressMasked, Status, DedupKey, AttemptNo, IsManualResend, IsHighAlert, CreatedDate) VALUES ({hotelId}, 'EV-01', 0, {templateId}, 0, 1, 'K{++_dedup}', 1, 0, 0, '2026-01-01 00:00:00')");

    /// <summary>Đọc hàng dạng chuỗi nối «|».</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Các hàng.</returns>
    public List<string> Rows(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))));
        return rows;
    }

    /// <summary>Đọc một số.</summary>
    /// <param name="sql">Câu SELECT một ô.</param>
    /// <returns>Số.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Chạy một câu lệnh thô.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    /// <summary>Bộ ghi câu SQL mọi request đã chạy (dùng lại bộ ghi của giàn quy tắc) — để khẳng định danh sách KHÔNG đọc cột BodyTemplate (A-140).</summary>
    public App.Tests.PMS.Modules.NotificationRule.NotificationRuleCommandSpy Spy { get; } = new();

    private DbContextOptions<OperationalContext> Options_() => new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).AddInterceptors(Spy).Options;
}
