using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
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

namespace App.Tests.PMS.Modules.Partner;

/// <summary>Giàn tối thiểu dịch vụ đối tác trên SQLite với H1 thật (hai khách sạn, nhóm nguồn khách đã nạp). Dùng cho ca Nhập / Xuất và ca cách ly / bảo vệ khi xoá của module (D-32: không test hành vi diện rộng).</summary>
public sealed class PartnerServiceRig : IDisposable
{
    public const int Dept1 = 11;
    public const int Dept2 = 22;
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    static PartnerServiceRig() => ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");

    public PartnerServiceRig()
    {
        HttpContextStub.EnsureInit();
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
        SeedHotel(1, "KS1", Dept1);
        SeedHotel(2, "KS2", Dept2);
        SeedGroup(10, 1, "DAI_LY", active: true);
        SeedGroup(11, 1, "NGUNG", active: false);
        SeedGroup(20, 2, "DAI_LY", active: true);
    }

    public SqliteConnection Connection { get; }

    /// <summary>Mức cô lập của MỌI giao dịch mở qua <c>ITransactionExecutor</c> của các request (A-140 C3 — Sửa / Xoá đơn / Xoá lô).</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Chạy MỘT lần ngay đầu giao dịch kế tiếp (trước thân giao dịch) — mô phỏng người khác ghi chen / bế tắc.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Đơn vị mà người dùng có vai trò (A-243: chỉ xem được khách sạn của các đơn vị này). Mặc định cả hai khách sạn.</summary>
    public List<int> RoleDepartments { get; } = [Dept1, Dept2];

    public PartnerRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), Isolations, () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); });
        var partners = new PartnerRepository(db, _cache, hotel);
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var serviceLog = new ListLogger<PartnerService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new PartnerService(
            serviceLog, partners, groups, new ReservationRepository(db, _cache, hotel), new ChannelConnectionRepository(db, _cache, hotel), new PartnerReceiptRepository(db, _cache, hotel), new EInvoiceRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), hotel, RoleBasedCrossHotelAccess.Create(hotel, user, new HotelRepository(db, _cache), RoleDepartments), logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new PartnerImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, partners, groups, NullLogger<PartnerImportService>.Instance);
        var directory = new PartnerDirectory(NullLogger<PartnerDirectory>.Instance, partners, groups, hotel, mapper);
        return new PartnerRequest(hotel, service, import, serviceLog, partners, response, directory, db);
    }

    public static CreatePartnerCommand NewPartner(int groupId, string code, string? name = null) => new() { PartnerGroupId = groupId, Code = code, Name = name ?? "Doi tac " + code, ConfirmWarnings = true };

    public static MemoryStream ImportFile(PartnerImportService import, params object?[][] rows)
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

    /// <summary>Nạp một đơn đặt phòng tham chiếu đối tác (để chặn xoá).</summary>
    public void SeedReservation(int hotelId, int partnerId, string reference)
    {
        // Gieo THẲNG bằng SQL (Reservation đã có phạm vi khách sạn từ module Đặt phòng #28: ghi bằng EF cần ngữ cảnh khách sạn).
        Execute($"INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, OrdererFullName, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) VALUES ({hotelId}, '{reference}', 1, {partnerId}, 10, 'Khach', 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)");
    }

    /// <summary>Nạp một phiếu thu công nợ tham chiếu đối tác.</summary>
    public void SeedReceipt(int hotelId, int partnerId)
        => Execute($"INSERT INTO \"PartnerReceipt\" (HotelId, PartnerId, ServiceId, DateSystem, Kind, Amount, CreatedDate, CreatedUser) VALUES ({hotelId}, {partnerId}, 1, '2026-01-01 00:00:00', 0, 1, '2026-01-01 00:00:00', 0)");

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

    private void SeedHotel(int id, string code, int departmentId)
        => Execute("INSERT INTO Hotel (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({id}, '{code}', {departmentId}, 'Khach san {id}', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0)");

    private void SeedGroup(int id, int hotelId, string code, bool active)
        => Execute($"INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES ({id}, {hotelId}, '{code}', 'Nhom {code} {hotelId}', {(active ? 1 : 0)}, 0, '2026-01-01 00:00:00', 0)");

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
