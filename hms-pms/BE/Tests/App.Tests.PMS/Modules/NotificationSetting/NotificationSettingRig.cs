using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.ShiftDefinition;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Common;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NotificationSetting;

/// <summary>
/// Giàn test HÀNH VI của module tham số gửi thông báo (#44): dùng lại SQLite in-memory dựng bằng đúng model EF thật của <see cref="RoomServiceRig"/> (đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2);
/// MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật.
/// </summary>
public sealed class NotificationSettingRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private int _logSequence;

    /// <summary>Hàm làm gì: dựng cơ sở dữ liệu + hai khách sạn. Trả về: không. Tác dụng phụ: mở kết nối SQLite.</summary>
    public NotificationSettingRig()
    {
        Base = new RoomServiceRig();
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("DepartmentMappingId", Dept1), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("DepartmentMappingId", Dept2), ("CreatedDate", "2026-01-01 00:00:00"));
    }

    /// <summary>Giàn dữ liệu nền dùng chung (truy vấn thô, gieo dòng).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/>. Tham số: <paramref name="departmentId"/> — đơn vị; <paramref name="logOverride"/> — bộ ghi nhật ký thay thế (mô phỏng lỗi ghi); <paramref name="beforeTransaction"/> — việc chạy một lần ngay trước giao dịch ghi; <paramref name="staleReadForWrite"/> — lần đọc để ghi đầu tiên trả «chưa có hàng»; <paramref name="afterTransaction"/> — việc chạy một lần ngay sau giao dịch ghi.
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="logOverride">Bộ ghi nhật ký thay thế; null = bộ thật của lõi.</param>
    /// <param name="beforeTransaction">Việc chạy MỘT LẦN ngay trước giao dịch ghi (người khác commit chen vào).</param>
    /// <param name="staleReadForWrite">Dùng <see cref="StaleReadNotificationSettingRepository"/>.</param>
    /// <param name="afterTransaction">Việc chạy MỘT LẦN ngay sau giao dịch ghi (người khác commit chen vào trước khi dịch vụ đọc tiếp).</param>
    /// <returns>Gói yêu cầu.</returns>
    public NotificationSettingRequest Request(int departmentId = Dept1, ILogService? logOverride = null, Action? beforeTransaction = null, bool staleReadForWrite = false, Action? afterTransaction = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = logOverride ?? new LogService(new LogRepository(db, _cache), user);
        ITransactionExecutor transaction = new TransactionExecutor(db);
        if (beforeTransaction is not null)
            transaction = new HookTransactionExecutor(transaction, beforeTransaction);
        if (afterTransaction is not null)
            transaction = new AfterTransactionExecutor(transaction, afterTransaction);

        INotificationHotelSettingRepository settings = staleReadForWrite ? new StaleReadNotificationSettingRepository(db, _cache, hotel) : new NotificationHotelSettingRepository(db, _cache, hotel);
        var service = new NotificationSettingService(
            new ListLogger<NotificationSettingService>(), settings, new NotificationRuleRepository(db, _cache, hotel),
            new NotificationLogRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel, logService, user, transaction);
        return new NotificationSettingRequest(db, service);
    }

    /// <summary>Hàm làm gì: lệnh Lưu hợp lệ mang chín giá trị MẶC ĐỊNH, không cờ xác nhận. Trả về: lệnh (đổi trường tuỳ ca). Tác dụng phụ: không.</summary>
    /// <returns>Lệnh Lưu.</returns>
    public static EditNotificationSettingCommand Command() => new()
    {
        GroupThreshold = "5",
        RetryCount = "3",
        RetryIntervalMinutes = "15",
        RetryWindowHours = "24",
        BatchWaitRetryCount = "5",
        BatchWaitMinutes = "2",
        ScanIntervalMinutes = "15",
        AddressRetentionDays = "3650",
        SendChannelOrderNotices = false,
    };

    /// <summary>Hàm làm gì: gieo MỘT quy tắc thông báo. Tham số: khách sạn, chuỗi loại, số nhắc, đang bật, mã kênh. Trả về: không. Tác dụng phụ: thêm dòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="triggerCode">Chuỗi mã loại.</param>
    /// <param name="leadOffset">Số nhắc.</param>
    /// <param name="active">Đang hoạt động.</param>
    /// <param name="channel">Kênh.</param>
    public void SeedRule(int hotelId, string triggerCode, int leadOffset, bool active = true, int channel = 0)
        => Base.SeedRaw("NotificationRule",
            ("HotelId", hotelId), ("TriggerCode", triggerCode), ("Channel", channel), ("TemplateId", null), ("LeadOffset", leadOffset),
            ("SendAtTime", null), ("IsActive", active ? 1 : 0), ("CreatedDate", "2026-01-01 00:00:00"), ("UpdatedDate", null), ("UpdatedUser", null));

    /// <summary>Hàm làm gì: gieo MỘT dòng nhật ký gửi cũ <paramref name="ageDays"/> ngày. Tham số: khách sạn, tuổi (ngày), địa chỉ, đã che. Trả về: không. Tác dụng phụ: thêm dòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="ageDays">Tuổi của dòng.</param>
    /// <param name="address">Địa chỉ nhận.</param>
    /// <param name="masked">Đã che.</param>
    public void SeedSendLog(int hotelId, int ageDays, string? address = "khach@example.test", bool masked = false)
        => Base.SeedRaw("NotificationLog",
            ("HotelId", hotelId), ("TriggerCode", "EV-01"), ("Channel", 0), ("TemplateId", null), ("ReservationId", null), ("ReservationRoomId", null),
            ("EInvoiceId", null), ("CustomerId", null), ("RecipientAddress", address), ("IsAddressMasked", masked ? 1 : 0), ("Status", 1),
            ("SentDate", null), ("PreviousLogId", null), ("DedupKey", $"k{++_logSequence}"),
            ("CreatedDate", AppClock.Now.AddDays(-ageDays).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));

    /// <summary>Hàm làm gì: số hàng tham số đã lưu (mọi khách sạn). Trả về: số hàng.</summary>
    /// <returns>Số hàng.</returns>
    public long SettingCount() => Base.Count("SELECT COUNT(*) FROM \"NotificationHotelSetting\"");

    /// <summary>Hàm làm gì: chín tham số đang lưu của MỘT khách sạn dạng chữ theo thứ tự ô trên màn. Tham số: Id khách sạn. Trả về: dòng chữ.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Dòng chữ.</returns>
    public string Row(int hotelId) => Base.Rows(
        "SELECT GroupThreshold, RetryCount, RetryIntervalMinutes, RetryWindowHours, BatchWaitRetryCount, BatchWaitMinutes, ScanIntervalMinutes, AddressRetentionDays, SendChannelOrderNotices " +
        $"FROM \"NotificationHotelSetting\" WHERE HotelId = {hotelId}").Single();

    /// <summary>Hàm làm gì: các dòng nhật ký (cột <c>Action</c>) theo thứ tự ghi. Trả về: các dòng chữ.</summary>
    /// <returns>Các dòng nhật ký.</returns>
    public List<string> LogLines() => Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <summary>Hàm làm gì: cặp «ObjectId|DepartmentId» khác nhau của các dòng nhật ký. Trả về: các cặp.</summary>
    /// <returns>Các cặp.</returns>
    public List<string> LogTargets() => Base.Rows("SELECT DISTINCT ObjectId, DepartmentId FROM \"Log\" ORDER BY ObjectId");

    /// <summary>Hàm làm gì: dọn DbContext, cache và giàn nền. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
