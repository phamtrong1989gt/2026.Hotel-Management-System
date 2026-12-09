using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.CatalogStamp;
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

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>
/// Giàn thử cho <c>TaxAndServiceChargeService</c> (module #17 — danh mục THEO KHÁCH SẠN): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>: bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu)
/// + repository THẬT (<c>TaxAndServiceChargeRepository</c>, <c>HotelRepository</c>) + <c>HotelContext</c> THẬT + <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn: đơn vị <see cref="Dept1"/> → khách sạn 1 (mặc định thuế 10 · phí dịch vụ 5), <see cref="Dept2"/> → khách sạn 2 (mặc định thuế 8 · phí dịch vụ 7,5) — khác nhau để thử «mặc định THEO khách sạn». Mỗi «request» (<see cref="Request"/>) dựng context + ngữ cảnh khách sạn MỚI
/// (đã phân giải trước như <c>HotelScopeViolationFilter</c> làm), nên <c>Violation</c> của request này không lẫn sang request khác. Mức nạp bằng SQL THÔ (<see cref="SeedLevel"/>) khi cần dòng mà dịch vụ không tạo được (dữ liệu K77 / dữ liệu cũ).
/// </summary>
public sealed class TaxAndServiceChargeRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người dùng đang đăng nhập của dịch vụ.</summary>
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly MemoryDistributedCache _batchCache = new(Options.Create(new MemoryDistributedCacheOptions()));   // kho idempotency của lô DÙNG CHUNG giữa các request (đúng như máy chủ thật)
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn) + hai khách sạn có mức mặc định khác nhau.</summary>
    public TaxAndServiceChargeRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
        SeedHotel(1, "KS01", "Khach san 01", Dept1, defaultTax: 10m, defaultCharge: 5m);
        SeedHotel(2, "KS02", "Khach san 02", Dept2, defaultTax: 8m, defaultCharge: 7.5m);
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả «đơn vị → khách sạn».</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + ngữ cảnh khách sạn đã phân giải + dịch vụ mức thuế phí + bộ nhập Excel, đều trên repository THẬT.
    /// Tham số: <paramref name="departmentId"/> — <see cref="Dept1"/> / <see cref="Dept2"/> / đơn vị chưa ánh xạ. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose); gọi resolver giả một lần.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request giả.</returns>
    public TaxAndServiceChargeRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new CatalogTransactionProbe(new TransactionExecutor(db));   // bộ chạy THẬT + ghi mức cô lập + chỗ «người khác ghi chen» (A-140 C3)
        var levels = new TaxAndServiceChargeRepository(db, _cache, hotel);
        var serviceLog = new ListLogger<TaxAndServiceChargeService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(_batchCache),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new TaxAndServiceChargeService(
            serviceLog, levels, new HotelRepository(db, _cache), hotel, logService,
            response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new TaxAndServiceChargeImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, levels, NullLogger<TaxAndServiceChargeImportService>.Instance);
        return new TaxAndServiceChargeRequest(db, hotel, service, import, serviceLog, levels, response, logService) { Transactions = transaction };
    }

    /// <summary>Lệnh Thêm hợp lệ (Sử dụng).</summary>
    /// <param name="type">Loại.</param>
    /// <param name="percentage">Mức (%).</param>
    /// <param name="status">Trạng thái.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateTaxAndServiceChargeCommand NewLevel(ETaxServiceChargeType type, decimal percentage, bool status = true) => new() { Type = type, Percentage = percentage, Status = status };

    /// <summary>Lệnh Sửa đủ trường — mang mốc HIỆN TẠI của mức (<see cref="StampOf"/>, A-140 C2) như giao diện vừa mở hộp.</summary>
    /// <param name="id">Id mức.</param>
    /// <param name="type">Loại.</param>
    /// <param name="percentage">Mức (%).</param>
    /// <param name="status">Trạng thái.</param>
    /// <returns>Lệnh sửa.</returns>
    public EditTaxAndServiceChargeCommand EditLevel(int id, ETaxServiceChargeType type, decimal percentage, bool status = true) => new() { Id = id, Type = type, Percentage = percentage, Status = status, ExpectedUpdatedDate = StampOf(id) };

    /// <summary>Thêm mức bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="type">Loại.</param>
    /// <param name="percentage">Mức (%).</param>
    /// <param name="status">Trạng thái.</param>
    /// <returns>Id mức vừa tạo.</returns>
    public async Task<int> CreateLevelAsync(int departmentId, ETaxServiceChargeType type, decimal percentage, bool status = true)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewLevel(type, percentage, status));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Thêm một khách sạn (SQL thô — cùng cột bắt buộc với DDL).</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="departmentId">Đơn vị ánh xạ.</param>
    /// <param name="defaultTax">Thuế suất mặc định (null = chưa đặt).</param>
    /// <param name="defaultCharge">Phí dịch vụ mặc định (null = chưa đặt).</param>
    public void SeedHotel(int id, string code, string name, int departmentId, decimal? defaultTax = null, decimal? defaultCharge = null)
        => Execute("INSERT INTO Hotel (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser, DefaultTaxRate, DefaultServiceCharge) " +
                   $"VALUES ({id}, '{code}', {departmentId}, '{name}', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0, {Num(defaultTax)}, {Num(defaultCharge)})");

    /// <summary>Đổi hai mức mặc định của một khách sạn (SQL thô) — dựng ca «chưa đặt mức mặc định» (null) hoặc đổi mức mặc định giữa chừng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="defaultTax">Thuế suất mặc định mới (null = chưa đặt).</param>
    /// <param name="defaultCharge">Phí dịch vụ mặc định mới (null = chưa đặt).</param>
    public void SetHotelDefaults(int hotelId, decimal? defaultTax, decimal? defaultCharge)
        => Execute($"UPDATE Hotel SET DefaultTaxRate = {Num(defaultTax)}, DefaultServiceCharge = {Num(defaultCharge)} WHERE Id = {hotelId}");

    /// <summary>Nạp THẲNG một mức (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai dữ liệu K77 / dữ liệu cũ.</summary>
    /// <param name="hotelId">Khách sạn của mức.</param>
    /// <param name="type">Loại (0 Tax · 1 ServiceCharge).</param>
    /// <param name="percentage">Mức (%).</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id mức.</returns>
    public int SeedLevel(int hotelId, byte type, decimal percentage, bool active = true)
    {
        Execute($"INSERT INTO \"TaxAndServiceCharge\" (HotelId, Type, Percentage, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {type}, {Num(percentage)}, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT MAX(Id) FROM \"TaxAndServiceCharge\" WHERE HotelId = {hotelId}");
    }

    /// <summary>Tệp .xlsx nhập mức thuế phí: mẫu sinh từ spec + các dòng (Loại, Mức (%)) — đúng cách người dùng điền vào mẫu (dòng ví dụ của mẫu còn nguyên bị bỏ qua).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(TaxAndServiceChargeImportService import, params object?[][] rows)
        => ImportFile(import, swapColumns: false, rows);

    /// <summary>Như <see cref="ImportFile(TaxAndServiceChargeImportService, object?[][])"/> nhưng cho phép ĐẢO thứ tự hai cột trong tệp (người dùng kéo cột Mức lên trước cột Loại).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="swapColumns">true = cột Mức đứng trước cột Loại.</param>
    /// <param name="rows">Các dòng dữ liệu theo thứ tự (Loại, Mức).</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(TaxAndServiceChargeImportService import, bool swapColumns, params object?[][] rows)
    {
        var spec = import.GetImportSpec();
        var excel = new ExcelImportService(NullLogger<ExcelImportService>.Instance);
        using var package = new ExcelPackage(new MemoryStream(excel.BuildTemplate(spec)));
        var sheet = package.Workbook.Worksheets[0];
        var headerRow = spec.Notes.Count + 1;
        if (swapColumns)
        {
            for (var r = headerRow; r <= headerRow + 2; r++)   // tiêu đề + dòng chú thích + dòng ví dụ đi theo cột (đảo cả ba để khung vẫn nhận ra chúng)
            {
                var first = sheet.Cells[r, 1].Value;
                sheet.Cells[r, 1].Value = sheet.Cells[r, 2].Value;
                sheet.Cells[r, 2].Value = first;
            }
        }
        var row = headerRow + 3;   // tiêu đề + dòng chú thích + dòng ví dụ
        foreach (var cells in rows)
        {
            var ordered = swapColumns ? cells.Reverse().ToArray() : cells;
            for (var c = 0; c < ordered.Length; c++) sheet.Cells[row, c + 1].Value = ordered[c];
            row++;
        }
        return new MemoryStream(package.GetAsByteArray());
    }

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
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))));
        return rows;
    }

    /// <summary>Mốc HIỆN TẠI của một mức (<c>UpdatedDate</c>, chưa sửa thì <c>CreatedDate</c> — <c>CatalogEditStamp.Of</c>) đọc thẳng bằng SQL — đóng vai giao diện gửi lại mốc nhận từ GetById (A-140 C2); không còn dòng ⇒ null.</summary>
    /// <param name="id">Id mức.</param>
    /// <returns>Mốc hoặc null.</returns>
    public DateTime? StampOf(int id)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"TaxAndServiceCharge\" WHERE Id = {id}";
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : DateTime.Parse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Đếm số dòng của một câu SQL thô <c>SELECT COUNT(*) …</c>.</summary>
    /// <param name="sql">Câu đếm.</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Chạy một câu SQL thô KHÔNG trả dòng trên kết nối giữ mở.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Đọc các dòng nhật ký (<c>adm.Log</c>) của một đối tượng theo thứ tự ghi — để khẳng định MỘT dòng mỗi trường.</summary>
    /// <param name="objectId">Id mức.</param>
    /// <returns>Nội dung các dòng nhật ký.</returns>
    public List<string> LogLines(int objectId)
        => Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{objectId}' ORDER BY Id");

    private static string Num(decimal? value) => value is null ? "NULL" : value.Value.ToString(CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }
}
