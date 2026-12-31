using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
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
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.BookingStatus;

/// <summary>
/// Giàn thử cho <c>BookingStatusService</c> (danh mục THEO KHÁCH SẠN — A-97): SQLite in-memory + <c>OperationalContext</c> THẬT của host (bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu) + repository THẬT
/// (<c>BookingStatusRepository</c>, <c>ReservationRepository</c>) + <c>HotelContext</c> / <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT. Đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2.
/// Đơn đặt phòng nạp bằng SQL THÔ (module Đặt phòng chưa có).
/// </summary>
public sealed class BookingStatusServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private int _reservationNo;

    static BookingStatusServiceRig()
    {
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
    }

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public BookingStatusServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/>. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose).</summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng (chưa ánh xạ ⇒ ngữ cảnh rỗng).</param>
    /// <param name="wrapTransaction">Tuỳ chọn: bọc bộ chạy giao dịch THẬT (vd <c>CatalogTransactionProbe</c> — đo mức cô lập, cho «người khác» ghi chen trước giao dịch); null = dùng thẳng.</param>
    /// <returns>Request giả.</returns>
    public BookingStatusRequest Request(int departmentId, Func<ITransactionExecutor, ITransactionExecutor>? wrapTransaction = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = 7 };
        var logs = new ListLogger<BookingStatusService>();
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var logService = new LogService(new LogRepository(db, _cache), user);
        ITransactionExecutor transaction = new TransactionExecutor(db);
        if (wrapTransaction != null) transaction = wrapTransaction(transaction);
        var repository = new BookingStatusRepository(db, _cache, hotel);
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new BookingStatusService(
            logs, repository, new ReservationRepository(db, _cache, hotel), new ChannelConnectionRepository(db, _cache, hotel), logService,
            response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new BookingStatusImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, repository, NullLogger<BookingStatusImportService>.Instance);
        return new BookingStatusRequest(hotel, service, import, repository, response, logService, logs);
    }

    /// <summary>Hàm làm gì: thêm nguồn đặt phòng bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công. Trả về: Id vừa tạo.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="status">Sử dụng / Ngừng sử dụng.</param>
    /// <returns>Id.</returns>
    public async Task<int> CreateAsync(int departmentId, string code, string name, bool status = true)
    {
        var request = Request(departmentId);
        var result = await request.Service.Create(new CreateBookingStatusCommand { Code = code, Name = name, Status = status });
        result.Status.Should().BeTrue(result.Message + " " + request.Errors);
        return result.Data!.Id;
    }

    /// <summary>Hàm làm gì: nạp THẲNG một đơn đặt phòng (SQL thô, bỏ qua mọi lớp phạm vi). Tác dụng phụ: một dòng <c>Reservation</c>.</summary>
    /// <param name="hotelId">Khách sạn của đơn.</param>
    /// <param name="bookingStatusId">Nguồn đặt phòng được gán; null = chưa gán.</param>
    public void SeedReservation(int hotelId, int? bookingStatusId)
        => Execute($"INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, BookingStatusId, OrdererFullName, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) "
            + $"VALUES ({hotelId}, 'BK-2026-{++_reservationNo:00000}', 1, 1, 1, {(bookingStatusId is null ? "NULL" : bookingStatusId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))}, 'Khach', 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)");

    /// <summary>Tệp .xlsx nhập nguồn đặt phòng: mẫu sinh từ spec + các dòng (Mã, Tên, Trạng thái) — đúng cách người dùng điền vào mẫu (dòng ví dụ của mẫu còn nguyên bị bỏ qua).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(BookingStatusImportService import, params object?[][] rows)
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

    /// <summary>
    /// Hàm làm gì: mốc khoá lạc quan HIỆN TẠI của một nguồn đặt phòng — <c>UpdatedDate ?? CreatedDate</c> đọc THẲNG từ CSDL (bỏ qua phạm vi khách sạn), đúng giá trị giao diện nhận ở GetById và gửi lại ở <c>ExpectedUpdatedDate</c> (A-140 C2).
    /// Trả về: mốc. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="id">Id bản ghi.</param>
    /// <returns>Mốc hiện tại.</returns>
    public DateTime StampOf(int id)
        => DateTime.Parse(Rows($"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"BookingStatus\" WHERE Id = {id}").Single(), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: chạy THẲNG một câu ghi SQL (bỏ qua mọi lớp phạm vi) — mô phỏng người khác ghi chen. Tham số: <paramref name="sql"/>. Tác dụng phụ: ghi CSDL.</summary>
    /// <param name="sql">Câu ghi.</param>
    public void ExecuteSql(string sql) => Execute(sql);

    /// <summary>Hàm làm gì: các dòng nhật ký (<c>adm.Log.Action</c>) của MỘT bản ghi theo thứ tự ghi. Tham số: <paramref name="id"/>. Trả về: danh sách chữ.</summary>
    /// <param name="id">Id bản ghi (ObjectId).</param>
    /// <returns>Các dòng nhật ký.</returns>
    public List<string> LogsOf(int id) => Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");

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
