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
/// Giàn thử module giá theo giờ: SQLite in-memory (một kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (bộ lọc phạm vi khách sạn) + repository, <c>HotelContext</c>, <c>TransactionExecutor</c>, <c>LogService</c> THẬT.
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
    /// <paramref name="interceptors"/> — chen vào lúc lưu. Trả về: request. Tác dụng phụ: mở context trên kết nối chung.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="counter">Bộ đếm tham chiếu.</param>
    /// <param name="interceptors">Interceptor của EF.</param>
    /// <returns>Request giả.</returns>
    public TicketPriceForHourRequest Request(
        int departmentId = Dept1,
        ITicketPriceForHourReferenceCounter? counter = null,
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
        var items = new TicketPriceForHourItemRepository(db, _cache);
        var settings = new TicketPriceHourSettingRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var days = new TicketPriceForDayRepository(db, _cache, hotel);
        var surcharges = new TicketPriceEALCheckInRepository(db, _cache, hotel);
        var surchargeItems = new TicketPriceEALCheckInItemRepository(db, _cache);
        var events = new TicketPriceForHourRecordingPublisher();
        var references = counter ?? new NoTicketPriceForHourReferenceCounter();

        var serviceLog = new ListLogger<TicketPriceForHourService>();
        var settingLog = new ListLogger<TicketPriceHourSettingService>();
        var service = new TicketPriceForHourService(serviceLog, headers, items, settings, roomTypes, groups, new HotelRepository(db, _cache), hotel, references, events, logService, user, mapper, transaction);
        var settingService = new TicketPriceHourSettingService(settingLog, settings, headers, items, surcharges, surchargeItems, days, roomTypes, groups, events, logService, user, transaction, hotel);
        var lookup = new HourPriceLookup(headers, items, settings, days, roomTypes, groups, new HotelRepository(db, _cache), hotel);
        return new TicketPriceForHourRequest(db, hotel, service, settingService, lookup, events, serviceLog, settingLog, headers);
    }

    /// <summary>Lệnh TẠO bảng.</summary>
    public static SaveTicketPriceForHourTableCommand NewTable(string name, int roomTypeId = Deluxe, int partnerGroupId = Walkin, bool isActive = false, params TicketPriceForHourTierCommand[] tiers) => new()
    {
        Name = name,
        RoomTypeId = roomTypeId,
        PartnerGroupId = partnerGroupId,
        IsActive = isActive,
        Items = [.. tiers],
    };

    /// <summary>Một mốc mới với bảy giá bằng <paramref name="price"/> + chỉ số thứ (Thứ hai = +1 … Chủ nhật = +7) để phân biệt cột.</summary>
    public static TicketPriceForHourTierCommand Tier(int hour, decimal price = 100000, int? id = null) => new()
    {
        Id = id,
        Hour = hour,
        PriceMonday = price + 1,
        PriceTuesday = price + 2,
        PriceWednesday = price + 3,
        PriceThursday = price + 4,
        PriceFriday = price + 5,
        PriceSaturday = price + 6,
        PriceSunday = price + 7,
    };

    /// <summary>Lệnh SỬA dựng từ dữ liệu đang lưu (đọc thẳng CSDL) — đúng thứ giao diện gửi lại khi chưa đổi gì.</summary>
    public SaveTicketPriceForHourTableCommand TableOf(int tableId)
    {
        var header = Rows($"SELECT Name, IsActive, RoomTypeId, PartnerGroupId FROM \"TicketPriceForHour\" WHERE Id = {tableId}").Single().Split('|');
        var rows = Rows($"SELECT Id, Hour, PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday FROM \"TicketPriceForHourItem\" WHERE TicketPriceForHourId = {tableId} ORDER BY Hour");
        return new SaveTicketPriceForHourTableCommand
        {
            Id = tableId,
            Name = header[0],
            IsActive = header[1] == "1",
            RoomTypeId = int.Parse(header[2], System.Globalization.CultureInfo.InvariantCulture),
            PartnerGroupId = int.Parse(header[3], System.Globalization.CultureInfo.InvariantCulture),
            ExpectedUpdatedDate = Stamp(tableId),
            Items = rows.Select(row =>
            {
                var v = row.Split('|');
                decimal P(int i) => decimal.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
                return new TicketPriceForHourTierCommand
                {
                    Id = int.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture),
                    Hour = int.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture),
                    PriceMonday = P(2), PriceTuesday = P(3), PriceWednesday = P(4), PriceThursday = P(5), PriceFriday = P(6), PriceSaturday = P(7), PriceSunday = P(8),
                };
            }).ToList(),
        };
    }

    /// <summary>Lưu bảng bằng dịch vụ (đủ quyền xoá); khẳng định thành công.</summary>
    /// <returns>Id bảng.</returns>
    public async Task<int> SaveAsync(SaveTicketPriceForHourTableCommand command, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        var response = await request.Service.SaveTableAsync(command, canRemoveTiers: true);
        if (!response.Status) throw new InvalidOperationException("Lưu bảng thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Thêm bảng chưa áp dụng, chưa có mốc.</summary>
    /// <returns>Id bảng.</returns>
    public Task<int> CreateHeaderAsync(string name, int roomTypeId = Deluxe, int partnerGroupId = Walkin, int departmentId = Dept1)
        => SaveAsync(NewTable(name, roomTypeId, partnerGroupId), departmentId);

    /// <summary>Thêm một mốc vào bảng.</summary>
    /// <returns>Id mốc.</returns>
    public async Task<int> CreateItemAsync(int tableId, int hour, decimal price = 100000, int departmentId = Dept1)
    {
        var command = TableOf(tableId);
        command.Items!.Add(Tier(hour, price));
        await SaveAsync(command, departmentId);
        return (int)Count($"SELECT Id FROM \"TicketPriceForHourItem\" WHERE TicketPriceForHourId = {tableId} AND Hour = {hour}");
    }

    /// <summary>Bật «đang áp dụng».</summary>
    public async Task ActivateAsync(int tableId)
    {
        var command = TableOf(tableId);
        command.IsActive = true;
        await SaveAsync(command);
    }

    /// <summary>Tạo bảng đang áp dụng có các mốc cho trước; giá gốc của mốc = giờ × 1000.</summary>
    /// <returns>Id bảng.</returns>
    public Task<int> CreateActiveAsync(string name, int roomTypeId, int partnerGroupId, params int[] hours)
        => SaveAsync(NewTable(name, roomTypeId, partnerGroupId, true, [.. hours.Select(hour => Tier(hour, hour * 1000))]));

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
