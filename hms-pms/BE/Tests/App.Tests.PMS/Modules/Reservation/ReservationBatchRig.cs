using System.Linq.Expressions;
using System.Text;
using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OfficeOpenXml;
using PTCore.Application;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Giàn test HÀNH VI của khung lô ĐỢT 4 (A-137): dựng <see cref="ReservationBatchService"/> trên CÙNG DbContext / SQLite của <see cref="ReservationRequest"/> — mỗi dòng gọi
/// <see cref="ReservationService"/> THẬT (lệnh đơn lẻ đợt 1–2, Folio thật); «nhận» lô là bản giả (SQLite không có khoá hàng); quốc tịch giả (VN = 1, US = 2); kho tệp tạm ở thư mục tạm riêng;
/// bộ đọc xlsx THẬT của lõi (<see cref="ExcelImportService"/>, EPPlus) để test ô ngày / ô số thật (review R3, A-146).
/// </summary>
public sealed class ReservationBatchRig : IDisposable
{
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    static ReservationBatchRig() => ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook

    public ReservationBatchRig()
    {
        Rig = new ReservationRig();
        FileRoot = Path.Combine(Path.GetTempPath(), "rs4-files-" + Guid.NewGuid().ToString("N"));
        Files = new ReservationGuestImportFileStore(FileRoot);
    }

    public ReservationRig Rig { get; }

    public string FileRoot { get; }

    public ReservationGuestImportFileStore Files { get; }

    /// <summary>Móc gọi mỗi lần dịch vụ đọc danh mục quốc tịch (giả lập lần gửi song song chen giữa — test «raced»).</summary>
    public Action? OnNationalities { get; set; }

    /// <summary>Bộ nhớ đệm dùng chung của các request (bảng xem trước nhập khách).</summary>
    public IMemoryCache Cache => _cache;

    /// <summary>Dựng request + dịch vụ lô (khách sạn <paramref name="departmentId"/>).</summary>
    public (ReservationRequest Request, ReservationBatchService Batch, FakeReservationBatchClaim Claim, ListLogger<ReservationBatchService> Log) Request(int departmentId = ReservationRig.Dept1)
    {
        var r = Rig.Request(departmentId);
        var db = r.Db;
        var hotel = r.Hotel;
        var claim = new FakeReservationBatchClaim();
        var log = new ListLogger<ReservationBatchService>();
        var nationalities = new Mock<INationalityRepository>();
        nationalities.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .Callback(() => OnNationalities?.Invoke())
            .ReturnsAsync([new Nationality { Id = 1, Code = "VN", Name = "Việt Nam" }, new Nationality { Id = 2, Code = "US", Name = "Hoa Kỳ" }]);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var service = new ReservationBatchService(
            log, r.Service, new ReservationRepository(db, _cache, hotel), new ReservationRoomRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel),
            new FloorRepository(db, _cache, hotel), new RoomConnectionRepository(db, _cache), new RoomTypeRepository(db, _cache, hotel),
            new BatchOperationRepository(db, _cache, hotel), new BatchOperationItemRepository(db, _cache), claim, new ReservationRepository(db, _cache, hotel), r.Locks, new HotelRepository(db, _cache), hotel, timeView,
            r.CustomerCommands, nationalities.Object, Files, new ExcelImportService(NullLogger<ExcelImportService>.Instance), r.Events, new LogService(new LogRepository(db, _cache), r.User), r.User,
            new TransactionExecutor(db), new CommandRequestRepository(db, _cache, hotel), _cache, r.BalanceView, r.Gate, r.Customers);   // VW-06 THẬT (cờ tiền giờ / phụ phí của dòng Check-out — decisions #106 mục 2)
        return (r, service, claim, log);
    }

    /// <summary>Tệp CSV UTF-8 (dòng tiêu đề chuẩn + các dòng).</summary>
    public static byte[] Csv(params string[] rows)
        => Encoding.UTF8.GetBytes(string.Join("\r\n", new[] { string.Join(",", ReservationBatchRules.ImportHeaders) }.Concat(rows)) + "\r\n");

    public long Count(string sql) => Rig.Base.Count(sql);

    public void Dispose()
    {
        Rig.Dispose();
        _cache.Dispose();
        try
        {
            if (Directory.Exists(FileRoot))
                Directory.Delete(FileRoot, recursive: true);
        }
        catch (IOException) { /* dọn sau */ }
    }
}
