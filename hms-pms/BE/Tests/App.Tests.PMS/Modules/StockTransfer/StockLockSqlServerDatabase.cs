using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// CSDL SQL Server TẠM (tên <c>pms_stock_lock_&lt;mã&gt;</c>) do chính test tạo và tự xoá — nền cho bộ test khoá ghi tồn trên máy chủ THẬT (SQLite + khoá giả không đo được hành vi khoá).
/// <para>Bật bằng biến môi trường <c>TEST_PMS_SQLSERVER</c> = chuỗi kết nối tới MÁY CHỦ cục bộ (không kèm tên CSDL), vd <c>Server=(localdb)\ten_instance;Integrated Security=true;TrustServerCertificate=True</c>.
/// Vắng biến ⇒ test BỎ QUA có lý do. Chỉ chấp nhận máy chủ cục bộ vì test tự tạo và tự xoá CSDL. Khuôn: <c>SsoSyncSqlServerDatabase</c> của lõi (lớp đó <c>internal</c> nên không gọi chung được).</para>
/// <para>Lược đồ = tệp cài đặt HIỆN HÀNH của phần mềm (<c>_contracts/_architecture/sql/schema.current.sql</c> — đúng chỉ mục / ràng buộc như CSDL thật) + bảng nhật ký <c>adm.Log</c> sinh từ model EF.</para>
/// </summary>
internal sealed class StockLockSqlServerDatabase : IAsyncDisposable
{
    /// <summary>Tên biến môi trường bật test SQL Server của PMS.</summary>
    public const string ServerEnvVar = "TEST_PMS_SQLSERVER";

    private const int CommandTimeoutSeconds = 180;

    private readonly SqlConnectionStringBuilder _server;

    private StockLockSqlServerDatabase(SqlConnectionStringBuilder server, string name)
    {
        _server = server;
        Name = name;
    }

    /// <summary>Tên CSDL tạm.</summary>
    public string Name { get; }

    /// <summary>Khách sạn đã gieo.</summary>
    public int HotelId { get; private set; }

    /// <summary>Sản phẩm theo dõi kho đã gieo (tồn 24 ở kho chính).</summary>
    public int ProductId { get; private set; }

    /// <summary>Sản phẩm theo dõi kho thứ hai, Id LỚN HƠN <see cref="ProductId"/> (chưa có tồn) — thử thứ tự khoá tăng dần của phiếu nhập hai dòng.</summary>
    public int SecondProductId { get; private set; }

    /// <summary>Kho chính.</summary>
    public int MainId { get; private set; }

    /// <summary>Quầy bar.</summary>
    public int BarId { get; private set; }

    /// <summary>Chuỗi kết nối tới CSDL tạm.</summary>
    public string ConnectionString => new SqlConnectionStringBuilder(_server.ConnectionString) { InitialCatalog = Name, Pooling = true }.ConnectionString;

    /// <summary>Đọc chuỗi kết nối máy chủ từ <see cref="ServerEnvVar"/>; vắng ⇒ bỏ qua test có lý do; không phải máy cục bộ ⇒ ném (cấu hình sai, không bỏ qua âm thầm).</summary>
    /// <returns>Chuỗi kết nối tới <c>master</c>.</returns>
    public static SqlConnectionStringBuilder ServerOrSkip()
    {
        var text = Environment.GetEnvironmentVariable(ServerEnvVar);
        Skip.If(string.IsNullOrWhiteSpace(text), $"{ServerEnvVar} chưa đặt — bỏ qua test khoá ghi tồn trên SQL Server thật (đặt = chuỗi kết nối tới LocalDB / máy chủ cục bộ, không tên CSDL).");
        var builder = new SqlConnectionStringBuilder(text) { InitialCatalog = "master", Pooling = true };
        if (!IsLocalServer(builder.DataSource))
            throw new InvalidOperationException($"{ServerEnvVar} trỏ máy chủ '{builder.DataSource}' — test TỰ TẠO và TỰ XOÁ CSDL nên chỉ chạy trên máy chủ cục bộ.");
        return builder;
    }

    /// <summary>Máy chủ có phải máy cục bộ không (LocalDB, <c>.</c>, <c>(local)</c>, <c>localhost</c>, loopback, tên máy hiện tại; bỏ tiền tố giao thức và phần instance / cổng).</summary>
    /// <param name="dataSource">Giá trị <c>Data Source</c>.</param>
    /// <returns><c>true</c> khi là máy cục bộ.</returns>
    public static bool IsLocalServer(string dataSource)
    {
        var host = dataSource.Trim();
        foreach (var prefix in new[] { "tcp:", "np:", "lpc:" })
            if (host.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) host = host[prefix.Length..];
        var cut = host.IndexOfAny(['\\', ',']);
        if (cut >= 0) host = host[..cut];
        host = host.Trim().ToLowerInvariant();
        return host is "(localdb)" or "." or "(local)" or "localhost" or "127.0.0.1" or "::1" || host == Environment.MachineName.ToLowerInvariant();
    }

    /// <summary>Các lô dựng lược đồ: tệp cài đặt hiện hành (tách theo <c>GO</c>) rồi các lô <c>[adm]</c> của script EF. KHÔNG mở kết nối nào.</summary>
    /// <returns>Danh sách lô theo thứ tự chạy.</returns>
    public static IReadOnlyList<string> SchemaBatches()
    {
        var installScript = File.ReadAllText(Path.Combine(RepoPaths.Contracts, "_architecture", "sql", "schema.current.sql"));
        using var model = new SchemaContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlServer("Server=(local);Database=offline").Options, null);
        var logBatches = Batches(model.Database.GenerateCreateScript()).Where(x => x.Contains("[adm]", StringComparison.Ordinal));
        return Batches(installScript).Concat(logBatches).ToList();
    }

    /// <summary>Tạo CSDL tạm, đặt <c>READ_COMMITTED_SNAPSHOT</c>, dựng lược đồ và gieo một khách sạn có tồn 24 ở kho chính.</summary>
    /// <param name="readCommittedSnapshot">Bật <c>READ_COMMITTED_SNAPSHOT</c>.</param>
    /// <param name="today">Ngày hệ thống của khách sạn.</param>
    /// <param name="departmentId">Đơn vị ánh xạ tới khách sạn.</param>
    /// <returns>CSDL vừa tạo; người gọi giải phóng để xoá.</returns>
    public static async Task<StockLockSqlServerDatabase> CreateAsync(bool readCommittedSnapshot, DateTime today, int departmentId)
    {
        var server = ServerOrSkip();
        var database = new StockLockSqlServerDatabase(server, "pms_stock_lock_" + Guid.NewGuid().ToString("N")[..8]);
        await ExecuteOnAsync(server.ConnectionString, $"CREATE DATABASE [{database.Name}] COLLATE Vietnamese_100_CI_AS;");
        try
        {
            var mode = readCommittedSnapshot ? "ON" : "OFF";
            await ExecuteOnAsync(server.ConnectionString, $"ALTER DATABASE [{database.Name}] SET READ_COMMITTED_SNAPSHOT {mode} WITH ROLLBACK IMMEDIATE;");
            await using (var connection = new SqlConnection(database.ConnectionString))
            {
                await connection.OpenAsync();   // MỘT kết nối cho cả tệp: SET và giao dịch của tệp trải qua nhiều lô
                foreach (var batch in SchemaBatches())
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText = batch;
                    command.CommandTimeout = CommandTimeoutSeconds;
                    await command.ExecuteNonQueryAsync();
                }
            }

            await database.SeedAsync(today, departmentId);
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }

        return database;
    }

    /// <summary>DbContext MỚI (kết nối riêng) cấu hình như ứng dụng: <c>UseSqlServer(chuỗi)</c>, không chiến lược thử lại; ngữ cảnh khách sạn đưa vào thay cho HttpContext.</summary>
    /// <param name="hotel">Ngữ cảnh khách sạn của «request».</param>
    /// <returns>Context.</returns>
    public OperationalContext NewContext(IHotelContext hotel)
        => new SchemaContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlServer(ConnectionString).Options, hotel);

    /// <summary>Đặt <c>Hotel.GateRunTimeoutSeconds</c> (thời hạn chờ khoá = giá trị này + 5 giây).</summary>
    /// <param name="seconds">Số giây.</param>
    /// <returns>Số dòng đổi.</returns>
    public Task<int> SetGateTimeoutAsync(int seconds)
        => ExecuteOnAsync(ConnectionString, "UPDATE dbo.Hotel SET GateRunTimeoutSeconds = @seconds WHERE Id = @id", ("@seconds", seconds), ("@id", HotelId));

    /// <summary>Đọc một giá trị trên CSDL tạm.</summary>
    /// <param name="sql">Câu lệnh.</param>
    /// <returns>Giá trị ô đầu tiên.</returns>
    public Task<T> ScalarAsync<T>(string sql) => ScalarOnAsync<T>(ConnectionString, sql);

    /// <summary>Một kết nối KHÁC giữ khoá độc quyền hàng sản phẩm (cùng gợi ý khoá với ứng dụng) tới khi giải phóng.</summary>
    /// <returns>Giao dịch đang giữ khoá; giải phóng = rollback.</returns>
    public async Task<IAsyncDisposable> HoldProductLockAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT [Id] FROM [dbo].[Product] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = @id AND [HotelId] = @hotel";
        command.Parameters.AddWithValue("@id", ProductId);
        command.Parameters.AddWithValue("@hotel", HotelId);
        await command.ExecuteScalarAsync();
        return new HeldLock(connection, transaction);
    }

    /// <summary>Chờ tới khi có đủ <paramref name="count"/> phiên đang đợi khoá trong CSDL tạm (đọc <c>sys.dm_tran_locks</c> — cần quyền VIEW SERVER STATE).</summary>
    /// <param name="count">Số phiên.</param>
    /// <returns>Tác vụ xong khi đủ; quá 30 giây thì ném.</returns>
    public async Task WaitForLockWaitersAsync(int count)
    {
        var sql = $"SELECT COUNT(DISTINCT request_session_id) FROM sys.dm_tran_locks WHERE resource_database_id = DB_ID(N'{Name}') AND request_status <> N'GRANT'";
        var watch = Stopwatch.StartNew();
        while (await ScalarOnAsync<int>(_server.ConnectionString, sql) < count)
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(30))
                throw new TimeoutException($"Sau 30 giây chưa đủ {count} phiên đợi khoá (lệnh đã trả sớm, hoặc tài khoản thiếu VIEW SERVER STATE).");
            await Task.Delay(50);
        }
    }

    /// <summary>Xoá CSDL tạm: xả bể, đưa về một người dùng (ngắt kết nối còn sót) rồi xoá.</summary>
    /// <returns>Tác vụ xong khi đã xoá.</returns>
    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();
        await ExecuteOnAsync(_server.ConnectionString, $"IF DB_ID(N'{Name}') IS NOT NULL BEGIN ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Name}]; END");
        SqlConnection.ClearAllPools();
    }

    private static IEnumerable<string> Batches(string script)
        => Regex.Split(script, @"^[ \t]*GO[ \t]*\r?$", RegexOptions.Multiline).Where(x => !string.IsNullOrWhiteSpace(x));

    private async Task SeedAsync(DateTime today, int departmentId)
    {
        var now = new DateTime(2026, 1, 1);
        HotelId = await InsertAsync("Hotel", ("Code", "KS_THU"), ("DepartmentMappingId", departmentId), ("Name", "Khách sạn thử khoá"), ("TaxCode", "0"),
            ("SettingCheckInTime", "14:00"), ("SettingCheckOutTime", "12:00"), ("CreatedDate", now), ("CreatedUser", 0));
        var unit = await InsertAsync("Unit", ("HotelId", HotelId), ("Code", "CHAI"), ("Name", "chai"), ("CreatedDate", now), ("CreatedUser", 0));
        ProductId = await InsertAsync("Product", ("HotelId", HotelId), ("Code", "BIA333"), ("Name", "Bia 333 lon"), ("UnitId", unit), ("Price", 0m), ("ImportPrice", 0m),
            ("UseWarehouse", true), ("CreatedDate", now), ("CreatedUser", 0));
        SecondProductId = await InsertAsync("Product", ("HotelId", HotelId), ("Code", "LAC01"), ("Name", "Lạc rang"), ("UnitId", unit), ("Price", 0m), ("ImportPrice", 0m),
            ("UseWarehouse", true), ("CreatedDate", now), ("CreatedUser", 0));
        MainId = await InsertAsync("Warehouse", ("HotelId", HotelId), ("Code", "KHO_CHINH"), ("Name", "Kho chính"), ("CreatedDate", now), ("CreatedUser", 0));
        BarId = await InsertAsync("Warehouse", ("HotelId", HotelId), ("Code", "BAR"), ("Name", "Quầy bar"), ("CreatedDate", now), ("CreatedUser", 0));
        await InsertAsync("TimeSystem", ("HotelId", HotelId), ("Date", today));
        await InsertAsync("StockMovement", ("HotelId", HotelId), ("ProductId", ProductId), ("WarehouseId", MainId), ("Type", 0), ("Quantity", 24m), ("Date", today),
            ("CreatedDate", now), ("CreatedUser", 0));
    }

    private async Task<int> InsertAsync(string table, params (string Column, object Value)[] values)
    {
        var columns = string.Join(", ", values.Select(x => $"[{x.Column}]"));
        var names = string.Join(", ", values.Select(x => "@" + x.Column));
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"INSERT INTO [dbo].[{table}] ({columns}) VALUES ({names}); SELECT CAST(SCOPE_IDENTITY() AS int);";
        foreach (var (column, value) in values)
            command.Parameters.AddWithValue("@" + column, value);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private static async Task<int> ExecuteOnAsync(string connectionString, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = CommandTimeoutSeconds;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        return await command.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarOnAsync<T>(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = CommandTimeoutSeconds;
        return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T), CultureInfo.InvariantCulture);
    }

    /// <summary>Context của ứng dụng, chỉ thay nguồn ngữ cảnh khách sạn (test không có HttpContext).</summary>
    private sealed class SchemaContext(DbContextOptions<OperationalContext> options, IHotelContext? hotel) : OperationalContext(options)
    {
        /// <inheritdoc />
        protected override IHotelContext? ResolveHotelContext() => hotel;
    }

    private sealed class HeldLock(SqlConnection connection, SqlTransaction transaction) : IAsyncDisposable
    {
        private bool _released;

        /// <summary>Rollback và đóng kết nối (gọi lại nhiều lần vô hại).</summary>
        /// <returns>Tác vụ xong khi đã nhả.</returns>
        public async ValueTask DisposeAsync()
        {
            if (_released) return;
            _released = true;
            await transaction.RollbackAsync();
            await transaction.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
