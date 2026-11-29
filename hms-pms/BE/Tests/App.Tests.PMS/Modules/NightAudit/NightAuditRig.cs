using System.Globalization;
using App.Api.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Giàn thử EV-18 trên MỘT kết nối SQLite in-memory giữ mở: <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>, có <c>UX_TimeSystem_HotelId</c>). Mỗi <see cref="Request"/> là một request riêng (DbContext + ngữ cảnh khách sạn H1 riêng).
/// Bộ phát + bên nhận lấy từ ĐĂNG KÝ THẬT của <c>AddPmsModule</c> — bỏ đăng ký ở module thì test đỏ. Chỉ giả thứ ngoài tầm (danh bạ đơn vị của lõi, đếm tham chiếu, ánh xạ người dùng).
/// </summary>
public sealed class NightAuditRig : IDisposable
{
    /// <summary>Tạo kết nối + schema.</summary>
    public NightAuditRig()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var db = NewDb();
        db.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Danh bạ đơn vị giả dùng chung mọi request.</summary>
    public FakeDepartmentDirectory Departments { get; } = new();

    /// <summary>Tạo context mới trên kết nối chung.</summary>
    /// <returns>Context.</returns>
    public ProbeOperationalContext NewDb() => new(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);

    /// <summary>Một request của người đang đứng ở đơn vị <paramref name="departmentId"/>; <paramref name="map"/> = «đơn vị → khách sạn» (rỗng ⇒ chưa đơn vị nào có khách sạn).</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="map">Ánh xạ đơn vị → khách sạn.</param>
    /// <returns>Request (nhớ Dispose).</returns>
    public NightAuditRequest Request(int departmentId = 99, Dictionary<int, int>? map = null) => new(this, departmentId, map ?? new Dictionary<int, int>());

    /// <summary>Đếm dòng bằng SQL thô.</summary>
    /// <param name="table">Tên bảng.</param>
    /// <returns>Số dòng.</returns>
    public long Rows(string table)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM \"{table}\"";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Các dòng <c>TimeSystem</c> dạng «HotelId|Date».</summary>
    /// <returns>Danh sách theo HotelId.</returns>
    public List<string> TimeSystemRows()
    {
        using var command = Connection.CreateCommand();
        command.CommandText = "SELECT HotelId, Date FROM \"TimeSystem\" ORDER BY HotelId";
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add($"{reader.GetInt32(0)}|{reader.GetString(1)}");
        return rows;
    }

    /// <summary>Chạy SQL thô không trả dòng.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public void Dispose() => Connection.Dispose();
}
