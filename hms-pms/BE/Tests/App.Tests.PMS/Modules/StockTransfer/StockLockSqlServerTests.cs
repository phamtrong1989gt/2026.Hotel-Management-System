using System.Diagnostics;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// Khoá ghi tồn (TX-28 chuyển kho · TX-13 nhập kho) trên SQL Server THẬT: dịch vụ, repository và câu khoá hàng THẬT, mỗi lệnh một DbContext / kết nối riêng, chạy với <c>READ_COMMITTED_SNAPSHOT</c> tắt và bật.
/// Cần biến môi trường <c>TEST_PMS_SQLSERVER</c> (xem <see cref="StockLockSqlServerDatabase"/>); vắng ⇒ BỎ QUA có lý do, KHÔNG phải «xanh».
/// </summary>
public sealed class StockLockSqlServerTests
{
    private const int Department = 11;
    private const string TodayText = "2026-11-21";
    private const string CountTransfers = "SELECT COUNT(*) FROM dbo.StockTransfer";
    private const string CountTransferMovements = "SELECT COUNT(*) FROM dbo.StockMovement WHERE TransferId IS NOT NULL";
    private const string CountMovements = "SELECT COUNT(*) FROM dbo.StockMovement";
    private const string CountReceipts = "SELECT COUNT(*) FROM dbo.StockReceipt";

    private static readonly DateTime Today = new(2026, 11, 21);
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(120);

    [Fact]
    public void LuocDoTam_DuBangCuaKhoVaNhatKy_KhongCanMayChu()
    {
        var batches = StockLockSqlServerDatabase.SchemaBatches();

        foreach (var table in new[] { "Hotel", "Unit", "Product", "Warehouse", "TimeSystem", "StockMovement", "StockTransfer", "StockReceipt", "CommandRequest" })
            batches.Should().Contain(x => x.Contains($"CREATE TABLE dbo.{table} (", StringComparison.Ordinal), table);
        batches.Should().Contain(x => x.Contains("CREATE TABLE [adm].[Log]", StringComparison.Ordinal));
        batches.Should().NotContain(x => x.Trim() == "GO");
    }

    [Theory]
    [InlineData("(localdb)\\pms", true)]
    [InlineData("tcp:localhost,1433", true)]
    [InlineData(".", true)]
    [InlineData("db-dung-chung", false)]
    [InlineData("10.0.0.5\\sql", false)]
    public void ChiChapNhanMayChuCucBo(string dataSource, bool local)
        => StockLockSqlServerDatabase.IsLocalServer(dataSource).Should().Be(local);

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NhieuLenhChuyenCungLuc_DungMotLenhGhi_ConLaiTonDaDoi(bool readCommittedSnapshot)
    {
        await using var database = await StockLockSqlServerDatabase.CreateAsync(readCommittedSnapshot, Today, Department);
        var held = await database.HoldProductLockAsync();
        var requests = Enumerable.Range(1, 8).Select(i => (Index: i, Request: Transfer(database))).ToList();
        var running = requests.Select(x => Task.Run(() => x.Request.Service.CreateStockTransfer(TransferCommand(database, $"sql-{x.Index}")))).ToList();

        await database.WaitForLockWaitersAsync(requests.Count);   // cả tám lệnh đang xếp hàng ở khoá sản phẩm
        await held.DisposeAsync();
        var results = await Task.WhenAll(running).WaitAsync(Deadline);

        var errors = string.Join(" | ", requests.SelectMany(x => x.Request.Log.Entries).Select(x => x.Exception?.Message ?? x.Message));
        results.Count(x => x.Status).Should().Be(1, errors);
        results.Where(x => !x.Status).Select(x => x.Data?.ResultCode).Should().AllBe("ERR-STATE", errors);
        results.Where(x => !x.Status).Select(x => x.Data?.CurrentSourceStock).Should().AllBeEquivalentTo(14m);
        (await database.ScalarAsync<int>(CountTransfers)).Should().Be(1);
        (await database.ScalarAsync<int>(CountTransferMovements)).Should().Be(2);
        (await database.ScalarAsync<int>(CountMovements)).Should().Be(3, "một dòng tồn đầu + hai dòng của phiếu duy nhất");
        await DisposeAsync(requests.Select(x => x.Request.Db));
    }

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KetNoiKhacGiuKhoaSanPhamQuaHan_BaoBan_KhongGhiGi(bool readCommittedSnapshot)
    {
        await using var database = await StockLockSqlServerDatabase.CreateAsync(readCommittedSnapshot, Today, Department);
        await database.SetGateTimeoutAsync(1);   // thời hạn khoá = 1 + 5 giây
        await using var held = await database.HoldProductLockAsync();
        var request = Transfer(database);
        var watch = Stopwatch.StartNew();

        var result = await request.Service.CreateStockTransfer(TransferCommand(database, "sql-busy")).WaitAsync(Deadline);

        result.Status.Should().BeFalse();
        result.Data?.ResultCode.Should().Be(StockTransferRules.CodeErrBusy, string.Join(" | ", request.Log.Entries.Select(x => x.Exception?.Message ?? x.Message)));
        watch.Elapsed.Should().BeGreaterThan(TimeSpan.FromSeconds(5), "phải chờ hết thời hạn khoá rồi mới báo bận");
        (await database.ScalarAsync<int>(CountTransfers)).Should().Be(0);
        (await database.ScalarAsync<int>(CountMovements)).Should().Be(1);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.CommandRequest")).Should().Be(0);
        await DisposeAsync([request.Db]);
    }

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NhapKhoDungTruocTrongHangKhoa_ChuyenKhoThayTonMoi_KhongGhiTrenTonCu(bool readCommittedSnapshot)
    {
        await using var database = await StockLockSqlServerDatabase.CreateAsync(readCommittedSnapshot, Today, Department);
        var held = await database.HoldProductLockAsync();
        var receive = Receive(database);
        var transfer = Transfer(database);

        var receiving = Task.Run(() => receive.Service.Create(ReceiptCommand(database, "sql-receive", database.ProductId)));
        await database.WaitForLockWaitersAsync(1);
        var transferring = Task.Run(() => transfer.Service.CreateStockTransfer(TransferCommand(database, "sql-after-receive")));
        await database.WaitForLockWaitersAsync(2);
        await held.DisposeAsync();
        var received = await receiving.WaitAsync(Deadline);
        var transferred = await transferring.WaitAsync(Deadline);

        received.Status.Should().BeTrue(string.Join(" | ", receive.Log.Entries.Select(x => x.Exception?.Message ?? x.Message)));
        transferred.Status.Should().BeFalse("tồn đã đổi từ 24 thành 34 trước khi chuyển kho giữ được khoá");
        transferred.Data?.ResultCode.Should().Be("ERR-STATE", string.Join(" | ", transfer.Log.Entries.Select(x => x.Exception?.Message ?? x.Message)));
        transferred.Data?.CurrentSourceStock.Should().Be(34m);
        (await database.ScalarAsync<int>(CountTransfers)).Should().Be(0);
        (await database.ScalarAsync<int>(CountMovements)).Should().Be(2);
        await DisposeAsync([receive.Db, transfer.Db]);
    }

    /// <summary>
    /// Hai phiếu nhập CHỒNG sản phẩm nhưng liệt kê NGƯỢC thứ tự ([A, B] và [B, A]) cùng chờ khoá sản phẩm A: nhờ khoá theo Id TĂNG DẦN (R-12-03-13) cả hai cùng xếp hàng ở A rồi ghi lần lượt — KHÔNG có lệnh nào bị chọn làm nạn nhân bế tắc.
    /// </summary>
    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HaiPhieuNhapChongSanPham_LietKeNguocThuTu_KhoaTangDan_KhongBeTac(bool readCommittedSnapshot)
    {
        await using var database = await StockLockSqlServerDatabase.CreateAsync(readCommittedSnapshot, Today, Department);
        var held = await database.HoldProductLockAsync();
        var first = Receive(database);
        var second = Receive(database);

        var firstTask = Task.Run(() => first.Service.Create(ReceiptCommand(database, "sql-order-1", database.ProductId, database.SecondProductId)));
        await database.WaitForLockWaitersAsync(1);
        var secondTask = Task.Run(() => second.Service.Create(ReceiptCommand(database, "sql-order-2", database.SecondProductId, database.ProductId)));
        await database.WaitForLockWaitersAsync(2);
        await held.DisposeAsync();
        var firstResult = await firstTask.WaitAsync(Deadline);
        var secondResult = await secondTask.WaitAsync(Deadline);

        firstResult.Status.Should().BeTrue(string.Join(" | ", first.Log.Entries.Select(x => x.Exception?.Message ?? x.Message)));
        secondResult.Status.Should().BeTrue(string.Join(" | ", second.Log.Entries.Select(x => x.Exception?.Message ?? x.Message)));
        (await database.ScalarAsync<int>(CountReceipts)).Should().Be(2);
        (await database.ScalarAsync<int>(CountMovements)).Should().Be(5, "một dòng tồn đầu + hai phiếu × hai dòng");
        await DisposeAsync([first.Db, second.Db]);
    }

    private static CreateStockReceiptCommand ReceiptCommand(StockLockSqlServerDatabase database, string requestId, params int[] productIds) => new()
    {
        WarehouseId = database.MainId, ExpectedDate = TodayText, RequestId = requestId,
        Lines = productIds.Select(x => new StockReceiptLineItem { ProductId = x, Quantity = 10m }).ToList(),
    };

    private static CreateStockTransferCommand TransferCommand(StockLockSqlServerDatabase database, string requestId) => new()
    {
        ProductId = database.ProductId, FromWarehouseId = database.MainId, ToWarehouseId = database.BarId, Quantity = 10m, ExpectedDate = TodayText, ExpectedStock = 24m, RequestId = requestId,
    };

    private static async Task DisposeAsync(IEnumerable<DbContext> contexts)
    {
        foreach (var context in contexts)
            await context.DisposeAsync();
    }

    private static HotelContext Hotel(StockLockSqlServerDatabase database)
    {
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Department] = database.HotelId });
        var hotel = new HotelContext(new FakeCurrentUserService(Department), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        return hotel;
    }

    private static (StockTransferService Service, ListLogger<StockTransferService> Log, DbContext Db) Transfer(StockLockSqlServerDatabase database)
    {
        var hotel = Hotel(database);
        var db = database.NewContext(hotel);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var user = new FakeCurrentUserService(Department);
        var response = new ResponseService(PTCoreMapping.CreateMapper(new PmsMappingProfile()), new NoOpUserMappingService());
        var log = new ListLogger<StockTransferService>();
        var repository = new StockTransferRepository(db, cache, hotel);
        var timeSystem = new TimeSystemRepository(db, cache, hotel);
        var movements = new StockMovementRepository(db, cache, hotel);
        var service = new StockTransferService(
            log, repository, repository, movements,
            new ProductRepository(db, cache, hotel), new WarehouseRepository(db, cache, hotel), new UnitRepository(db, cache, hotel), new HotelRepository(db, cache),
            hotel, new TimeSystemView(timeSystem, hotel), new CommandRequestRepository(db, cache, hotel), new RecordingStockPublisher(() => true, () => 0),
            new LogService(new LogRepository(db, cache), user), response, user, new TransactionExecutor(db), new NoOpUserMappingService());
        return (service, log, db);
    }

    private static (StockReceiptService Service, ListLogger<StockReceiptService> Log, DbContext Db) Receive(StockLockSqlServerDatabase database)
    {
        var hotel = Hotel(database);
        var db = database.NewContext(hotel);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var user = new FakeCurrentUserService(Department);
        var log = new ListLogger<StockReceiptService>();
        var timeSystem = new TimeSystemRepository(db, cache, hotel);
        var service = new StockReceiptService(
            log, new StockReceiptRepository(db, cache, hotel), new StockTransferRepository(db, cache, hotel), new StockMovementRepository(db, cache, hotel),
            new ProductRepository(db, cache, hotel), new WarehouseRepository(db, cache, hotel), new UnitRepository(db, cache, hotel), new HotelRepository(db, cache),
            hotel, new TimeSystemView(timeSystem, hotel), new CommandRequestRepository(db, cache, hotel), new RecordingStockPublisher(() => true, () => 0),
            new LogService(new LogRepository(db, cache), user), user, new TransactionExecutor(db), new NoOpUserMappingService());
        return (service, log, db);
    }
}
