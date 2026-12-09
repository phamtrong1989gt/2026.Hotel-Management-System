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

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Giàn thử cho <c>AdvancedNoteService</c> (module #4 — danh mục THEO KHÁCH SẠN, A-97; KHÔNG Excel): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (bộ lọc phạm vi khách sạn; qua <see cref="ProbeOperationalContext"/>, schema dựng bằng <c>EnsureCreated</c>
/// từ chính cấu hình EF của module) + hai repository THẬT (<c>AdvancedNoteRepository</c>, <c>RoomAdvancedNoteRepository</c>) + <c>HotelContext</c> / <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> / <c>ResponseService</c> THẬT. Đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2.
/// Chỉ giả ánh xạ người dùng. Mỗi «request» (<see cref="Request"/>) dựng context MỚI trên cùng kết nối, nên trạng thái theo dõi của request này không lẫn sang request khác.
/// Hàng nối <c>RoomAdvancedNote</c> nạp bằng SQL thô (module Phòng chưa có dịch vụ ghi bảng này).
/// </summary>
public sealed class AdvancedNoteServiceRig : IDisposable
{
    /// <summary>Người dùng đang đăng nhập của dịch vụ.</summary>
    public const int ActorId = 7;

    /// <summary>Đơn vị ánh xạ tới khách sạn 1 (vai trò mặc định của giàn thử).</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng giàn thử + schema (một lần).</summary>
    public AdvancedNoteServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Bộ ghi các lần đọc bảng tham chiếu <c>RoomAdvancedNote</c> của mọi request (giao dịch nào, mức cô lập nào — A-140 C3).</summary>
    public CatalogReferenceCountRecorder References { get; } = new("RoomAdvancedNote");

    /// <summary>Việc chạy MỘT lần ở đầu thân giao dịch kế tiếp (bên trong giao dịch, trên context của request) — giả «người khác» ghi / xoá chen, hoặc ném deadlock 1205 (khuôn FloorServiceRig của nhóm 3).</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Hàm làm gì: mốc khoá lạc quan hiện tại của ghi chú nâng cao (<c>UpdatedDate ?? CreatedDate</c>, SQL thô — như giao diện đọc từ GetById). Trả về: mốc; Id không tồn tại ⇒ một mốc bất kỳ. Tác dụng phụ: không.</summary>
    /// <param name="id">Id bản ghi.</param>
    /// <returns>Mốc <c>ExpectedUpdatedDate</c> cần gửi.</returns>
    public DateTime Stamp(int id)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"AdvancedNote\" WHERE Id = {id}";
        return command.ExecuteScalar() is string text ? DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : new DateTime(2026, 1, 1);
    }

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + dịch vụ ghi chú nâng cao trên repository THẬT. Trả về: bộ request. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng (chưa ánh xạ ⇒ ngữ cảnh khách sạn rỗng).</param>
    /// <returns>Request giả.</returns>
    public AdvancedNoteRequest Request(int departmentId = Dept1)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).AddInterceptors(References).Options);
        _owned.Add(db);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), [], () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); });
        var serviceLog = new ListLogger<AdvancedNoteService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new AdvancedNoteService(
            serviceLog, new AdvancedNoteRepository(db, _cache, hotel), new RoomAdvancedNoteRepository(db, _cache), logService,
            response, user, mapper, transaction, batch, new NoOpUserMappingService());
        return new AdvancedNoteRequest(db, hotel, service, serviceLog);
    }

    /// <summary>Lệnh Thêm hợp lệ (Loại trống, Sử dụng) — mã / tên suy từ <paramref name="code"/>.</summary>
    /// <param name="code">Mã ghi chú.</param>
    /// <param name="name">Tên ghi chú; null ⇒ «Ghi chu <paramref name="code"/>».</param>
    /// <param name="type">Loại (null = Chưa phân loại).</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateAdvancedNoteCommand NewNote(string code, string? name = null, EAdvancedNoteType? type = null)
        => new() { Code = code, Name = name ?? "Ghi chu " + code, Type = type, Status = true };

    /// <summary>Lệnh Sửa đủ trường (PUT ghi đè đầy đủ) kèm mốc khoá lạc quan: vắng <paramref name="stamp"/> ⇒ mốc HIỆN TẠI của bản ghi (như giao diện vừa mở hộp — A-140 C2).</summary>
    /// <param name="id">Id ghi chú.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="type">Loại.</param>
    /// <param name="status">Trạng thái.</param>
    /// <param name="stamp">Mốc <c>ExpectedUpdatedDate</c> gửi lên; null ⇒ <see cref="Stamp"/>.</param>
    /// <returns>Lệnh sửa.</returns>
    public EditAdvancedNoteCommand EditNote(int id, string code, string name, EAdvancedNoteType? type = null, bool status = true, DateTime? stamp = null)
        => new() { Id = id, Code = code, Name = name, Type = type, Status = status, ExpectedUpdatedDate = stamp ?? Stamp(id) };

    /// <summary>Thêm ghi chú bằng dịch vụ; khẳng định thành công.</summary>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên (null ⇒ suy từ mã).</param>
    /// <param name="type">Loại.</param>
    /// <param name="departmentId">Đơn vị của vai trò tạo (quyết định khách sạn).</param>
    /// <returns>Id ghi chú vừa tạo.</returns>
    public async Task<int> CreateNoteAsync(string code, string? name = null, EAdvancedNoteType? type = null, int departmentId = Dept1)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewNote(code, name, type));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Nạp THẲNG một ghi chú (SQL thô, bỏ qua dịch vụ) — dùng khi cần nhiều dòng nhanh hoặc Loại / Trạng thái chọn sẵn.</summary>
    /// <param name="code">Mã.</param>
    /// <param name="type">Loại (null = trống).</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <param name="hotelId">Khách sạn sở hữu.</param>
    /// <returns>Id dòng vừa nạp.</returns>
    public int SeedNote(string code, EAdvancedNoteType? type = null, bool active = true, int hotelId = 1)
    {
        Execute($"INSERT INTO \"AdvancedNote\" (HotelId, Code, Name, Type, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', 'Ghi chu {code}', {(type is { } t ? ((int)t).ToString() : "NULL")}, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"AdvancedNote\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    /// <summary>Nạp THẲNG một hàng nối ghi chú — phòng (SQL thô) — đóng vai đường ghi của module Phòng.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="advancedNoteId">Ghi chú nâng cao.</param>
    public void SeedRoomLink(int roomId, int advancedNoteId)
        => Execute($"INSERT INTO \"RoomAdvancedNote\" (RoomId, AdvancedNoteId) VALUES ({roomId}, {advancedNoteId})");

    /// <summary>Đọc các dòng (cột → chuỗi nối bằng <c>|</c>) của một câu SQL thô trên kết nối giữ mở.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Mỗi dòng là các cột nối bằng <c>|</c>.</returns>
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

    /// <summary>Đếm số dòng của một câu SQL thô <c>SELECT COUNT(*) …</c> (hoặc lấy giá trị số đầu tiên).</summary>
    /// <param name="sql">Câu đếm.</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    /// <summary>Chạy một câu SQL thô KHÔNG trả dòng trên kết nối giữ mở.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Các <c>Action</c> đã ghi vào <c>adm.Log</c> (theo thứ tự ghi).</summary>
    /// <returns>Danh sách chữ nhật ký.</returns>
    public List<string> LogActions() => Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }
}

/// <summary>Một request giả: context + ngữ cảnh khách sạn + dịch vụ ghi chú nâng cao + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn của request (đọc <c>Violation</c>).</param>
/// <param name="Service">Dịch vụ ghi chú nâng cao cần thử.</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
public sealed record AdvancedNoteRequest(ProbeOperationalContext Db, HotelContext Hotel, AdvancedNoteService Service, ListLogger<AdvancedNoteService> ServiceLog)
{
    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}
