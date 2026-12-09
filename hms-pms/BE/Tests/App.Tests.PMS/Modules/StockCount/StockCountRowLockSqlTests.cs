using System.Data;
using System.Data.Common;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// CÂU KHOÁ HÀNG PHIẾU THẬT (#39 — R-12-04-36), KHÔNG CẦN SQL SERVER: repository thật trên DbContext có interceptor chặn mọi lệnh, ghi chữ lệnh + tham số. Đo: <c>SET LOCK_TIMEOUT</c> → câu khoá XLOCK lọc HotelId → trả lại;
/// lỗi 1222 ⇒ quá hạn khoá; gọi ngoài giao dịch ⇒ ném. KHÔNG đo hành vi khoá thật (cần máy chủ).
/// </summary>
public sealed class StockCountRowLockSqlTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Capture _commands = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly ProbeOperationalContext _db;
    private readonly HotelContext _hotel;

    public StockCountRowLockSqlTests()
    {
        _connection.Open();
        _db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_connection).AddInterceptors(_commands).Options);
        _hotel = new HotelContext(new FakeCurrentUserService(11), new FakeAuthorizedUserResolver(), new FakeHotelResolver(new Dictionary<int, int> { [11] = 1 }), NullLogger<HotelContext>.Instance);
        _hotel.PrefetchAsync().GetAwaiter().GetResult();
        _db.Ambient = _hotel;
    }

    public void Dispose()
    {
        _db.Dispose();
        _cache.Dispose();
        _connection.Dispose();
    }

    private IStockCountRowLock Lock() => new StockCountRepository(_db, _cache, _hotel);

    [Fact]
    public async Task KhoaPhieu_DocQuyen_ThamSoIdVaHotelId_TraLockTimeout()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        _commands.OnSelect = _ => Table(5);

        var found = await Lock().LockStockCountAsync(5, TimeSpan.FromSeconds(65));

        Assert.True(found);
        Assert.Equal("SET LOCK_TIMEOUT 65000", _commands.Texts[0]);
        Assert.Equal("SELECT [Id] AS [Value] FROM [dbo].[StockCount] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = @p0 AND [HotelId] = @p1", _commands.Texts[1]);
        Assert.Equal([5, 1], _commands.Parameters[1]);
        Assert.Equal("SET LOCK_TIMEOUT -1", _commands.Texts[2]);
    }

    [Fact]
    public async Task KhongCoHang_False_Loi1222_QuaHanKhoa()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        _commands.OnSelect = _ => Table();
        Assert.False(await Lock().LockStockCountAsync(5, TimeSpan.FromSeconds(65)));

        _commands.OnSelect = _ => throw SqlExceptionFactory.Create(1222);
        await Assert.ThrowsAsync<StockTransferLockTimeoutException>(() => Lock().LockStockCountAsync(5, TimeSpan.FromSeconds(65)));
        Assert.Equal("SET LOCK_TIMEOUT -1", _commands.Texts.Last());
    }

    [Fact]
    public async Task NgoaiGiaoDich_Nem_KhongChayCauNao()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => Lock().LockStockCountAsync(5, TimeSpan.FromSeconds(65)));
        Assert.Empty(_commands.Texts);
    }

    private static DbDataReader Table(params int[] values)
    {
        var table = new DataTable();
        table.Columns.Add("Value", typeof(int));
        foreach (var value in values) table.Rows.Add(value);
        return table.CreateDataReader();
    }

    /// <summary>Chặn mọi lệnh: ghi chữ + tham số rồi trả kết quả giả.</summary>
    private sealed class Capture : DbCommandInterceptor
    {
        public List<string> Texts { get; } = [];

        public List<object?[]> Parameters { get; } = [];

        public Func<string, DbDataReader>? OnSelect { get; set; }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Record(command);
            return new(InterceptionResult<int>.SuppressWithResult(0));
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Record(command);
            return new(InterceptionResult<DbDataReader>.SuppressWithResult(OnSelect!(command.CommandText)));
        }

        private void Record(DbCommand command)
        {
            Texts.Add(command.CommandText.TrimEnd());
            Parameters.Add(command.Parameters.Cast<DbParameter>().Select(p => p.Value is long number ? (object)(int)number : p.Value).ToArray());
        }
    }
}
