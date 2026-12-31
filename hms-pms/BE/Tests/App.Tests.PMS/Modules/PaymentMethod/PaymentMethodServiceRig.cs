using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.AdvancedNote;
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
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>
/// Giàn thử cho <c>PaymentService</c> (module PaymentMethod, entity <c>Payment</c>; danh mục THEO KHÁCH SẠN — A-97): SQLite in-memory + <c>OperationalContext</c> THẬT của host (bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu) + repository THẬT
/// (<c>PaymentRepository</c>, <c>ReservationRepository</c>) + <c>HotelContext</c> / <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT. Đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2.
/// Đơn đặt phòng nạp bằng SQL THÔ (module Đặt phòng chưa có).
/// </summary>
public sealed class PaymentMethodServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private int _reservationNo;

    static PaymentMethodServiceRig()
    {
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
    }

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public PaymentMethodServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Bộ ghi các lần đọc bảng tham chiếu <c>Reservation</c> của mọi request (giao dịch nào, mức cô lập nào — A-140 C3).</summary>
    public CatalogReferenceCountRecorder References { get; } = new("Reservation");

    /// <summary>Việc chạy MỘT lần ở đầu thân giao dịch kế tiếp (bên trong giao dịch, trên context của request) — giả «người khác» ghi / xoá chen, hoặc ném deadlock 1205 (khuôn FloorServiceRig của nhóm 3).</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Hàm làm gì: mốc khoá lạc quan hiện tại của hình thức thanh toán (<c>UpdatedDate ?? CreatedDate</c>, SQL thô — như giao diện đọc từ GetById). Trả về: mốc; Id không tồn tại ⇒ một mốc bất kỳ. Tác dụng phụ: không.</summary>
    /// <param name="id">Id bản ghi.</param>
    /// <returns>Mốc <c>ExpectedUpdatedDate</c> cần gửi.</returns>
    public DateTime Stamp(int id)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"Payment\" WHERE Id = {id}";
        return command.ExecuteScalar() is string text ? DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : new DateTime(2026, 1, 1);
    }

    /// <summary>Hàm làm gì: dựng một <c>OperationalContext</c> THẬT trên cùng kết nối để đọc mô hình EF. Trả về: context (nơi gọi dispose). Tác dụng phụ: không.</summary>
    /// <returns>Context của host.</returns>
    public OperationalContext ModelContext() => new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);

    /// <summary>Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/>. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose).</summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng (chưa ánh xạ ⇒ ngữ cảnh rỗng).</param>
    /// <returns>Request giả.</returns>
    public PaymentMethodRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).AddInterceptors(References).Options);
        _owned.Add(db);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = 7 };
        var logs = new ListLogger<PaymentService>();
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), [], () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); });
        var repository = new PaymentRepository(db, _cache, hotel);
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new PaymentService(
            logs, repository, new ReservationRepository(db, _cache, hotel), new ChannelConnectionRepository(db, _cache, hotel), logService,
            response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new PaymentImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, repository, NullLogger<PaymentImportService>.Instance);
        return new PaymentMethodRequest(hotel, service, import, repository, response, logService, logs);
    }

    /// <summary>Hàm làm gì: thêm hình thức thanh toán bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công. Trả về: Id vừa tạo.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="status">Sử dụng / Ngừng sử dụng.</param>
    /// <returns>Id.</returns>
    public async Task<int> CreateAsync(int departmentId, string code, string name, bool status = true)
    {
        var request = Request(departmentId);
        var result = await request.Service.Create(new CreatePaymentCommand { Code = code, Name = name, Status = status });
        result.Status.Should().BeTrue(result.Message + " " + request.Errors);
        return result.Data!.Id;
    }

    /// <summary>Hàm làm gì: nạp THẲNG một đơn đặt phòng (SQL thô, bỏ qua mọi lớp phạm vi). Tác dụng phụ: một dòng <c>Reservation</c>.</summary>
    /// <param name="hotelId">Khách sạn của đơn.</param>
    /// <param name="paymentId">Hình thức thanh toán được gán; null = chưa gán.</param>
    public void SeedReservation(int hotelId, int? paymentId)
        => Execute($"INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, PaymentId, OrdererFullName, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) "
            + $"VALUES ({hotelId}, 'BK-2026-{++_reservationNo:00000}', 1, 1, 1, {(paymentId is null ? "NULL" : paymentId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))}, 'Khach', 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)");

    /// <summary>Tệp .xlsx nhập hình thức thanh toán: mẫu sinh từ spec + các dòng (Mã, Tên, Trạng thái) — đúng cách người dùng điền vào mẫu (dòng ví dụ của mẫu còn nguyên bị bỏ qua).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(PaymentImportService import, params object?[][] rows)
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

    /// <summary>Hàm làm gì: đọc kết quả một câu SELECT thành «a|b|c» mỗi dòng.</summary>
    /// <param name="sql">Câu đọc.</param>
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

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var item in _owned) item.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    private void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
