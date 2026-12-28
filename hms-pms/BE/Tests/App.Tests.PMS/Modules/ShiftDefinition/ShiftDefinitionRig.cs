using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// Giàn test HÀNH VI của module Danh mục ca (#25): dùng lại SQLite in-memory dựng bằng đúng model EF thật của <see cref="RoomServiceRig"/> (hai khách sạn: <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2);
/// MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật. Ca và ca làm việc (<c>Shift</c>) gieo thẳng bằng SQL để không phụ thuộc dịch vụ đang kiểm.
/// </summary>
public sealed class ShiftDefinitionRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Hàm làm gì: dựng cơ sở dữ liệu + dữ liệu nền (hai khách sạn). Trả về: không. Tác dụng phụ: mở kết nối SQLite.</summary>
    public ShiftDefinitionRig() => Base = new RoomServiceRig();

    /// <summary>Giàn dữ liệu nền dùng chung (truy vấn thô, gieo dòng).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/> với dịch vụ ca + bộ nhập Excel. Tham số: <paramref name="departmentId"/> — đơn vị; <paramref name="userMapping"/> — ánh xạ người dùng giả (mặc định không gắn gì); <paramref name="beforeTransaction"/> — việc chạy một lần ngay trước giao dịch ghi.
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="userMapping">Ánh xạ người dùng giả; null = không gắn gì.</param>
    /// <param name="beforeTransaction">Việc chạy MỘT LẦN ngay trước giao dịch ghi đầu tiên của dịch vụ (người khác commit chen vào); null = không có.</param>
    /// <returns>Gói yêu cầu.</returns>
    public ShiftDefinitionRequest Request(int departmentId, IUserMappingService? userMapping = null, Action? beforeTransaction = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        ITransactionExecutor transaction = new TransactionExecutor(db);
        if (beforeTransaction is not null)
            transaction = new HookTransactionExecutor(transaction, beforeTransaction);
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var serviceLog = new ListLogger<ShiftDefinitionService>();

        var repository = new ShiftDefinitionRepository(db, _cache, hotel);
        var service = new ShiftDefinitionService(
            serviceLog, repository, new ShiftRepository(db, _cache, hotel), new CommandRequestRepository(db, _cache, hotel),
            logService, response, user, mapper, transaction, userMapping ?? new NoOpUserMappingService());
        var import = new ShiftDefinitionImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, repository, NullLogger<ShiftDefinitionImportService>.Instance);
        return new ShiftDefinitionRequest(db, hotel, service, import, serviceLog);
    }

    /// <summary>
    /// Hàm làm gì: gieo MỘT ca thẳng bằng SQL (bỏ qua dịch vụ). Tham số: khách sạn, tên, giờ bắt đầu / kết thúc dạng «HH:mm», cờ Đang dùng, Thứ tự, mốc <c>UpdatedDate</c> (chữ SQLite). Trả về: Id ca.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="name">Tên ca.</param>
    /// <param name="start">Giờ bắt đầu «HH:mm».</param>
    /// <param name="end">Giờ kết thúc «HH:mm».</param>
    /// <param name="active">Đang dùng hay không.</param>
    /// <param name="order">Thứ tự.</param>
    /// <param name="updatedDate">Mốc UpdatedDate dạng chữ.</param>
    /// <returns>Id ca.</returns>
    public int SeedDefinition(int hotelId, string name, string start = "06:00", string end = "14:00", bool active = true, int order = 1, string updatedDate = Stamp)
        => Base.SeedRaw("ShiftDefinition",
            ("HotelId", hotelId), ("Name", name), ("StartTime", start + ":00"), ("EndTime", end + ":00"), ("IsActive", active ? 1 : 0), ("Order", order),
            ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", updatedDate));

    /// <summary>Hàm làm gì: gieo MỘT ca làm việc (<c>Shift</c>) chọn ca định nghĩa — bất kể đã đóng hay chưa (R-10-09-12). Tham số: khách sạn + Id ca định nghĩa (null = mở ca không chọn ca). Trả về: Id ca làm việc.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="definitionId">Id ca định nghĩa.</param>
    /// <returns>Id ca làm việc.</returns>
    private int _shiftUser = 1000;

    public int SeedShift(int hotelId, int? definitionId, int status = 0) => Base.SeedRaw("Shift", ("HotelId", hotelId), ("UserId", ++_shiftUser), ("ShiftDefinitionId", definitionId), ("Status", status));   // mỗi ca một chủ ca riêng: chỉ mục duy nhất lọc UX_Shift_HotelId_UserId_Open (#26) chỉ cho một ca chưa đóng mỗi người

    /// <summary>Hàm làm gì: các cột của ca đã lưu dạng chữ «Name|StartTime|EndTime|IsActive|Order|HotelId». Tham số: Id ca. Trả về: dòng chữ.</summary>
    /// <param name="id">Id ca.</param>
    /// <returns>Dòng chữ.</returns>
    public string Row(int id) => Base.Rows($"SELECT Name, StartTime, EndTime, IsActive, \"Order\", HotelId FROM \"ShiftDefinition\" WHERE Id = {id}").Single();

    /// <summary>Hàm làm gì: số dòng <c>CommandRequest</c> (chỉ lưu OK / ERR-STATE). Trả về: số dòng.</summary>
    /// <returns>Số dòng.</returns>
    public long RequestCount() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    /// <summary>Hàm làm gì: số ca đã lưu. Trả về: số dòng.</summary>
    /// <returns>Số ca.</returns>
    public long DefinitionCount() => Base.Count("SELECT COUNT(*) FROM \"ShiftDefinition\"");

    /// <summary>Hàm làm gì: các dòng nhật ký (cột <c>Action</c>) của MỘT ca theo thứ tự ghi. Tham số: Id ca. Trả về: các dòng chữ.</summary>
    /// <param name="id">Id ca.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public List<string> LogLines(int id) => Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");

    /// <summary>Hàm làm gì: mốc <c>UpdatedDate</c> đã lưu của một ca, dạng chữ SQLite. Tham số: Id ca. Trả về: chữ.</summary>
    /// <param name="id">Id ca.</param>
    /// <returns>Chữ mốc.</returns>
    public string UpdatedText(int id) => Base.Rows($"SELECT UpdatedDate FROM \"ShiftDefinition\" WHERE Id = {id}").Single();

    /// <summary>Hàm làm gì: ghi đè mốc <c>UpdatedDate</c> của một ca bằng SQL — mô phỏng «người khác đã đổi» giữa lúc nạp và lúc lưu. Tham số: Id ca + giá trị mới (chữ SQLite).</summary>
    /// <param name="id">Id ca.</param>
    /// <param name="text">Giá trị mới.</param>
    public void TouchUpdated(int id, string text) => Base.Execute($"UPDATE \"ShiftDefinition\" SET UpdatedDate = '{text}' WHERE Id = {id}");

    /// <summary>Hàm làm gì: chữ SQLite của một thời điểm (giữ ĐỦ 7 chữ số lẻ như EF). Tham số: thời điểm. Trả về: chuỗi.</summary>
    /// <param name="value">Thời điểm.</param>
    /// <returns>Chuỗi SQLite.</returns>
    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: dọn DbContext, cache và giàn nền. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
