using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.SqlServer;

/// <summary>
/// CSDL SQL Server TẠM (tên <c>&lt;tiền tố&gt;_&lt;mã&gt;</c>) do chính test tạo và tự xoá — nền chung cho mọi bộ test cần khoá, ràng buộc và T-SQL THẬT (SQLite + khoá giả không đo được; review kiến trúc K1-5 / K2-4, A-238).
/// <para>Bật bằng biến môi trường <c>TEST_PMS_SQLSERVER</c> = chuỗi kết nối tới MÁY CHỦ cục bộ (không kèm tên CSDL), vd <c>Server=(localdb)\ten_instance;Integrated Security=true;TrustServerCertificate=True</c>.
/// Vắng biến ⇒ test BỎ QUA có lý do. Chỉ chấp nhận máy chủ cục bộ vì test tự tạo và tự xoá CSDL. Khuôn: <c>SsoSyncSqlServerDatabase</c> của lõi (lớp đó <c>internal</c> nên không gọi chung được).</para>
/// <para>Lược đồ = tệp cài đặt HIỆN HÀNH của phần mềm (<c>_contracts/_architecture/sql/schema.current.sql</c> — đúng chỉ mục / ràng buộc như CSDL thật) + bảng nhật ký <c>adm.Log</c> sinh từ model EF.</para>
/// </summary>
internal class PmsSqlServerDatabase : IAsyncDisposable
{
    /// <summary>Tên biến môi trường bật test SQL Server của PMS.</summary>
    public const string ServerEnvVar = "TEST_PMS_SQLSERVER";

    private const int CommandTimeoutSeconds = 180;

    private readonly SqlConnectionStringBuilder _server;

    /// <summary>Chỉ giữ tên và máy chủ; CSDL do <see cref="CreateAsync"/> dựng.</summary>
    /// <param name="server">Chuỗi kết nối máy chủ (từ <see cref="ServerOrSkip"/>).</param>
    /// <param name="prefix">Tiền tố tên CSDL tạm.</param>
    protected PmsSqlServerDatabase(SqlConnectionStringBuilder server, string prefix)
    {
        _server = server;
        Name = prefix + "_" + Guid.NewGuid().ToString("N")[..8];
    }

    /// <summary>Tên CSDL tạm.</summary>
    public string Name { get; }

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

    /// <summary>Tạo CSDL tạm chỉ có lược đồ (chưa gieo dòng nào).</summary>
    /// <param name="prefix">Tiền tố tên CSDL.</param>
    /// <param name="readCommittedSnapshot">Bật <c>READ_COMMITTED_SNAPSHOT</c>.</param>
    /// <returns>CSDL vừa tạo; người gọi giải phóng để xoá.</returns>
    public static Task<PmsSqlServerDatabase> CreateAsync(string prefix, bool readCommittedSnapshot)
        => CreateAsync(new PmsSqlServerDatabase(ServerOrSkip(), prefix), readCommittedSnapshot, _ => Task.CompletedTask);

    /// <summary>Tạo CSDL tạm, đặt <c>READ_COMMITTED_SNAPSHOT</c>, dựng lược đồ rồi gieo dữ liệu; lỗi giữa chừng thì xoá luôn CSDL.</summary>
    /// <param name="database">Đối tượng CSDL tạm chưa dựng.</param>
    /// <param name="readCommittedSnapshot">Bật <c>READ_COMMITTED_SNAPSHOT</c>.</param>
    /// <param name="seed">Bước gieo dữ liệu của bộ test.</param>
    /// <returns>Chính <paramref name="database"/>.</returns>
    protected static async Task<T> CreateAsync<T>(T database, bool readCommittedSnapshot, Func<T, Task> seed) where T : PmsSqlServerDatabase
    {
        var server = database._server;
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

            await seed(database);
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

    /// <summary>Đọc một giá trị trên CSDL tạm.</summary>
    /// <param name="sql">Câu lệnh.</param>
    /// <returns>Giá trị ô đầu tiên.</returns>
    public Task<T> ScalarAsync<T>(string sql) => ScalarOnAsync<T>(ConnectionString, sql);

    /// <summary>Chạy một câu lệnh trên CSDL tạm.</summary>
    /// <param name="sql">Câu lệnh.</param>
    /// <param name="parameters">Tham số.</param>
    /// <returns>Số dòng đổi.</returns>
    public Task<int> ExecuteAsync(string sql, params (string Name, object Value)[] parameters) => ExecuteOnAsync(ConnectionString, sql, parameters);

    /// <summary>Một kết nối KHÁC chạy câu khoá rồi giữ giao dịch mở tới khi giải phóng.</summary>
    /// <param name="sql">Câu lệnh lấy khoá.</param>
    /// <param name="parameters">Tham số.</param>
    /// <returns>Giao dịch đang giữ khoá; giải phóng = rollback.</returns>
    public async Task<IAsyncDisposable> HoldAsync(string sql, params (string Name, object Value)[] parameters)
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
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

    /// <summary>Chèn một dòng vào bảng <c>dbo</c>, trả Id vừa cấp.</summary>
    /// <param name="table">Tên bảng.</param>
    /// <param name="values">Cặp cột – giá trị.</param>
    /// <returns>Id của dòng mới.</returns>
    public async Task<int> InsertAsync(string table, params (string Column, object Value)[] values)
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
