using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>
/// Giàn test HÀNH VI của <c>NotificationRuleService</c> (#43 — THEO KHÁCH SẠN): SQLite in-memory dựng bằng đúng model EF thật của <see cref="RoomServiceRig"/> + repository thật + dịch vụ lõi thật.
/// Đơn vị <see cref="Dept1"/> → khách sạn 1 (CÓ điện thoại), <see cref="Dept2"/> → khách sạn 2 (CÓ điện thoại). Mẫu / quy tắc / tham số nạp bằng SQL thô.
/// </summary>
public sealed class NotificationRuleRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    // Bộ nhớ chống gửi trùng dùng CHUNG giữa các request như khi chạy thật — dùng riêng mỗi request thì test không thấy kết quả bị nhớ.
    private readonly BatchIdempotencyStore _idempotency = new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
    private readonly List<IDisposable> _owned = [];
    private int _sequence;

    /// <summary>Dựng cơ sở dữ liệu + hai khách sạn.</summary>
    public NotificationRuleRig()
    {
        Base = new RoomServiceRig();
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("DepartmentMappingId", Dept1), ("Phone", "0900000001"), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("DepartmentMappingId", Dept2), ("Phone", "0900000002"), ("CreatedDate", "2026-01-01 00:00:00"));
    }

    /// <summary>Giàn dữ liệu nền dùng chung (truy vấn thô, gieo dòng).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>Bộ chặn lệnh SQL.</summary>
    public NotificationRuleCommandSpy Spy { get; } = new();

    /// <summary>Dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/>.</summary>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="failure">Lỗi ném thay cho giao dịch (mô phỏng deadlock); null = chạy thật.</param>
    /// <returns>Request giả.</returns>
    public NotificationRuleRequest Request(int departmentId = Dept1, Exception? failure = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).AddInterceptors(Spy).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new NotificationRuleTransactionProbe(new TransactionExecutor(db), failure);
        Spy.Transaction = transaction;
        var serviceLog = new ListLogger<NotificationRuleService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            _idempotency, transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new NotificationRuleService(
            serviceLog, new NotificationRuleRepository(db, _cache, hotel), new NotificationTemplateRepository(db, _cache, hotel),
            new NotificationHotelSettingRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel, logService, response, user, mapper, transaction, batch,
            new NoOpUserMappingService());
        return new NotificationRuleRequest(hotel, service, transaction, serviceLog);
    }

    /// <summary>Gieo một mẫu thông báo.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="trigger">Loại.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="active">Hoạt động.</param>
    /// <param name="code">Mã; null = tự đặt.</param>
    /// <param name="name">Tên; null = «Mẫu {mã}».</param>
    /// <returns>Id mẫu.</returns>
    public int SeedTemplate(int hotelId, ENotificationTriggerCode trigger = ENotificationTriggerCode.BookingConfirmed, ENotificationChannel channel = ENotificationChannel.Email, bool active = true,
        string? code = null, string? name = null)
    {
        code ??= $"TPL_{++_sequence}";
        return Base.SeedRaw("NotificationTemplate",
            ("HotelId", hotelId), ("Code", code), ("Name", name ?? "Mẫu " + code), ("TriggerCode", NotificationTriggerCodes.ToCode(trigger)), ("Channel", (int)channel),
            ("IsActive", active ? 1 : 0), ("CreatedDate", "2026-01-01 00:00:00"));
    }

    /// <summary>Gieo một quy tắc bằng SQL thô.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="triggerCode">Chuỗi mã loại.</param>
    /// <param name="channel">Kênh; null = dòng đăng ký.</param>
    /// <param name="templateId">Mẫu.</param>
    /// <param name="active">Hoạt động.</param>
    /// <param name="leadOffset">Số nhắc.</param>
    /// <param name="sendAt">Giờ gửi «HH:mm:ss».</param>
    /// <returns>Id quy tắc.</returns>
    public int SeedRule(int hotelId, string triggerCode, ENotificationChannel? channel, int? templateId, bool active = false, int? leadOffset = null, string? sendAt = null)
        => Base.SeedRaw("NotificationRule",
            ("HotelId", hotelId), ("TriggerCode", triggerCode), ("Channel", channel is { } value ? (int)value : null), ("TemplateId", templateId), ("LeadOffset", leadOffset), ("SendAtTime", sendAt),
            ("IsActive", active ? 1 : 0), ("CreatedDate", "2026-01-01 00:00:00"), ("UpdatedDate", null), ("UpdatedUser", null));

    /// <summary>Gieo một quy tắc của loại cho trước kèm mẫu mới đúng loại + kênh.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="trigger">Loại.</param>
    /// <param name="channel">Kênh.</param>
    /// <param name="active">Quy tắc hoạt động.</param>
    /// <param name="templateActive">Mẫu hoạt động.</param>
    /// <param name="leadOffset">Số nhắc.</param>
    /// <returns>Id quy tắc và Id mẫu.</returns>
    public (int Rule, int Template) SeedPair(int hotelId, ENotificationTriggerCode trigger = ENotificationTriggerCode.BookingConfirmed, ENotificationChannel channel = ENotificationChannel.Email,
        bool active = false, bool templateActive = true, int? leadOffset = null)
    {
        var template = SeedTemplate(hotelId, trigger, channel, templateActive);
        var sendAt = NotificationRuleRules.RequiresSendAt(trigger) ? "09:00:00" : null;
        return (SeedRule(hotelId, NotificationTriggerCodes.ToCode(trigger), channel, template, active, leadOffset, sendAt), template);
    }

    /// <summary>Gieo tham số gửi của một khách sạn.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="scanMinutes">Chu kỳ quét.</param>
    public void SeedSetting(int hotelId, int scanMinutes)
        => Base.SeedRaw("NotificationHotelSetting", ("HotelId", hotelId), ("ScanIntervalMinutes", scanMinutes), ("CreatedDate", "2026-01-01 00:00:00"), ("UpdatedDate", null), ("UpdatedUser", null));

    /// <summary>Xoá điện thoại và email của khách sạn.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    public void ClearContact(int hotelId) => Base.Execute($"UPDATE \"Hotel\" SET Phone = '  ', Email = NULL WHERE Id = {hotelId}");

    /// <summary>Lệnh Thêm hợp lệ (EV-01 Email).</summary>
    /// <param name="templateId">Mẫu.</param>
    /// <returns>Lệnh.</returns>
    public static CreateNotificationRuleCommand NewRule(int templateId) => new()
    {
        TriggerCode = ENotificationTriggerCode.BookingConfirmed,
        Channel = ENotificationChannel.Email,
        TemplateId = templateId,
        IsActive = true,
    };

    /// <summary>Lệnh Sửa giữ nguyên bản đang lưu.</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <param name="departmentId">Đơn vị.</param>
    /// <returns>Lệnh.</returns>
    public async Task<EditNotificationRuleCommand> EditOfAsync(int id, int departmentId = Dept1)
    {
        var current = (await Request(departmentId).Service.GetById(id)).Data!;
        return new EditNotificationRuleCommand
        {
            Id = current.Id,
            TriggerCode = current.TriggerCode,
            Channel = current.Channel,
            TemplateId = current.TemplateId,
            LeadOffset = current.LeadOffset,
            SendAtTime = current.SendAtTime,
            IsActive = current.IsActive,
            ExpectedUpdatedDate = current.UpdatedDate ?? current.CreatedDate,   // mốc lúc đọc (A-140 C2)
        };
    }

    /// <summary>Một hàng quy tắc dạng «HotelId|TriggerCode|Channel|TemplateId|LeadOffset|SendAtTime|IsActive|UpdatedUser».</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <returns>Dòng chữ.</returns>
    public string Row(int id) => Base.Rows(
        $"SELECT HotelId, TriggerCode, IFNULL(Channel, ''), IFNULL(TemplateId, ''), IFNULL(LeadOffset, ''), IFNULL(SendAtTime, ''), IsActive, IFNULL(UpdatedUser, '') FROM \"NotificationRule\" WHERE Id = {id}").Single();

    /// <summary>Số quy tắc đang lưu.</summary>
    /// <returns>Số hàng.</returns>
    public long RuleCount() => Base.Count("SELECT COUNT(*) FROM \"NotificationRule\"");

    /// <summary>Số quy tắc đang hoạt động.</summary>
    /// <returns>Số hàng.</returns>
    public long ActiveCount() => Base.Count("SELECT COUNT(*) FROM \"NotificationRule\" WHERE IsActive = 1");

    /// <summary>Các dòng nhật ký của MỘT quy tắc (bỏ dòng tổng kết lô có ObjectId 0).</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <returns>Các dòng.</returns>
    public List<string> LogLines(int id) => Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id.ToString(CultureInfo.InvariantCulture)}' ORDER BY Id");

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
