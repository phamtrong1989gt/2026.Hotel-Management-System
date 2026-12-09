using App.Api.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Giàn thử cho module ServiceType (THEO KHÁCH SẠN — H1): SQLite in-memory (MỘT kết nối giữ mở, nhiều «request» dùng chung) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>, có bảng ServiceType / Service / adm.Log) ·
/// resolver giả «đơn vị → khách sạn»: <see cref="Dept1"/> → <see cref="Hotel1"/>, <see cref="Dept2"/> → <see cref="Hotel2"/>. Mỗi <see cref="As"/> dựng MỘT request mới (context, ngữ cảnh khách sạn, dịch vụ, bộ nhập) ở đơn vị chỉ định — hai khách sạn thấy cùng một CSDL.
/// </summary>
public sealed class ServiceTypeRig : IDisposable
{
    /// <summary>Đơn vị của vai trò ánh xạ tới <see cref="Hotel1"/>.</summary>
    public const int Dept1 = 10;

    /// <summary>Đơn vị của vai trò ánh xạ tới <see cref="Hotel2"/>.</summary>
    public const int Dept2 = 20;

    /// <summary>Khách sạn 1.</summary>
    public const int Hotel1 = 1;

    /// <summary>Khách sạn 2.</summary>
    public const int Hotel2 = 2;

    /// <summary>Dựng giàn thử + schema (EF dựng từ mô hình thật của host).</summary>
    public ServiceTypeRig()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var db = NewDb();
        db.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Dựng MỘT request ở đơn vị <paramref name="department"/> (<see cref="Dept1"/> / <see cref="Dept2"/>).</summary>
    /// <param name="department">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request mới (cần <c>Dispose</c>).</returns>
    public ServiceTypeRequest As(int department) => new(this, department);

    /// <summary>Mức cô lập mỗi giao dịch đã xin (dịch vụ + bộ chạy lô, mọi request của giàn thử, theo thứ tự) — test A-140 C3 / lessons #26.</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Việc chạy MỘT lần ở đầu thân giao dịch kế tiếp (bên trong giao dịch, trên context của request) — để «người khác» chèn bản ghi tham chiếu chen vào giữa (A-140 C3). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Việc chạy MỘT lần NGAY TRƯỚC khi mở giao dịch kế tiếp (NGOÀI giao dịch — tự commit, như «người khác» đã lưu xong) — dựng ca «hàng bị sửa / xoá chen giữa lúc nạp và lúc xoá» (A-145, <see cref="App.Tests.PMS.Modules.Service.BeforeTransactionHook"/>). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? BeforeNextTransaction { get; set; }

    /// <summary>Dựng <c>OperationalContext</c> thật trên kết nối giữ mở.</summary>
    /// <returns>Context mới (chưa gắn ngữ cảnh khách sạn).</returns>
    public ProbeOperationalContext NewDb() => new(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);

    /// <summary>Thêm MỘT dịch vụ (bảng <c>Service</c> của module #15 — ở đây chỉ để đếm tham chiếu) bằng SQL thô, không qua mã đang kiểm.</summary>
    /// <param name="hotelId">Khách sạn của dịch vụ.</param>
    /// <param name="serviceTypeId">Loại dịch vụ tham chiếu.</param>
    /// <param name="code">Mã dịch vụ (duy nhất trong khách sạn).</param>
    /// <param name="active">Sử dụng (true) / Ngừng sử dụng (false).</param>
    public void AddService(int hotelId, int serviceTypeId, string code, bool active = true)
        => Execute($"INSERT INTO \"Service\" (HotelId, ServiceTypeId, Code, Name, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({hotelId}, {serviceTypeId}, '{code}', '{code}', 0, 0, 0, 0, 0, 0, 0, 0, 0, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Thêm HÀNG LOẠT loại Doanh thu (Gắn phòng = Có, đang Sử dụng) bằng SQL thô trong MỘT giao dịch — dữ liệu nền cho thử phân trang / xuất nhiều trang: Mã <c>{prefix}001…</c>, Tên <c>Ten {prefix}001…</c>.</summary>
    /// <param name="hotelId">Khách sạn sở hữu.</param>
    /// <param name="count">Số loại cần thêm.</param>
    /// <param name="prefix">Tiền tố Mã (duy nhất trong khách sạn).</param>
    public void AddServiceTypes(int hotelId, int count, string prefix)
    {
        using var transaction = Connection.BeginTransaction();
        for (var i = 1; i <= count; i++)
        {
            var code = prefix + i.ToString("D3", System.Globalization.CultureInfo.InvariantCulture);
            using var command = Connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"INSERT INTO \"ServiceType\" (HotelId, Code, Name, Nature, RequireRoom, PaymentKind, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', 'Ten {code}', 0, 1, NULL, 1, '2026-01-01 00:00:00', 0)";
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    /// <summary>Chạy một câu SQL thô KHÔNG trả dòng (INSERT / UPDATE).</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Đọc các dòng của một câu SQL thô — mỗi dòng là các cột nối bằng <c>|</c> (để khẳng định giá trị đã ghi).</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Các dòng.</returns>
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

    /// <summary>Đếm số dòng của một câu <c>SELECT COUNT(*)</c>.</summary>
    /// <param name="sql">Câu đếm.</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql) => long.Parse(Rows(sql).Single(), System.Globalization.CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public void Dispose() => Connection.Dispose();
}
