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
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// Giàn thử module giá theo giờ: SQLite in-memory (một kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (bộ lọc phạm vi khách sạn) + repository, <c>HotelContext</c>, <c>TransactionExecutor</c>, <c>LogService</c>, <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn (đơn vị <see cref="Dept1"/> → 1, <see cref="Dept2"/> → 2), mỗi khách sạn có loại phòng và nhóm nguồn khách nạp bằng SQL thô. Bảng so sánh bỏ dấu của SQL Server được khai trên SQLite chỉ để câu truy vấn chạy được (so theo byte).
/// </summary>
public sealed class TicketPriceForHourRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người dùng đang đăng nhập.</summary>
    public const int ActorId = 7;

    /// <summary>Phút ân hạn của khách sạn.</summary>
    public const int MinutesBlock = 10;

    /// <summary>Loại phòng 1 / 2 của khách sạn 1 và loại phòng của khách sạn 2.</summary>
    public const int Deluxe = 101, Suite = 102, OtherHotelRoomType = 201;

    /// <summary>Nhóm 1 / 2 (đang Sử dụng), nhóm 3 (ngừng) của khách sạn 1 và nhóm của khách sạn 2.</summary>
    public const int Walkin = 501, Ota = 502, StoppedGroup = 503, OtherHotelGroup = 601;

    /// <summary>Một ngày Thứ hai dùng cho tra giá.</summary>
    public static readonly DateTime Monday = new(2026, 11, 30);

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng schema + dữ liệu nền.</summary>
    public TicketPriceForHourRig()
    {
        HttpContextStub.EnsureInit();
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Connection.CreateCollation(AccentInsensitiveSearch.Collation, (a, b) => string.CompareOrdinal(a, b));
        using (var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options))
            schema.Database.EnsureCreated();

        foreach (var (id, department) in new[] { (1, Dept1), (2, Dept2) })
            Execute($"INSERT INTO \"Hotel\" (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) VALUES ({id}, 'KS{id}', {department}, 'Khach san {id}', '0100000000', '14:00', '12:00', {MinutesBlock}, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0)");

        SeedRoomType(Deluxe, 1, "DLX", "Deluxe");
        SeedRoomType(Suite, 1, "SUT", "Suite");
        SeedRoomType(OtherHotelRoomType, 2, "STD", "Standard");

        foreach (var (id, hotel, code, name, active) in new[] { (Walkin, 1, "LE", "Khach le", 1), (Ota, 1, "OTA", "Kenh OTA", 1), (StoppedGroup, 1, "CU", "Nhom cu", 0), (OtherHotelGroup, 2, "LE", "Khach le", 1) })
            Execute($"INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES ({id}, {hotel}, '{code}', '{name}', {active}, 0, '2026-01-01 00:00:00', 0)");
    }

    /// <summary>Kết nối SQLite giữ mở.</summary>
    public SqliteConnection Connection { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> trên repository thật. Tham số: <paramref name="departmentId"/>; <paramref name="counter"/> — bộ đếm DC-12 (mặc định bản thật trả rỗng);
    /// <paramref name="itemRepository"/> — bộ bọc repository mốc để dựng tình huống đua; <paramref name="interceptors"/> — chen vào lúc lưu. Trả về: request. Tác dụng phụ: mở context trên kết nối chung.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="counter">Bộ đếm tham chiếu.</param>
    /// <param name="itemRepository">Bọc repository mốc.</param>
    /// <param name="interceptors">Interceptor của EF.</param>
    /// <returns>Request giả.</returns>
    /// <summary>Log kỹ thuật của executor lô của lần <c>Request</c> gần nhất — ca test kiểm «không LogError giả» (A-145: từ chối nghiệp vụ trong lô là <see cref="PTCore.Domain.Core.BatchRowException"/>).</summary>
    public Moq.Mock<ILogger<BatchActionExecutor>> ExecutorLog { get; private set; } = new();

    /// <summary>Số lần executor lô của lần <c>Request</c> gần nhất ghi log mức Error.</summary>
    public int ExecutorErrors => ExecutorLog.Invocations.Count(i => i.Method.Name == nameof(ILogger.Log) && i.Arguments[0] is LogLevel level && level >= LogLevel.Error);

    public TicketPriceForHourRequest Request(
        int departmentId = Dept1,
        ITicketPriceForHourReferenceCounter? counter = null,
        Func<ITicketPriceForHourItemRepository, ITicketPriceForHourItemRepository>? itemRepository = null,
        params IInterceptor[] interceptors)
    {
        var builder = new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection);
        if (interceptors.Length > 0) builder.AddInterceptors(interceptors);
        var db = new ProbeOperationalContext(builder.Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 }), NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new TransactionExecutor(db);
        var headers = new TicketPriceForHourRepository(db, _cache, hotel);
        ITicketPriceForHourItemRepository items = new TicketPriceForHourItemRepository(db, _cache);
        if (itemRepository != null) items = itemRepository(items);
        var settings = new TicketPriceHourSettingRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var days = new TicketPriceForDayRepository(db, _cache, hotel);
        var surcharges = new TicketPriceEALCheckInRepository(db, _cache, hotel);
        var surchargeItems = new TicketPriceEALCheckInItemRepository(db, _cache);
        var events = new TicketPriceForHourRecordingPublisher();
        var references = counter ?? new NoTicketPriceForHourReferenceCounter();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Moq.Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, (ExecutorLog = new Moq.Mock<ILogger<BatchActionExecutor>>()).Object);

        var serviceLog = new ListLogger<TicketPriceForHourService>();
        var itemLog = new ListLogger<TicketPriceForHourItemService>();
        var settingLog = new ListLogger<TicketPriceHourSettingService>();
        var service = new TicketPriceForHourService(serviceLog, headers, items, settings, roomTypes, groups, references, events, logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var itemService = new TicketPriceForHourItemService(itemLog, items, headers, references, events, logService, response, mapper, transaction);
        var settingService = new TicketPriceHourSettingService(settingLog, settings, headers, items, surcharges, surchargeItems, days, roomTypes, groups, events, logService, user, transaction, hotel);
        var lookup = new HourPriceLookup(headers, items, settings, days, roomTypes, groups, new HotelRepository(db, _cache), hotel);
        return new TicketPriceForHourRequest(db, hotel, service, itemService, settingService, lookup, events, serviceLog, itemLog, settingLog, headers);
    }

    /// <summary>Thêm tiêu đề bằng dịch vụ; khẳng định thành công.</summary>
    /// <param name="name">Tên.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="partnerGroupId">Nhóm.</param>
    /// <param name="departmentId">Đơn vị.</param>
    /// <returns>Id tiêu đề.</returns>
    public async Task<int> CreateHeaderAsync(string name, int roomTypeId = Deluxe, int partnerGroupId = Walkin, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(new CreateTicketPriceForHourCommand { Name = name, RoomTypeId = roomTypeId, PartnerGroupId = partnerGroupId });
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Lệnh thêm mốc với bảy giá bằng <paramref name="price"/> + chỉ số thứ (Thứ hai = +1 … Chủ nhật = +7) để phân biệt cột.</summary>
    /// <param name="headerId">Tiêu đề.</param>
    /// <param name="hour">Giờ.</param>
    /// <param name="price">Giá gốc.</param>
    /// <returns>Lệnh.</returns>
    public static CreateTicketPriceForHourItemCommand NewItem(int headerId, int hour, decimal price = 100000) => new()
    {
        TicketPriceForHourId = headerId,
        Hour = hour,
        PriceMonday = price + 1,
        PriceTuesday = price + 2,
        PriceWednesday = price + 3,
        PriceThursday = price + 4,
        PriceFriday = price + 5,
        PriceSaturday = price + 6,
        PriceSunday = price + 7,
    };

    /// <summary>Lệnh sửa mốc chép từ lệnh thêm.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="source">Giá trị.</param>
    /// <returns>Lệnh sửa.</returns>
    public EditTicketPriceForHourItemCommand EditOf(int id, CreateTicketPriceForHourItemCommand source) => new()
    {
        Id = id,
        TicketPriceForHourId = source.TicketPriceForHourId,
        Hour = source.Hour,
        PriceMonday = source.PriceMonday,
        PriceTuesday = source.PriceTuesday,
        PriceWednesday = source.PriceWednesday,
        PriceThursday = source.PriceThursday,
        PriceFriday = source.PriceFriday,
        PriceSaturday = source.PriceSaturday,
        PriceSunday = source.PriceSunday,
        Expected = ExpectedOf(id),
    };

    /// <summary>Thêm mốc bằng dịch vụ; khẳng định thành công.</summary>
    /// <param name="headerId">Tiêu đề.</param>
    /// <param name="hour">Giờ.</param>
    /// <param name="price">Giá gốc.</param>
    /// <param name="departmentId">Đơn vị.</param>
    /// <returns>Id mốc.</returns>
    public async Task<int> CreateItemAsync(int headerId, int hour, decimal price = 100000, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        var response = await request.Items.Create(NewItem(headerId, hour, price));
        if (!response.Status) throw new InvalidOperationException("Create mốc thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Bật tiêu đề bằng dịch vụ; khẳng định thành công.</summary>
    /// <param name="headerId">Tiêu đề.</param>
    /// <param name="name">Tên hiện tại.</param>
    /// <returns>Tác vụ.</returns>
    public async Task ActivateAsync(int headerId, string name)
    {
        var request = Request();
        var response = await request.Service.Edit(new EditTicketPriceForHourCommand { Id = headerId, Name = name, IsActive = true, ExpectedUpdatedDate = Stamp(headerId) });
        if (!response.Status) throw new InvalidOperationException("Bật thất bại: " + response.Message + " " + request.Errors);
    }

    /// <summary>Tạo tiêu đề đã bật có các mốc cho trước.</summary>
    /// <param name="name">Tên.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="partnerGroupId">Nhóm.</param>
    /// <param name="hours">Giờ các mốc; giá gốc của mốc = giờ × 1000.</param>
    /// <returns>Id tiêu đề.</returns>
    public async Task<int> CreateActiveAsync(string name, int roomTypeId, int partnerGroupId, params int[] hours)
    {
        var id = await CreateHeaderAsync(name, roomTypeId, partnerGroupId);
        foreach (var hour in hours)
            await CreateItemAsync(id, hour, hour * 1000);
        await ActivateAsync(id, name);
        return id;
    }

    /// <summary>Nạp một loại phòng.</summary>
    /// <param name="id">Id.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    public void SeedRoomType(int id, int hotelId, string code, string name)
        => Execute($"INSERT INTO \"RoomType\" (Id, HotelId, Code, Name, GuestNumber, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({id}, {hotelId}, '{code}', '{name}', 2, 0, 1, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp một ô giá ngày.</summary>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="partnerGroupId">Nhóm.</param>
    /// <param name="date">Ngày.</param>
    /// <param name="price">Giá.</param>
    /// <param name="isNet">Cờ NET (trống được).</param>
    /// <param name="hotelId">Khách sạn.</param>
    public void SeedDayPrice(int roomTypeId, int partnerGroupId, DateTime date, int price, string isNet = "1", int hotelId = 1)
        => Execute($"INSERT INTO \"TicketPriceForDay\" (HotelId, PartnerGroupId, RoomTypeId, \"Date\", Price, IsNET, CreatedDate, CreatedUser) VALUES ({hotelId}, {partnerGroupId}, {roomTypeId}, '{date:yyyy-MM-dd} 00:00:00', {price}, {isNet}, '2026-01-01 00:00:00', 0)");

    /// <summary>Đặt tham số giá giờ của khách sạn (nạp thẳng).</summary>
    /// <param name="mode">Cách chọn mốc.</param>
    /// <param name="afterHours">Số giờ chuyển giá ngày.</param>
    /// <param name="hotelId">Khách sạn.</param>
    public void SeedSetting(EHourTierMode mode, int? afterHours = null, int hotelId = 1)
        => Execute($"INSERT INTO \"TicketPriceHourSetting\" (HotelId, HourTierMode, HourToDayAfterHours, CreatedDate, CreatedUser) VALUES ({hotelId}, {(int)mode}, {(afterHours is { } hours ? hours.ToString() : "NULL")}, '2026-01-01 00:00:00', 0)");

    /// <summary>Nội dung nhật ký từ dòng thứ <paramref name="skip"/>.</summary>
    /// <param name="skip">Số dòng bỏ qua.</param>
    /// <returns>Các dòng «Object|ObjectId|Action».</returns>
    public List<string> Logs(int skip = 0) => Rows($"SELECT Object, ObjectId, Action FROM \"Log\" ORDER BY Id LIMIT -1 OFFSET {skip}");

    /// <summary>Mốc khoá lạc quan của tiêu đề đọc thẳng CSDL (<c>UpdatedDate ?? CreatedDate</c>, bỏ qua phạm vi khách sạn) — giá trị giao diện gửi lại ở lệnh Sửa (A-141 / A-142).</summary>
    /// <param name="headerId">Id tiêu đề.</param>
    /// <returns>Mốc; null khi không còn dòng.</returns>
    public DateTime? Stamp(int headerId) => ReadDate($"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"TicketPriceForHour\" WHERE Id = {headerId}");

    /// <summary>Mốc khoá lạc quan của dòng tham số giá giờ của một khách sạn (null khi chưa có dòng) — A-142.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Mốc hoặc null.</returns>
    public DateTime? SettingStamp(int hotelId = 1) => ReadDate($"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"TicketPriceHourSetting\" WHERE HotelId = {hotelId}");

    /// <summary>Bản chụp giờ + bảy giá ĐANG LƯU của một mốc (đọc thẳng CSDL) — giá trị giao diện gửi lại ở lệnh Sửa mốc (A-142); null khi không còn mốc.</summary>
    /// <param name="itemId">Id mốc.</param>
    /// <returns>Bản chụp hoặc null.</returns>
    public TicketPriceItemExpected? ExpectedOf(int itemId)
    {
        var rows = Rows($"SELECT Hour, PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday FROM \"TicketPriceForHourItem\" WHERE Id = {itemId}");
        if (rows.Count == 0) return null;
        var v = rows[0].Split('|');
        decimal P(int i) => decimal.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
        return new TicketPriceItemExpected
        {
            Hour = int.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture),
            PriceMonday = P(1), PriceTuesday = P(2), PriceWednesday = P(3), PriceThursday = P(4), PriceFriday = P(5), PriceSaturday = P(6), PriceSunday = P(7),
        };
    }

    /// <summary>Đọc một ô ngày giờ từ câu SQL thô (chuỗi <c>datetime</c> của SQLite) — null khi không có dòng / ô trống.</summary>
    /// <param name="sql">Câu SELECT một cột.</param>
    /// <returns>Giá trị hoặc null.</returns>
    private DateTime? ReadDate(string sql)
    {
        var rows = Rows(sql);
        return rows.Count == 0 || string.IsNullOrEmpty(rows[0]) ? null : DateTime.Parse(rows[0], System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Đọc các dòng của một câu SQL thô, cột nối bằng <c>|</c>.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Các dòng.</returns>
    public List<string> Rows(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture))));
        return rows;
    }

    /// <summary>Đếm bằng câu <c>SELECT COUNT(*)</c>.</summary>
    /// <param name="sql">Câu đếm.</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    /// <summary>Chạy câu SQL thô không trả dòng.</summary>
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
}
