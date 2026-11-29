using System.Data;
using System.Data.Common;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// CÂU KHOÁ TX-28 THẬT (R-12-07-17), KHÔNG CẦN SQL SERVER: repository thật chạy trên DbContext có interceptor chặn mọi lệnh (không gửi tới CSDL), ghi lại chữ lệnh + tham số + thời hạn câu lệnh.
/// Đo được: thứ tự <c>SET LOCK_TIMEOUT</c> → câu khoá → trả lại; gợi ý khoá; tham số lọc <c>HotelId</c>; đổi lỗi 1222 thành «quá hạn khoá». KHÔNG đo được hành vi khoá thật của SQL Server (cần máy chủ).
/// </summary>
public sealed class StockTransferRowLockSqlTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly CaptureLockCommands _commands = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly ProbeOperationalContext _db;
    private readonly HotelContext _hotel;

    /// <summary>Dựng context của khách sạn 1.</summary>
    public StockTransferRowLockSqlTests()
    {
        _connection.Open();
        _db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_connection).AddInterceptors(_commands).Options);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [11] = 1 });
        _hotel = new HotelContext(new FakeCurrentUserService(11), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        _hotel.PrefetchAsync().GetAwaiter().GetResult();
        _db.Ambient = _hotel;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _db.Dispose();
        _cache.Dispose();
        _connection.Dispose();
    }

    private IStockTransferRowLock Locks() => new StockTransferRepository(_db, _cache, _hotel);

    [Fact]
    public async Task KhoaNgayHeThong_KhoaChiaSeGiuDenHetGiaoDich_LocHotelId_CoThoiHan()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        _commands.OnSelect = _ => Table(typeof(DateTime), new DateTime(2026, 11, 21));
        var previous = _db.Database.GetCommandTimeout();

        var date = await Locks().LockSystemDateAsync(TimeSpan.FromSeconds(65));

        date.Should().Be(new DateTime(2026, 11, 21));
        _commands.Texts.Should().HaveCount(3);
        _commands.Texts[0].Should().Be("SET LOCK_TIMEOUT 65000");
        _commands.Texts[1].Should().Be("SELECT [Date] AS [Value] FROM [dbo].[TimeSystem] WITH (HOLDLOCK, ROWLOCK) WHERE [HotelId] = @p0");
        _commands.Texts[2].Should().Be("SET LOCK_TIMEOUT -1");
        _commands.Parameters[1].Should().Equal(1);
        _commands.Timeouts[1].Should().Be(95, "thời hạn câu lệnh dài hơn thời hạn khoá");
        _db.Database.GetCommandTimeout().Should().Be(previous, "trả thời hạn câu lệnh về như cũ");
    }

    [Fact]
    public async Task KhoaSanPham_KhoaDocQuyen_ThamSoSanPhamVaHotelId()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        _commands.OnSelect = _ => Table(typeof(int), 7);

        var found = await Locks().LockProductAsync(7, TimeSpan.FromSeconds(35));

        found.Should().BeTrue();
        _commands.Texts[0].Should().Be("SET LOCK_TIMEOUT 35000");
        _commands.Texts[1].Should().Be("SELECT [Id] AS [Value] FROM [dbo].[Product] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = @p0 AND [HotelId] = @p1");
        _commands.Parameters[1].Should().Equal(7, 1);
    }

    [Fact]
    public async Task KhongCoHang_TraNullHoacFalse()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        _commands.OnSelect = _ => Table(typeof(DateTime));
        (await Locks().LockSystemDateAsync(TimeSpan.FromSeconds(65))).Should().BeNull();
        _commands.OnSelect = _ => Table(typeof(int));
        (await Locks().LockProductAsync(7, TimeSpan.FromSeconds(65))).Should().BeFalse();
    }

    [Fact]
    public async Task Loi1222_ThanhQuaHanKhoa_LoiKhacGiuNguyen()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        _commands.OnSelect = _ => throw SqlExceptionFactory.Create(1222);
        await FluentActions.Awaiting(() => Locks().LockSystemDateAsync(TimeSpan.FromSeconds(65))).Should().ThrowAsync<StockTransferLockTimeoutException>();

        _commands.OnSelect = _ => throw SqlExceptionFactory.Create(1205);
        var thrown = await FluentActions.Awaiting(() => Locks().LockProductAsync(7, TimeSpan.FromSeconds(65))).Should().ThrowAsync<Exception>();
        thrown.Which.Should().NotBeOfType<StockTransferLockTimeoutException>();
        StockTransferRepository.IsLockTimeout(new InvalidOperationException("bọc", SqlExceptionFactory.Create(1222))).Should().BeTrue("chiến lược thử lại có thể bọc thêm một lớp");
    }

    [Fact]
    public async Task QuaHanKhoa_VanTraLockTimeoutVeMacDinh()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var previous = _db.Database.GetCommandTimeout();
        _commands.OnSelect = _ => throw SqlExceptionFactory.Create(1222);

        await FluentActions.Awaiting(() => Locks().LockProductAsync(7, TimeSpan.FromSeconds(65))).Should().ThrowAsync<StockTransferLockTimeoutException>();

        _commands.Texts.Should().HaveCount(3);
        _commands.Texts[2].Should().Be("SET LOCK_TIMEOUT -1");
        _db.Database.GetCommandTimeout().Should().Be(previous);
    }

    [Fact]
    public async Task YeuCauBiHuy_VanTraLockTimeout_KhongBangTokenDaHuy()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        using var source = new CancellationTokenSource();
        _commands.OnSelect = _ =>
        {
            source.Cancel();
            throw new OperationCanceledException(source.Token);
        };

        await FluentActions.Awaiting(() => Locks().LockSystemDateAsync(TimeSpan.FromSeconds(65), source.Token)).Should().ThrowAsync<OperationCanceledException>();

        _commands.Texts.Last().Should().Be("SET LOCK_TIMEOUT -1");
        _commands.CancelledAtStart.Last().Should().BeFalse("câu trả lại không dùng token đã huỷ");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LoiKhiTraLockTimeout_KhongCheLoiGoc_VaKhongHongKetQua(bool lockFails)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        _commands.FailOnRestore = true;
        _commands.OnSelect = _ => lockFails ? throw SqlExceptionFactory.Create(1222) : Table(typeof(int), 7);

        if (lockFails)
            await FluentActions.Awaiting(() => Locks().LockProductAsync(7, TimeSpan.FromSeconds(65))).Should().ThrowAsync<StockTransferLockTimeoutException>();
        else
            (await Locks().LockProductAsync(7, TimeSpan.FromSeconds(65))).Should().BeTrue();

        _commands.Texts.Last().Should().Be("SET LOCK_TIMEOUT -1");
    }

    [Fact]
    public async Task NgoaiGiaoDich_Nem_KhongChayLenhNao()
    {
        await FluentActions.Awaiting(() => Locks().LockSystemDateAsync(TimeSpan.FromSeconds(65))).Should().ThrowAsync<InvalidOperationException>();

        _commands.Texts.Should().BeEmpty();
    }

    [Fact]
    public async Task VaiTroChuaGanKhachSan_Nem_VaGhiViPham()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var unassigned = new HotelContext(new FakeCurrentUserService(99), new FakeAuthorizedUserResolver(), new FakeHotelResolver(new Dictionary<int, int>()), NullLogger<HotelContext>.Instance);
        await unassigned.PrefetchAsync();
        IStockTransferRowLock locks = new StockTransferRepository(_db, _cache, unassigned);

        await FluentActions.Awaiting(() => locks.LockProductAsync(7, TimeSpan.FromSeconds(65))).Should().ThrowAsync<HotelContextRequiredException>();

        unassigned.Violation.Should().NotBeNull();
        _commands.Texts.Should().BeEmpty();
    }

    private static DbDataReader Table(Type type, params object[] values)
    {
        var table = new DataTable();
        table.Columns.Add("Value", type);
        foreach (var value in values) table.Rows.Add(value);
        return table.CreateDataReader();
    }

    /// <summary>Chặn mọi lệnh: ghi chữ + tham số + thời hạn rồi trả kết quả giả.</summary>
    private sealed class CaptureLockCommands : DbCommandInterceptor
    {
        public List<string> Texts { get; } = [];

        public List<object?[]> Parameters { get; } = [];

        public List<int> Timeouts { get; } = [];

        public Func<string, DbDataReader>? OnSelect { get; set; }

        /// <summary>Token của từng lệnh không trả dữ liệu đã bị huỷ lúc bắt đầu hay chưa.</summary>
        public List<bool> CancelledAtStart { get; } = [];

        /// <summary>Làm lỗi câu trả <c>LOCK_TIMEOUT</c> (giao dịch / kết nối hỏng).</summary>
        public bool FailOnRestore { get; set; }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Record(command);
            CancelledAtStart.Add(cancellationToken.IsCancellationRequested);
            if (FailOnRestore && command.CommandText.Contains("LOCK_TIMEOUT -1", StringComparison.Ordinal))
                throw new InvalidOperationException("kết nối đã đóng (thử)");
            return new(InterceptionResult<int>.SuppressWithResult(0));
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Record(command);
            return new(InterceptionResult<DbDataReader>.SuppressWithResult(OnSelect!(command.CommandText)));
        }

        private void Record(DbCommand command)
        {
            Texts.Add(command.CommandText.TrimEnd());   // EF thêm xuống dòng cuối câu
            Parameters.Add(command.Parameters.Cast<DbParameter>().Select(p => p.Value is long number ? (object)(int)number : p.Value).ToArray());
            Timeouts.Add(command.CommandTimeout);
        }
    }
}
