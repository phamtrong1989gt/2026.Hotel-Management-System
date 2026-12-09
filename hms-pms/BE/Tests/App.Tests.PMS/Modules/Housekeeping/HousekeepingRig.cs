using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// Giàn test HÀNH VI của module Buồng phòng (#30): dùng lại SQLite in-memory + dữ liệu nền của <see cref="RoomServiceRig"/> (HAI khách sạn: <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2),
/// thêm dòng <c>Hotel</c> (CF-10 / CF-11 / CF-27) + ngày hệ thống; MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật. Khoá hàng / bộ phát sự kiện là bản GIẢ; nhật ký, giao dịch, repository THẬT.
/// </summary>
public sealed class HousekeepingRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Ngày hệ thống mặc định của khách sạn 1.</summary>
    public static readonly DateTime Today = new(2026, 12, 1);

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Hàm làm gì: dựng CSDL + hai khách sạn (CF-10 = <paramref name="batchSize"/>, CF-11 = 50, CF-27 bật) + ngày hệ thống khách sạn 1. Trả về: không.</summary>
    /// <param name="batchSize">CF-10 của khách sạn 1.</param>
    public HousekeepingRig(int batchSize = 100)
    {
        Base = new RoomServiceRig();
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("DepartmentMappingId", Dept1), ("MaxRoomsPerReservation", batchSize), ("BatchChunkSize", 50),
            ("ResetHousekeepingOnDayClose", 1), ("GateRunTimeoutSeconds", 60), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("DepartmentMappingId", Dept2), ("MaxRoomsPerReservation", 100), ("BatchChunkSize", 50),
            ("ResetHousekeepingOnDayClose", 1), ("GateRunTimeoutSeconds", 60), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("TimeSystem", ("HotelId", 1), ("Date", Text(Today)));
    }

    /// <summary>Giàn dữ liệu nền dùng chung.</summary>
    public RoomServiceRig Base { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/>. Tham số: đơn vị; khoá giả (null = mới); VW-01 giả (null = bản thật đọc <c>TimeSystem</c>).
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="rowLock">Khoá hàng giả.</param>
    /// <param name="timeSystem">VW-01 giả.</param>
    /// <returns>Gói yêu cầu.</returns>
    public HousekeepingRequest Request(int departmentId, ScriptedHousekeepingRowLock? rowLock = null, ITimeSystemView? timeSystem = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = RoomServiceRig.ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new TransactionExecutor(db);
        var events = new RecordingHousekeepingEventPublisher();
        var usedLock = rowLock ?? new ScriptedHousekeepingRowLock();
        var rooms = new RoomRepository(db, _cache, hotel);
        var view = timeSystem ?? new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var serviceLog = new ListLogger<HousekeepingService>();
        var service = new HousekeepingService(
            serviceLog, rooms, new ZoneRepository(db, _cache, hotel), new FloorRepository(db, _cache, hotel), new RoomTypeRepository(db, _cache, hotel),
            new RoomAdvancedNoteRepository(db, _cache), new AdvancedNoteRepository(db, _cache, hotel), new HotelRepository(db, _cache),
            new BatchOperationRepository(db, _cache, hotel), new BatchOperationItemRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel),
            usedLock, view, events, logService, transaction, hotel, user);
        var checkedOut = new HousekeepingCheckedOutHandler(rooms, logService, events, NullLogger<HousekeepingCheckedOutHandler>.Instance);
        var moved = new HousekeepingRoomMovedHandler(rooms, logService, events, NullLogger<HousekeepingRoomMovedHandler>.Instance);
        var dayClosed = new HousekeepingDayClosedHandler(rooms, new ReservationRoomRepository(db, _cache, hotel), new HotelRepository(db, _cache), usedLock, transaction, logService, events, NullLogger<HousekeepingDayClosedHandler>.Instance);
        var checkOutUndone = new HousekeepingCheckOutUndoneHandler(rooms, logService, events, NullLogger<HousekeepingCheckOutUndoneHandler>.Instance);   // K67 (A-146)
        return new HousekeepingRequest(db, hotel, service, checkedOut, moved, dayClosed, usedLock, events, serviceLog, checkOutUndone);
    }

    /// <summary>Hàm làm gì: gieo một phòng đang sử dụng ở khu vực loại Hotel (bộ nền riêng theo hậu tố). Trả về: Id phòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="suffix">Hậu tố mã khu vực / tầng / loại.</param>
    /// <param name="code">Mã phòng.</param>
    /// <returns>Id phòng.</returns>
    public int SeedRoom(int hotelId, string suffix, string code)
    {
        var (zone, floor, type) = Base.SeedBasics(hotelId, suffix);
        return Base.SeedRoom(hotelId, zone, floor, type, code);
    }

    /// <summary>Hàm làm gì: gieo thêm phòng cùng vị trí với phòng mẫu. Trả về: Id phòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="sampleRoomId">Phòng mẫu.</param>
    /// <param name="code">Mã phòng.</param>
    /// <param name="active">Còn sử dụng.</param>
    /// <returns>Id phòng.</returns>
    public int SeedSibling(int hotelId, int sampleRoomId, string code, bool active = true)
    {
        var row = Base.Rows($"SELECT ZoneId, FloorId, RoomTypeId FROM \"Room\" WHERE Id = {sampleRoomId}").Single().Split('|').Select(int.Parse).ToArray();
        return Base.SeedRoom(hotelId, row[0], row[1], row[2], code, active);
    }

    /// <summary>Hàm làm gì: đặt thẳng ba cột buồng phòng (giả lập «người khác / hệ thống đã đổi»). Tham số: phòng, trạng thái, ghi chú, mốc.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="status">Trạng thái (0..4).</param>
    /// <param name="note">Ghi chú.</param>
    /// <param name="updatedAt">Mốc cập nhật.</param>
    public void SetHousekeeping(int roomId, byte status, string? note = null, DateTime? updatedAt = null)
        => Base.Execute($"UPDATE \"Room\" SET HousekeepingStatus = {status}, HousekeepingNote = {(note is null ? "NULL" : "'" + note.Replace("'", "''", StringComparison.Ordinal) + "'")}, "
            + $"HousekeepingUpdatedAt = {(updatedAt is null ? "NULL" : "'" + updatedAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "'")} WHERE Id = {roomId}");

    /// <summary>Hàm làm gì: đọc «HousekeepingStatus|HousekeepingNote|HousekeepingUpdatedAt|UpdatedDate|UpdatedUser» của phòng (chuỗi rỗng cho NULL).</summary>
    /// <param name="roomId">Phòng.</param>
    /// <returns>Một dòng.</returns>
    public string Housekeeping(int roomId)
        => Base.Rows($"SELECT HousekeepingStatus, IFNULL(HousekeepingNote, ''), IFNULL(HousekeepingUpdatedAt, ''), IFNULL(UpdatedDate, ''), IFNULL(UpdatedUser, '') FROM \"Room\" WHERE Id = {roomId}").Single();

    /// <summary>Hàm làm gì: trạng thái buồng phòng hiện tại của phòng (0..4).</summary>
    /// <param name="roomId">Phòng.</param>
    /// <returns>Giá trị.</returns>
    public long Status(int roomId) => Base.Count($"SELECT HousekeepingStatus FROM \"Room\" WHERE Id = {roomId}");

    /// <summary>Hàm làm gì: số dòng nhật ký có Action khớp mẫu LIKE.</summary>
    /// <param name="like">Mẫu LIKE.</param>
    /// <returns>Số dòng.</returns>
    public long Logs(string like) => Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '{like}'");

    /// <summary>
    /// Hàm làm gì: gieo thẳng một lô của khách sạn 1 (giả lập lô do tiến trình đã chết / còn sống để lại). Tham số: mã chống lặp; loại thao tác; trạng thái lô (1 = Đang chạy); ngày tạo (chữ SQLite); nhịp cuối (chữ SQLite, null = chưa có); ngày mong đợi.
    /// Trả về: Id lô.
    /// </summary>
    /// <param name="requestId">Mã chống lặp.</param>
    /// <param name="operationType">Loại thao tác.</param>
    /// <param name="status">Trạng thái lô.</param>
    /// <param name="createdDate">Ngày tạo.</param>
    /// <param name="updatedDate">Nhịp cuối.</param>
    /// <param name="expectedDate">Ngày mong đợi (mặc định ngày hệ thống).</param>
    /// <returns>Id lô.</returns>
    public int SeedBatch(string requestId, string operationType, byte status, string createdDate, string? updatedDate = null, DateTime? expectedDate = null)
        => Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", operationType), ("Status", status), ("RequestId", requestId),
            ("ExpectedDate", Text(expectedDate ?? Today)), ("CreatedDate", createdDate), ("CreatedUser", 0), ("UpdatedDate", updatedDate));

    /// <summary>Hàm làm gì: gieo thẳng một dòng của lô. Tham số: lô, số thứ tự, phòng, kết quả (0 = Chưa xử lý, 1 = Đã xử lý), mã kết quả.</summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="itemNo">Số thứ tự.</param>
    /// <param name="roomId">Phòng.</param>
    /// <param name="result">Kết quả.</param>
    /// <param name="code">Mã kết quả.</param>
    public void SeedBatchItem(int batchId, int itemNo, int roomId, byte result = 0, string? code = null)
        => Base.SeedRaw("BatchOperationItem", ("BatchId", batchId), ("ItemNo", itemNo), ("TargetId", roomId), ("Result", result), ("ResultCode", code));

    /// <summary>Hàm làm gì: ảnh chụp toàn bộ lô + dòng + mã yêu cầu đã lưu + dòng nhật ký (để so «không đổi gì» trước / sau một lệnh bị từ chối). Trả về: các dòng chữ.</summary>
    /// <returns>Ảnh chụp.</returns>
    public List<string> BatchSnapshot()
    {
        var rows = Base.Rows("SELECT 'B', BatchId, OperationType, Status, ExpectedDate, IFNULL(UpdatedDate, '') FROM \"BatchOperation\" ORDER BY BatchId");
        rows.AddRange(Base.Rows("SELECT 'I', BatchId, ItemNo, TargetId, Result, IFNULL(ResultCode, '') FROM \"BatchOperationItem\" ORDER BY BatchId, ItemNo"));
        rows.AddRange(Base.Rows("SELECT 'C', RequestId, ResultCode FROM \"CommandRequest\" ORDER BY RequestId"));
        rows.AddRange(Base.Rows("SELECT 'L', Object, ObjectId, Action FROM \"Log\" ORDER BY Id"));
        return rows;
    }

    /// <summary>Hàm làm gì: ngày dạng chữ SQLite. Tham số: ngày. Trả về: «yyyy-MM-dd 00:00:00».</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chữ ngày.</returns>
    public static string Text(DateTime date) => date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: dọn DbContext, cache và giàn nền.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
