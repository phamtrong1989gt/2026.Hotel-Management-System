using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;
using DayPriceEntity = App.Modules.PMS.Domain.TicketPriceForDay;
using PartnerGroupEntity = App.Modules.PMS.Domain.PartnerGroup;
using RoomTypeEntity = App.Modules.PMS.Domain.RoomType;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Giàn thử module Giá theo ngày trên SQLite trong bộ nhớ: repository có phạm vi, nhật ký và giao dịch THẬT; hai khách sạn (đơn vị 11 ⇒ 1, đơn vị 22 ⇒ 2).</summary>
public sealed class DayPriceRig : IDisposable
{
    public const int Dept1 = 11;

    public const int Dept2 = 22;

    public const int ActorId = 7;

    /// <summary>Thứ hai 16/11/2026 — mốc ngày của các ca.</summary>
    public static readonly DateTime Monday = new(2026, 11, 16);

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private readonly FakeHotelResolver _resolver = new(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
    private readonly FakeAuthorizedUserResolver _users = new();

    public DayPriceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    public SqliteConnection Connection { get; }

    public DayPriceRequest Request(int departmentId = Dept1, IDayPriceReferenceCounter? counter = null, IEventPublisher? publisher = null, params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection);
        if (interceptors.Length > 0) options.AddInterceptors(interceptors);
        var db = new ProbeOperationalContext(options.Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), _users, _resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var prices = new TicketPriceForDayRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var events = new RecordingDayPriceEvents();
        var serviceLog = new ListLogger<TicketPriceForDayService>();
        var service = new TicketPriceForDayService(
            serviceLog, prices, roomTypes, groups, counter ?? new NoDayPriceReferenceCounter(), publisher ?? events,
            hotel, logService, user, new TransactionExecutor(db));
        var lookup = new DayPriceLookup(prices, roomTypes, groups, hotel);
        return new DayPriceRequest(db, hotel, service, lookup, events, serviceLog);
    }

    public int SeedRoomType(string code, int departmentId = Dept1, int order = 0, bool status = true)
    {
        var request = Request(departmentId);
        var entity = new RoomTypeEntity { HotelId = HotelOf(departmentId), Code = code, Name = "Loại " + code, Order = order, Status = status, CreatedDate = Monday };
        request.Db.Set<RoomTypeEntity>().Add(entity);
        request.Db.SaveChanges();
        return entity.Id;
    }

    /// <summary>Ngừng sử dụng một loại phòng đã gieo — như danh mục loại phòng làm giữa hai request.</summary>
    public void StopRoomType(int roomTypeId, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        request.Db.Set<RoomTypeEntity>().Single(x => x.Id == roomTypeId).Status = false;
        request.Db.SaveChanges();
    }

    public int SeedGroup(string name, int departmentId = Dept1, bool status = true)
    {
        var request = Request(departmentId);
        var entity = new PartnerGroupEntity { HotelId = HotelOf(departmentId), Code = name, Name = name, Status = status, CreatedDate = Monday };
        request.Db.Set<PartnerGroupEntity>().Add(entity);
        request.Db.SaveChanges();
        return entity.Id;
    }

    public int SeedPrice(int groupId, int roomTypeId, DateTime date, decimal price, bool? isNet = true, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        var entity = new DayPriceEntity { HotelId = HotelOf(departmentId), PartnerGroupId = groupId, RoomTypeId = roomTypeId, Date = date, Price = price, IsNET = isNet, CreatedDate = Monday };
        request.Db.Set<DayPriceEntity>().Add(entity);
        request.Db.SaveChanges();
        return entity.Id;
    }

    /// <summary>Mọi ô giá trong CSDL (bỏ qua phạm vi khách sạn) — «hotel|nhóm|loại|yyyy-MM-dd|giá|net».</summary>
    public List<string> Cells()
        => Rows("SELECT HotelId, PartnerGroupId, RoomTypeId, substr(\"Date\", 1, 10), CAST(Price AS INTEGER), IFNULL(IsNET, 'null') FROM TicketPriceForDay ORDER BY HotelId, PartnerGroupId, RoomTypeId, \"Date\"");

    public List<string> LogActions() => Rows("SELECT Action FROM \"Log\" ORDER BY rowid");

    /// <summary>Chỉ các dòng đổi giá trị của ô (ObjectId = Id ô), không gồm dòng nhật ký thao tác tổng.</summary>
    public List<string> FieldLogActions() => Rows("SELECT Action FROM \"Log\" WHERE ObjectId <> '0' ORDER BY rowid");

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

    public static ApplyDayPriceCommand Apply(int groupId, IEnumerable<int> roomTypeIds, DateTime from, DateTime to, params (int RoomTypeId, DateTime Date, decimal? Old, decimal New)[] cells)
        => new()
        {
            PartnerGroupId = groupId,
            RoomTypeIds = roomTypeIds.ToList(),
            FromDate = from,
            ToDate = to,
            Cells = cells.Select(x => new DayPriceCellCommand { RoomTypeId = x.RoomTypeId, Date = x.Date, OldPrice = x.Old, NewPrice = x.New }).ToList(),
        };

    public static DeleteDayPriceCommand Delete(int groupId, IEnumerable<int> roomTypeIds, DateTime from, DateTime to, params DayOfWeek[] weekdays)
        => new() { PartnerGroupId = groupId, RoomTypeIds = roomTypeIds.ToList(), FromDate = from, ToDate = to, Weekdays = weekdays.Select(x => (int)x).ToList() };

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    private static int HotelOf(int departmentId) => departmentId == Dept1 ? 1 : 2;
}

/// <summary>Một «request»: ngữ cảnh CSDL riêng + dịch vụ dựng như DI.</summary>
public sealed record DayPriceRequest(ProbeOperationalContext Db, HotelContext Hotel, TicketPriceForDayService Service, DayPriceLookup Lookup, RecordingDayPriceEvents Events, ListLogger<TicketPriceForDayService> ServiceLog)
{
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}
