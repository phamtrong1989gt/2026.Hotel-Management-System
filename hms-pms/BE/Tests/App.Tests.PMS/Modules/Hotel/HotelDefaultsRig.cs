using System.Globalization;
using App.Api.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Giàn thử bên nhận EV-18 nạp BỘ CHUẨN (A-107) trên MỘT kết nối SQLite in-memory giữ mở: <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>, có chỉ mục duy nhất của từng bảng). Mỗi <see cref="Request"/> là một request riêng
/// (DbContext + ngữ cảnh khách sạn H1 + repository THẬT + bộ phát và HAI bên nhận lấy từ đăng ký thật của <c>AddPmsModule</c>). Chỉ giả thứ ngoài tầm: danh bạ đơn vị của lõi, đếm tham chiếu, ánh xạ người dùng.
/// </summary>
public sealed class HotelDefaultsRig : IDisposable
{
    /// <summary>Tạo kết nối + schema.</summary>
    public HotelDefaultsRig()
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

    /// <summary>Một request của người đang đứng ở đơn vị <paramref name="departmentId"/>; <paramref name="map"/> = «đơn vị → khách sạn» (rỗng ⇒ chưa đơn vị nào có khách sạn — khách sạn ĐẦU TIÊN).</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="map">Ánh xạ đơn vị → khách sạn.</param>
    /// <returns>Request (nhớ Dispose).</returns>
    public HotelDefaultsRequest Request(int departmentId = 99, Dictionary<int, int>? map = null) => new(this, departmentId, map ?? new Dictionary<int, int>());

    /// <summary>Đếm dòng bằng SQL thô.</summary>
    /// <param name="sql">Câu SELECT COUNT(*).</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Đếm dòng của một bảng (mọi khách sạn) — tuỳ chọn lọc theo khách sạn.</summary>
    /// <param name="table">Tên bảng.</param>
    /// <param name="hotelId">Khách sạn (null = mọi khách sạn).</param>
    /// <returns>Số dòng.</returns>
    public long Rows(string table, int? hotelId = null)
        => Count($"SELECT COUNT(*) FROM \"{table}\"" + (hotelId is null ? string.Empty : $" WHERE HotelId = {hotelId.Value}"));

    /// <summary>Chạy SQL thô không trả dòng.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Đọc cột đầu của mọi dòng dạng chữ.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Danh sách chữ.</returns>
    public List<string> Column(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? string.Empty);
        return rows;
    }

    /// <summary>Bảng có trong schema thử không.</summary>
    /// <param name="table">Tên bảng.</param>
    /// <returns>Có hay không.</returns>
    public bool TableExists(string table) => Count($"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{table}'") > 0;

    /// <inheritdoc />
    public void Dispose() => Connection.Dispose();
}
