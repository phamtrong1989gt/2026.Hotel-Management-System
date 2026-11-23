using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// KIỂM SQL THẬT CỦA SQL SERVER, KHÔNG CẦN CSDL (A-84 vòng ba mục 5): <c>OperationalContext</c> THẬT (<see cref="ProbeOperationalContext"/>) dùng provider <c>UseSqlServer</c> với chuỗi kết nối GIẢ; một interceptor kết nối chặn <c>ConnectionOpening</c>
/// (<c>Suppress</c>) và một interceptor lệnh ghi lại <c>CommandText</c> rồi trả <c>SuppressWithResult</c> một reader giả — nên đo được câu lệnh mà EF sinh cho SQL Server (SQLite có thể dịch khác): (a) <c>SELECT</c> có <c>WHERE … [HotelId] = @…</c>;
/// (b) <c>UPDATE</c> / <c>DELETE</c> có <c>WHERE [Id] = @p AND [HotelId] = @p</c> (concurrency token) và 0 hàng ⇒ <see cref="DbUpdateConcurrencyException"/>; (c) hàng thật ở khách sạn khác ⇒ <see cref="HotelAccessDeniedException"/> và câu thăm dò KHÔNG có điều kiện khách sạn.
/// </summary>
public sealed class HotelScopeSqlServerOfflineTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();
    private readonly FakeSqlServerRig _sql = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<ProbeOperationalContext> RequestAsync(int departmentId)
    {
        var hotel = _rig.NewContext(departmentId);
        await hotel.PrefetchAsync();
        var options = new DbContextOptionsBuilder<OperationalContext>()
            .UseSqlServer("Server=offline.invalid,1433;Database=NoDb;User Id=x;Password=x;Connect Timeout=1;TrustServerCertificate=true")
            .AddInterceptors(_sql.Connection, _sql.Commands)
            .Options;
        return _rig.Own(new ProbeOperationalContext(options) { Ambient = hotel });
    }

    [Fact]
    public async Task Select_CoDieuKienHotelId_TrenSqlServer()
    {
        var db = await RequestAsync(HotelScopeRig.Dept1);

        await db.Set<TestHotelEntity>().ToListAsync();
        await db.Set<TestSharedEntity>().ToListAsync();
        await db.Set<TestSoftDeleteEntity>().ToListAsync();

        var strict = _sql.Commands.Texts.Single(t => t.Contains("FROM [TestHotelEntity]"));
        strict.Should().MatchRegex(@"WHERE .*\[HotelId\] = @");
        _sql.Commands.Parameters(strict).Values.Should().Contain(1, "tham số lấy từ ngữ cảnh khách sạn của request");

        _sql.Commands.Texts.Single(t => t.Contains("FROM [TestSharedEntity]")).Should().MatchRegex(@"\[HotelId\] IS NULL OR .*\[HotelId\] = @", "dạng chung: mẫu chung HOẶC của khách sạn");
        var soft = _sql.Commands.Texts.Single(t => t.Contains("FROM [TestSoftDeleteEntity]"));
        soft.Should().Contain("[IsDeleted]").And.MatchRegex(@"\[HotelId\] = @", "bộ lọc xoá mềm có tên và bộ lọc khách sạn CÙNG nằm trong WHERE");
    }

    [Fact]
    public async Task Update_CoHotelIdTrongWhere_ZeroHang_LaDbUpdateConcurrencyException()
    {
        var db = await RequestAsync(HotelScopeRig.Dept1);
        var entity = db.Attach(new TestHotelEntity { Id = 5, HotelId = 1, Name = "cu", Amount = 1 }).Entity;
        entity.Name = "moi";

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateConcurrencyException>("0 hàng khớp, và hàng thật (thăm dò) không có ⇒ xung đột đồng thời thật, không phải truy cập chéo");

        var update = _sql.Commands.Texts.Single(t => t.Contains("UPDATE [TestHotelEntity]"));
        update.Should().MatchRegex(@"WHERE \[Id\] = @p\d+ AND \[HotelId\] = @p\d+", "HotelId là concurrency token ⇒ nằm trong WHERE của UPDATE");
        update.Should().NotMatchRegex(@"SET .*\[HotelId\] = ", "cột HotelId không bao giờ được ghi lại (bất biến)");
    }

    [Fact]
    public async Task Delete_CoHotelIdTrongWhere_ZeroHang_LaDbUpdateConcurrencyException()
    {
        var db = await RequestAsync(HotelScopeRig.Dept1);
        db.Remove(db.Attach(new TestHotelEntity { Id = 6, HotelId = 1, Name = "x" }).Entity);

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateConcurrencyException>();

        _sql.Commands.Texts.Single(t => t.Contains("DELETE FROM [TestHotelEntity]")).Should().MatchRegex(@"WHERE \[Id\] = @p\d+ AND \[HotelId\] = @p\d+");
    }

    [Fact]
    public async Task HangThatOKhachSanKhac_ThanhTuChoi_VaCauTham_DoKhongCoDieuKienKhachSan()
    {
        _sql.Commands.OnSelect = _ => FakeSqlServerRig.OneIntRow(2);   // câu thăm dò hàng thật trả HotelId = 2
        var db = await RequestAsync(HotelScopeRig.Dept1);
        db.Update(new TestHotelEntity { Id = 7, HotelId = 1, Name = "cuop" });   // giả mạo: Id của hàng khách sạn 2, HotelId = khách sạn của mình

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();

        var probe = _sql.Commands.Texts.Last(t => t.StartsWith("SELECT", StringComparison.Ordinal));
        probe.Should().Contain("[HotelId]").And.NotMatchRegex(@"WHERE .*\[HotelId\] = @", "thăm dò dùng IgnoreQueryFilters để THẤY hàng khách sạn khác");
    }

    // ═══ hạ tầng giả ═════════════════════════════════════════════════════════════

    /// <summary>Bộ đôi interceptor: chặn mở kết nối + ghi / trả lời lệnh.</summary>
    private sealed class FakeSqlServerRig
    {
        public SuppressOpen Connection { get; } = new();

        public CaptureCommands Commands { get; } = new();

        /// <summary>Reader 1 dòng 1 cột int.</summary>
        public static DbDataReader OneIntRow(int value)
        {
            var table = new DataTable();
            table.Columns.Add("c", typeof(int));
            table.Rows.Add(value);
            return table.CreateDataReader();
        }
    }

    private sealed class SuppressOpen : DbConnectionInterceptor
    {
        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
            => InterceptionResult.Suppress();

        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
            => new(InterceptionResult.Suppress());
    }

    private sealed class CaptureCommands : DbCommandInterceptor
    {
        private readonly List<(string Text, Dictionary<string, object?> Parameters)> _commands = [];

        /// <summary>Trả lời cho câu SELECT (mặc định 0 dòng).</summary>
        public Func<string, DbDataReader>? OnSelect { get; set; }

        public IReadOnlyList<string> Texts => _commands.Select(c => c.Text).ToList();

        public Dictionary<string, object?> Parameters(string text) => _commands.First(c => c.Text == text).Parameters;

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            => InterceptionResult<DbDataReader>.SuppressWithResult(Respond(command));

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            => new(InterceptionResult<DbDataReader>.SuppressWithResult(Respond(command)));

        private DbDataReader Respond(DbCommand command)
        {
            var text = command.CommandText;
            var parameters = command.Parameters.Cast<DbParameter>().ToDictionary(p => p.ParameterName, p => p.Value is DBNull ? null : p.Value);
            lock (_commands) _commands.Add((text, parameters));
            if (text.Contains("@@ROWCOUNT", StringComparison.Ordinal)) return FakeSqlServerRig.OneIntRow(0);   // dạng cũ: SELECT @@ROWCOUNT ⇒ 0 hàng bị ảnh hưởng
            if (text.StartsWith("SELECT", StringComparison.Ordinal) && OnSelect is not null) return OnSelect(text);
            return new DataTable().CreateDataReader();   // 0 dòng (UPDATE ... OUTPUT 1 ⇒ không dòng nào ⇒ 0 hàng)
        }
    }
}
