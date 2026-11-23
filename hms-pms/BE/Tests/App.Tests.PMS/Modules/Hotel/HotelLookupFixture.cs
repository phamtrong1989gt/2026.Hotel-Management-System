using HotelEntity = App.Modules.PMS.Domain.Hotel;
using App.Modules.PMS.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Nhà máy <see cref="HotelLookupDbContext"/> trên SQLite in-memory (MỘT kết nối giữ mở) — đóng vai <c>IDbContextFactory</c> mà host đăng ký bằng SQL Server. Đếm số lần tạo context; <see cref="FailWith"/> giả lỗi hạ tầng (CSDL hết thời gian chờ).
/// Bảng <c>Hotel</c> dựng bằng chính mô hình của context nhỏ; schema <c>dbo</c> được ATTACH để câu đếm thô <c>[dbo].[Bảng]</c> của <see cref="HotelReferenceCounter"/> chạy được (SQLite không có schema thật).
/// </summary>
public sealed class HotelLookupFixture : IDbContextFactory<HotelLookupDbContext>, IDisposable
{
    private int _creations;

    /// <summary>Dựng kết nối + bảng <c>Hotel</c> + schema <c>dbo</c> được attach.</summary>
    public HotelLookupFixture()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Execute("ATTACH DATABASE ':memory:' AS dbo");
        using var db = CreateRaw();
        db.Database.EnsureCreated();
    }

    /// <summary>Kết nối giữ mở.</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Số lần <see cref="CreateDbContext"/> đã chạy (resolver trúng cache thì không tạo thêm).</summary>
    public int Creations => Volatile.Read(ref _creations);

    /// <summary>Khác null ⇒ mọi lần tạo context ném lỗi này (giả lỗi hạ tầng).</summary>
    public Exception? FailWith { get; set; }

    /// <inheritdoc />
    public HotelLookupDbContext CreateDbContext()
    {
        if (FailWith is not null) throw FailWith;
        Interlocked.Increment(ref _creations);
        return CreateRaw();
    }

    /// <inheritdoc />
    public Task<HotelLookupDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());

    /// <summary>Thêm một khách sạn tối thiểu (đơn vị <paramref name="departmentId"/>) bằng context riêng — không đếm vào <see cref="Creations"/>.</summary>
    /// <param name="departmentId">Id đơn vị gắn khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <returns>Id khách sạn.</returns>
    public int AddHotel(int departmentId, string code)
    {
        using var db = CreateRaw();
        var hotel = new HotelEntity { Code = code, Name = "KS " + code, DepartmentMappingId = departmentId, TaxCode = "0312345678", SettingCheckInTime = "14:00", SettingCheckOutTime = "12:00" };
        db.Set<HotelEntity>().Add(hotel);
        db.SaveChanges();
        return hotel.Id;
    }

    /// <summary>Đổi đơn vị của khách sạn (như đổi Code ở K77 / Sửa) bằng SQL thô — không qua resolver.</summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <param name="departmentId">Đơn vị mới.</param>
    public void MoveHotel(int hotelId, int departmentId) => Execute($"UPDATE Hotel SET DepartmentMappingId = {departmentId} WHERE Id = {hotelId}");

    /// <summary>Chạy một câu SQL thô trên kết nối giữ mở (dựng bảng giả của bộ đếm, nạp dòng…).</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private HotelLookupDbContext CreateRaw() => new(new DbContextOptionsBuilder<HotelLookupDbContext>().UseSqlite(Connection).Options);

    /// <inheritdoc />
    public void Dispose() => Connection.Dispose();
}
