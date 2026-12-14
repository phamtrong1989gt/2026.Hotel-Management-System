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
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Giàn test phụ phí đến sớm / về muộn: SQLite trong bộ nhớ + repository và dịch vụ THẬT; hai khách sạn, loại phòng và nhóm đối tác mẫu.</summary>
public sealed class TicketPriceEarlyLateRig : IDisposable
{
    public const int Dept1 = 11;

    public const int Dept2 = 22;

    public const int ActorId = 7;

    public const int MinutesBlock = 10;

    public const int Deluxe = 101, Suite = 102, OtherHotelRoomType = 201;

    public const int Walkin = 501, Ota = 502, StoppedGroup = 503, OtherHotelGroup = 601;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public TicketPriceEarlyLateRig()
    {
        HttpContextStub.EnsureInit();
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using (var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options))
            schema.Database.EnsureCreated();

        foreach (var (id, department) in new[] { (1, Dept1), (2, Dept2) })
            Execute($"INSERT INTO \"Hotel\" (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) VALUES ({id}, 'KS{id}', {department}, 'Khach san {id}', '0100000000', '14:00', '12:00', {MinutesBlock}, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0)");

        foreach (var (id, hotel, code, name) in new[] { (Deluxe, 1, "DLX", "Deluxe"), (Suite, 1, "SUT", "Suite"), (OtherHotelRoomType, 2, "STD", "Standard") })
            Execute($"INSERT INTO \"RoomType\" (Id, HotelId, Code, Name, GuestNumber, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({id}, {hotel}, '{code}', '{name}', 2, 0, 1, '2026-01-01 00:00:00', 0)");

        foreach (var (id, hotel, code, name, active) in new[] { (Walkin, 1, "LE", "Khach le", 1), (Ota, 1, "OTA", "Kenh OTA", 1), (StoppedGroup, 1, "CU", "Nhom cu", 0), (OtherHotelGroup, 2, "LE", "Khach le", 1) })
            Execute($"INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES ({id}, {hotel}, '{code}', '{name}', {active}, 0, '2026-01-01 00:00:00', 0)");
    }

    public SqliteConnection Connection { get; }

    public TicketPriceEarlyLateRequest Request(int departmentId = Dept1, ITicketPriceEALReferenceCounter? counter = null, params IInterceptor[] interceptors)
    {
        var builder = new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection);
        if (interceptors.Length > 0) builder.AddInterceptors(interceptors);
        var db = new ProbeOperationalContext(builder.Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 }), NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var headers = new TicketPriceEALCheckInRepository(db, _cache, hotel);
        var items = new TicketPriceEALCheckInItemRepository(db, _cache);
        var settings = new TicketPriceHourSettingRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var hotels = new HotelRepository(db, _cache);
        var events = new TicketPriceEarlyLateRecordingPublisher();
        var serviceLog = new ListLogger<TicketPriceEALCheckInService>();
        var service = new TicketPriceEALCheckInService(serviceLog, headers, items, settings, roomTypes, groups, hotels, hotel,
            counter ?? new NoTicketPriceEALReferenceCounter(), events, new LogService(new LogRepository(db, _cache), user), user,
            PTCoreMapping.CreateMapper(new PmsMappingProfile()), new TransactionExecutor(db));
        var lookup = new EarlyLatePriceLookup(headers, items, settings, roomTypes, groups, hotels);
        return new TicketPriceEarlyLateRequest(db, hotel, service, lookup, events, serviceLog);
    }

    public static SaveTicketPriceEALTableCommand NewTable(string name, int roomTypeId = Deluxe, int partnerGroupId = Walkin, bool isActive = false, params TicketPriceEALTierCommand[] tiers) => new()
    {
        Name = name,
        RoomTypeId = roomTypeId,
        PartnerGroupId = partnerGroupId,
        IsActive = isActive,
        Items = [.. tiers],
    };

    public static TicketPriceEALTierCommand Early(int hour, decimal price = 100000, int? id = null) => Tier(ETicketPriceEALCheckInItemType.CheckInSom, hour, price, id);

    public static TicketPriceEALTierCommand Late(int hour, decimal price = 100000, int? id = null) => Tier(ETicketPriceEALCheckInItemType.CheckOutMuon, hour, price, id);

    public static TicketPriceEALTierCommand Tier(ETicketPriceEALCheckInItemType type, int hour, decimal price = 100000, int? id = null) => new()
    {
        Id = id,
        Type = type,
        Hour = hour,
        PriceMonday = price + 1,
        PriceTuesday = price + 2,
        PriceWednesday = price + 3,
        PriceThursday = price + 4,
        PriceFriday = price + 5,
        PriceSaturday = price + 6,
        PriceSunday = price + 7,
    };

    /// <summary>Lệnh lưu dựng từ dữ liệu đang có — như màn vừa mở bảng.</summary>
    public SaveTicketPriceEALTableCommand TableOf(int tableId)
    {
        var header = Rows($"SELECT Name, IsActive, RoomTypeId, PartnerGroupId FROM \"TicketPriceEALCheckIn\" WHERE Id = {tableId}").Single().Split('|');
        var rows = Rows($"SELECT Id, Type, Hour, PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday FROM \"TicketPriceEALCheckInItem\" WHERE TicketPriceEALCheckInId = {tableId} ORDER BY Type, Hour");
        return new SaveTicketPriceEALTableCommand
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
                return new TicketPriceEALTierCommand
                {
                    Id = int.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture),
                    Type = (ETicketPriceEALCheckInItemType)int.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture),
                    Hour = int.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture),
                    PriceMonday = P(3), PriceTuesday = P(4), PriceWednesday = P(5), PriceThursday = P(6), PriceFriday = P(7), PriceSaturday = P(8), PriceSunday = P(9),
                };
            }).ToList(),
        };
    }

    public async Task<int> SaveAsync(SaveTicketPriceEALTableCommand command, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        var response = await request.Service.SaveTableAsync(command, canRemoveTiers: true);
        if (!response.Status) throw new InvalidOperationException("Lưu bảng thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    public Task<int> CreateHeaderAsync(string name, int roomTypeId = Deluxe, int partnerGroupId = Walkin, int departmentId = Dept1)
        => SaveAsync(NewTable(name, roomTypeId, partnerGroupId), departmentId);

    public async Task<int> CreateItemAsync(int tableId, int hour, ETicketPriceEALCheckInItemType type = ETicketPriceEALCheckInItemType.CheckInSom, decimal price = 100000, int departmentId = Dept1)
    {
        var command = TableOf(tableId);
        command.Items!.Add(Tier(type, hour, price));
        await SaveAsync(command, departmentId);
        return (int)Count($"SELECT Id FROM \"TicketPriceEALCheckInItem\" WHERE TicketPriceEALCheckInId = {tableId} AND Type = {(int)type} AND Hour = {hour}");
    }

    public Task<int> CreateActiveAsync(string name, int roomTypeId, int partnerGroupId, params int[] hours)
        => SaveAsync(NewTable(name, roomTypeId, partnerGroupId, true, hours.Select(x => Early(x)).ToArray()));

    public async Task ActivateAsync(int tableId)
    {
        var command = TableOf(tableId);
        command.IsActive = true;
        await SaveAsync(command);
    }

    public void SetHourTierMode(EHourTierMode mode)
        => Execute($"INSERT INTO \"TicketPriceHourSetting\" (HotelId, HourTierMode, CreatedDate, CreatedUser) VALUES (1, {(int)mode}, '2026-01-01 00:00:00', 0)");

    public List<string> Logs(int skip = 0) => Rows($"SELECT Object, ObjectId, Action FROM \"Log\" ORDER BY Id LIMIT -1 OFFSET {skip}");

    public DateTime? Stamp(int tableId)
    {
        var rows = Rows($"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"TicketPriceEALCheckIn\" WHERE Id = {tableId}");
        return rows.Count == 0 || string.IsNullOrEmpty(rows[0]) ? null : DateTime.Parse(rows[0], System.Globalization.CultureInfo.InvariantCulture);
    }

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

    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }
}
