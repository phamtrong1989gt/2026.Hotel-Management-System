using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Application.RoomChange;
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
using OfficeOpenXml;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// Giàn test HÀNH VI của module Phòng (#11) + Phòng thông nhau + Ghi chú nâng cao gắn phòng: SQLite in-memory dựng bằng đúng model EF thật (<c>ProbeOperationalContext</c>), hai khách sạn (đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2),
/// MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật. Cổng GATE-08 và bộ phát sự kiện là bản GIẢ ghi lại lời gọi (<see cref="ScriptedRoomChangeGate"/>, <see cref="RecordingEventPublisher"/>).
/// </summary>
public sealed class RoomServiceRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = 7;

    private const string Stamp = "'2026-01-01 00:00:00'";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly MemoryDistributedCache _batchCache = new(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly List<IDisposable> _owned = [];

    /// <summary>Hàm làm gì: dựng cơ sở dữ liệu SQLite in-memory + bảng theo model EF. Trả về: không. Tác dụng phụ: mở kết nối.</summary>
    public RoomServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Mức cô lập mỗi giao dịch đã xin (dịch vụ + bộ chạy lô, mọi request của giàn thử, theo thứ tự) — test lessons #26 / decisions #28.</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Việc chạy MỘT lần ở đầu thân giao dịch kế tiếp (bên trong giao dịch, trên context của request) — để «người khác» ghi chen vào giữa (ngừng cha, thêm tham chiếu, ném deadlock giả). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Việc chạy MỘT lần ngay trước khi sự kiện EV-31 kế tiếp được phát (nằm GIỮA PerRow và lần lưu của lô không bọc giao dịch — Ngừng sử dụng hàng loạt). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? OnNextPublish { get; set; }

    /// <summary>Việc chạy MỘT lần ngay trước khi thêm dòng nối phòng — ghi chú (PerRow của Gán ghi chú hàng loạt). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? OnNextNoteAdd { get; set; }

    /// <summary>Nhật ký DÙNG CHUNG của khoá tồn giả (<see cref="App.Tests.PMS.Modules.RoomChange.RecordingRoomStockLock"/>) và cổng giả — mọi request của giàn thử ghi vào đây theo thứ tự thật (đề bài «tồn phòng» 2026-12-26).</summary>
    public List<string> Journal { get; } = [];

    /// <summary>Kết nối SQLite dùng chung.</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Bộ phân giải khách sạn giả.</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ phân giải người dùng giả.</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/> với dịch vụ Phòng + Phòng thông nhau + Ghi chú + Nhập Excel. Tham số: <paramref name="departmentId"/> — đơn vị; <paramref name="gate"/> — cổng GATE-08 giả (mặc định: bản cho qua của lõi).
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="gate">Cổng GATE-08 giả; <c>null</c> = <see cref="AllowAllRoomChangeGate"/>.</param>
    /// <returns>Gói yêu cầu.</returns>
    public RoomRequest Request(int departmentId, IRoomChangeGate? gate = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), Isolations, () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); });
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var serviceLog = new ListLogger<RoomService>();
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(_batchCache),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);

        var rooms = new RoomRepository(db, _cache, hotel);
        var zones = new ZoneRepository(db, _cache, hotel);
        var floors = new FloorRepository(db, _cache, hotel);
        var types = new RoomTypeRepository(db, _cache, hotel);
        var notes = new AdvancedNoteRepository(db, _cache, hotel);
        var roomNotes = new HookedRoomAdvancedNoteRepository(db, _cache, () => { var hook = OnNextNoteAdd; OnNextNoteAdd = null; hook?.Invoke(db); });
        var connections = new RoomConnectionRepository(db, _cache);
        var counter = new CountingRoomReferenceCounter(new RoomReferenceCounter(
            new ReservationRoomRepository(db, _cache, hotel), new ReservationRoomPriceRepository(db, _cache, hotel), new RoomMoveHistoryRepository(db, _cache, hotel),
            new StayDeclarationRepository(db, _cache, hotel), new RoomBlockRepository(db, _cache, hotel), new TransactionRepository(db, _cache, hotel), new ComplaintRepository(db, _cache, hotel),
            new BatchOperationItemRepository(db, _cache)));   // bọc để test đếm số lần gọi (GetById KHÔNG được đếm)
        var events = new RecordingEventPublisher(() => { var hook = OnNextPublish; OnNextPublish = null; hook?.Invoke(db); });
        var usedGate = gate ?? new AllowAllRoomChangeGate(NullLogger<AllowAllRoomChangeGate>.Instance);
        var stockLock = new App.Tests.PMS.Modules.RoomChange.RecordingRoomStockLock(Journal, () => db.Database.CurrentTransaction is not null);
        var service = new RoomService(
            serviceLog, rooms, zones, floors, types, notes, roomNotes, connections, counter, usedGate, stockLock, events,
            logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var connectionService = new RoomConnectionService(NullLogger<RoomConnectionService>.Instance, connections, rooms, zones, floors, types, logService, transaction);
        var noteService = new RoomAdvancedNoteService(NullLogger<RoomAdvancedNoteService>.Instance, roomNotes, rooms, notes, logService, transaction);
        var import = new RoomImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, rooms, zones, floors, types, NullLogger<RoomImportService>.Instance);
        return new RoomRequest(db, hotel, service, connectionService, noteService, import, events, serviceLog, counter) { Locks = stockLock };
    }

    /// <summary>Repository nối phòng — ghi chú có móc test: chạy <c>before</c> trước mỗi lần thêm (ghi chen / ném bế tắc giả).</summary>
    private sealed class HookedRoomAdvancedNoteRepository(ProbeOperationalContext db, IMemoryCache cache, Action before) : RoomAdvancedNoteRepository(db, cache)
    {
        /// <inheritdoc />
        public override Task AddAsync(App.Modules.PMS.Domain.RoomAdvancedNote entity, CancellationToken cancellationToken = default)
        {
            before();
            return base.AddAsync(entity, cancellationToken);
        }
    }

    // ─── lệnh mẫu ───────────────────────────────────────────────────────────────

    /// <summary>Hàm làm gì: lệnh Thêm phòng (lệnh không có Status — phòng mới luôn Sử dụng, decisions #29). Trả về: lệnh.</summary>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="typeId">Loại phòng.</param>
    /// <param name="code">Mã.</param>
    /// <param name="order">Thứ tự.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateRoomCommand NewRoom(int zoneId, int floorId, int typeId, string code, int order = 1)
        => new() { ZoneId = zoneId, FloorId = floorId, RoomTypeId = typeId, Code = code, Order = order };

    /// <summary>Hàm làm gì: lệnh Sửa đủ trường. Trả về: lệnh.</summary>
    /// <param name="room">Phòng hiện có (Id).</param>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="typeId">Loại phòng.</param>
    /// <param name="code">Mã.</param>
    /// <param name="order">Thứ tự.</param>
    /// <param name="status">Trạng thái.</param>
    /// <param name="confirm">Cờ xác nhận cảnh báo.</param>
    /// <returns>Lệnh sửa.</returns>
    public static EditRoomCommand Edit(int room, int zoneId, int floorId, int typeId, string code, int order, bool status, bool? confirm = null)
        => new() { Id = room, ZoneId = zoneId, FloorId = floorId, RoomTypeId = typeId, Code = code, Order = order, Status = status, ConfirmWarnings = confirm };

    /// <summary>Hàm làm gì: thêm phòng qua dịch vụ và trả Id (ném khi lỗi). Trả về: Id phòng.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="typeId">Loại phòng.</param>
    /// <param name="code">Mã.</param>
    /// <param name="order">Thứ tự.</param>
    /// <returns>Id phòng mới.</returns>
    public async Task<int> CreateRoomAsync(int departmentId, int zoneId, int floorId, int typeId, string code, int order = 1)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewRoom(zoneId, floorId, typeId, code, order));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    // ─── dữ liệu nền (SQL thô) ──────────────────────────────────────────────────

    /// <summary>Hàm làm gì: thêm khu vực. Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="type">Loại (0 = Hotel).</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id khu vực.</returns>
    public int SeedZone(int hotelId, string code, string name, byte type = 0, bool active = true)
    {
        Execute($"INSERT INTO \"Zone\" (HotelId, Code, Name, Type, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', '{name}', {type}, {(active ? 1 : 0)}, {Stamp}, 0)");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Hàm làm gì: thêm tầng. Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id tầng.</returns>
    public int SeedFloor(int hotelId, int zoneId, string code, string name, bool active = true)
    {
        Execute($"INSERT INTO \"Floor\" (HotelId, ZoneId, Code, Name, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {zoneId}, '{code}', '{name}', 1, {(active ? 1 : 0)}, {Stamp}, 0)");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Hàm làm gì: thêm loại phòng. Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id loại phòng.</returns>
    public int SeedRoomType(int hotelId, string code, string name, bool active = true)
    {
        Execute($"INSERT INTO \"RoomType\" (HotelId, Code, Name, GuestNumber, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', '{name}', 2, 1, {(active ? 1 : 0)}, {Stamp}, 0)");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Hàm làm gì: thêm phòng thẳng bằng SQL (bỏ qua dịch vụ). Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="typeId">Loại phòng.</param>
    /// <param name="code">Mã.</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <param name="order">Thứ tự.</param>
    /// <returns>Id phòng.</returns>
    public int SeedRoom(int hotelId, int zoneId, int floorId, int typeId, string code, bool active = true, int order = 1)
    {
        Execute($"INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {zoneId}, {floorId}, {typeId}, '{code}', 0, {order}, {(active ? 1 : 0)}, {Stamp}, 0)");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Hàm làm gì: bộ nền một khách sạn (khu vực Hotel + tầng + loại phòng đang Sử dụng). Trả về: ba Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="suffix">Hậu tố mã (để hai khách sạn không trùng mã tầng — mã tầng duy nhất toàn khách sạn).</param>
    /// <returns>(khu vực, tầng, loại phòng).</returns>
    public (int Zone, int Floor, int Type) SeedBasics(int hotelId, string suffix)
    {
        var zone = SeedZone(hotelId, "KV" + suffix, "Khu " + suffix);
        var floor = SeedFloor(hotelId, zone, "T" + suffix, "Tang " + suffix);
        var type = SeedRoomType(hotelId, "LP" + suffix, "Loai " + suffix);
        return (zone, floor, type);
    }

    /// <summary>Hàm làm gì: thêm ghi chú nâng cao của MỘT khách sạn (danh mục theo khách sạn — A-97). Trả về: Id.</summary>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="type">Loại (trống = chưa phân loại).</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <param name="hotelId">Khách sạn sở hữu.</param>
    /// <returns>Id ghi chú.</returns>
    public int SeedNote(string code, string name, byte? type = null, bool active = true, int hotelId = 1)
    {
        Execute($"INSERT INTO \"AdvancedNote\" (HotelId, Code, Name, Type, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', '{name}', {(type is null ? "NULL" : type.Value.ToString(CultureInfo.InvariantCulture))}, {(active ? 1 : 0)}, {Stamp}, 0)");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Hàm làm gì: thêm MỘT khoá phòng (bảng tham chiếu DC-12). Tham số: khách sạn + phòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="roomId">Phòng.</param>
    public void SeedBlock(int hotelId, int roomId)
        => Execute($"INSERT INTO \"RoomBlock\" (HotelId, RoomId, Type, Reason, StartDate, CreatedDate, CreatedUser) VALUES ({hotelId}, {roomId}, 1, 'Hong', {Stamp}, {Stamp}, 0)");

    /// <summary>Hàm làm gì: thêm MỘT dòng lịch sử đổi phòng (bảng tham chiếu DC-12 ở HAI cột). Tham số: khách sạn, phòng cũ, phòng mới.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fromRoomId">Phòng cũ.</param>
    /// <param name="toRoomId">Phòng mới.</param>
    public void SeedMove(int hotelId, int fromRoomId, int toRoomId)
        => Execute($"INSERT INTO \"RoomMoveHistory\" (ReservationRoomId, HotelId, FromRoomId, ToRoomId, MovedDate, Reason, CreatedDate, CreatedUser) VALUES (1, {hotelId}, {fromRoomId}, {toRoomId}, {Stamp}, 'Doi', {Stamp}, 0)");

    /// <summary>
    /// Hàm làm gì: thêm MỘT dòng vào bảng bất kỳ bằng SQL thô — đọc <c>PRAGMA table_info</c> và tự điền 0 / chuỗi rỗng cho MỌI cột NOT NULL (trừ khoá chính) để khỏi chép danh sách cột của bảng module khác; chỉ ghi đè các cột test cần.
    /// Tham số: <paramref name="table"/> — tên bảng; <paramref name="values"/> — các cột cần giá trị cụ thể. Trả về: Id dòng vừa thêm. Tác dụng phụ: ghi một dòng.
    /// </summary>
    /// <param name="table">Tên bảng.</param>
    /// <param name="values">Cột = giá trị (số nguyên / chuỗi / null).</param>
    /// <returns>Id dòng vừa thêm.</returns>
    public int SeedRaw(string table, params (string Column, object? Value)[] values)
    {
        var overrides = values.ToDictionary(x => x.Column, x => x.Value, StringComparer.OrdinalIgnoreCase);
        var columns = new List<string>();
        var literals = new List<string>();
        using (var command = Connection.CreateCommand())
        {
            command.CommandText = $"PRAGMA table_info(\"{table}\")";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString(1);
                var type = reader.GetString(2).ToUpperInvariant();
                var notNull = reader.GetInt32(3) == 1;
                var key = reader.GetInt32(5) > 0;
                if (overrides.TryGetValue(name, out var value))
                {
                    columns.Add($"\"{name}\"");
                    literals.Add(value switch { null => "NULL", string s => "'" + s.Replace("'", "''", StringComparison.Ordinal) + "'", _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "NULL" });
                }
                else if (notNull && !key)
                {
                    columns.Add($"\"{name}\"");
                    literals.Add(type.Contains("INT", StringComparison.Ordinal) || type == "REAL" ? "0" : "''");
                }
            }
        }

        Execute($"INSERT INTO \"{table}\" ({string.Join(", ", columns)}) VALUES ({string.Join(", ", literals)})");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Hàm làm gì: thêm MỘT lô thao tác (bảng nền tảng <c>BatchOperation</c>) với loại bất kỳ — chỉ các cột bắt buộc, không mã chống lặp. Tham số: khách sạn + loại thao tác. Trả về: Id lô. Tác dụng phụ: ghi một dòng.</summary>
    /// <param name="hotelId">Khách sạn của lô.</param>
    /// <param name="operationType">Loại thao tác (vd <c>HousekeepingRules.OperationTypeFor</c>, <c>FolioRules.OperationRoomCharge</c>).</param>
    /// <returns>Id lô.</returns>
    public int SeedBatch(int hotelId, string operationType)
        => SeedRaw("BatchOperation", ("HotelId", hotelId), ("OperationType", operationType), ("Status", 2), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    /// <summary>Hàm làm gì: thêm MỘT dòng của lô (<c>BatchOperationItem</c>; khoá <c>(BatchId, ItemNo)</c>). Tham số: lô, số dòng, đối tượng (<c>TargetId</c> — nghĩa tuỳ loại lô). Trả về: không. Tác dụng phụ: ghi một dòng.</summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="itemNo">Số thứ tự dòng.</param>
    /// <param name="targetId">Đối tượng của dòng.</param>
    public void SeedBatchItem(int batchId, int itemNo, long targetId)
        => SeedRaw("BatchOperationItem", ("BatchId", batchId), ("ItemNo", itemNo), ("TargetId", targetId), ("Result", 1));

    /// <summary>Hàm làm gì: thêm MỘT lô Buồng phòng mới (loại «HousekeepingStatus.2») có đúng MỘT dòng <c>TargetId</c> = <paramref name="roomId"/> (bảng tham chiếu DC-12 thứ tám — R-02-05-14). Tham số: khách sạn + phòng. Tác dụng phụ: ghi hai dòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="roomId">Phòng.</param>
    public void SeedHousekeepingBatchRow(int hotelId, int roomId)
        => SeedBatchItem(SeedBatch(hotelId, App.Modules.PMS.Application.HousekeepingRules.OperationTypeFor(App.Modules.PMS.Domain.EHousekeepingStatus.Clean)), 1, roomId);

    /// <summary>
    /// Hàm làm gì: gieo ĐÚNG MỘT dòng tham chiếu <paramref name="roomId"/> ở bảng DC-12 <paramref name="table"/> (R-02-05-14): ReservationRoom · ReservationRoomPrice · RoomMoveHistory (phòng cũ = <paramref name="roomId"/>, phòng mới = <paramref name="otherRoomId"/>) · StayDeclaration · RoomBlock · Transaction · Complaint · BatchOperationItem (dòng của một lô Buồng phòng).
    /// </summary>
    /// <param name="table">Tên bảng tham chiếu.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="roomId">Phòng được tham chiếu.</param>
    /// <param name="otherRoomId">Phòng khác (chỉ dùng cho RoomMoveHistory).</param>
    public void SeedReference(string table, int hotelId, int roomId, int otherRoomId)
    {
        if (table == "RoomMoveHistory") SeedMove(hotelId, roomId, otherRoomId);
        else if (table == "RoomBlock") SeedBlock(hotelId, roomId);
        else if (table == "BatchOperationItem") SeedHousekeepingBatchRow(hotelId, roomId);
        else SeedRaw(table, ("HotelId", hotelId), ("RoomId", roomId));
    }

    /// <summary>Hàm làm gì: dựng tệp .xlsx nhập phòng từ các dòng ô (theo thứ tự cột của mẫu). Trả về: luồng bộ nhớ.</summary>
    /// <param name="import">Bộ nhập (lấy ImportSpec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng xlsx.</returns>
    public static MemoryStream ImportFile(RoomImportService import, params object?[][] rows)
    {
        var spec = import.GetImportSpec();
        var excel = new ExcelImportService(NullLogger<ExcelImportService>.Instance);
        using var package = new ExcelPackage(new MemoryStream(excel.BuildTemplate(spec)));
        var sheet = package.Workbook.Worksheets[0];
        var row = spec.Notes.Count + 1 + 3;   // tiêu đề + dòng chú thích + dòng ví dụ
        foreach (var cells in rows)
        {
            for (var c = 0; c < cells.Length; c++) sheet.Cells[row, c + 1].Value = cells[c];
            row++;
        }

        return new MemoryStream(package.GetAsByteArray());
    }

    // ─── truy vấn thô ───────────────────────────────────────────────────────────

    /// <summary>Hàm làm gì: chạy SELECT và trả mỗi dòng thành chuỗi các cột ngăn bởi «|». Trả về: danh sách dòng.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Các dòng.</returns>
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

    /// <summary>Hàm làm gì: chạy câu trả về MỘT số. Trả về: giá trị.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Số.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Hàm làm gì: chạy câu không trả dữ liệu. Tham số: câu SQL.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Hàm làm gì: dọn DbContext, cache và kết nối. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }
}
