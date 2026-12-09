using App.Api.PMS.Persistence;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Dòng hạ tầng <c>HotelScopedDbContext.TranslateAsync</c> «entity có phạm vi KHÔNG có cột <c>Id</c> (khoá tổ hợp) ⇒ bỏ qua, ném lại <c>DbUpdateConcurrencyException</c> GỐC» (Service decisions #21 — đã chốt 2026-12-03 theo mã, A-143).
/// Trước dòng đó, phép đọc <c>Property("Id")</c> ném <c>InvalidOperationException</c> che mất lỗi gốc. Chạy trên <c>OperationalContext</c> THẬT với <see cref="HotelServiceBinding"/> (khoá <c>(HotelId, BindingCode)</c>).
/// </summary>
public sealed class HotelScopedDbContextCompositeKeyTests : IDisposable
{
    private const int Dept1 = 11;
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng schema thật + một dòng gán của khách sạn 1.</summary>
    public HotelScopedDbContextCompositeKeyTests()
    {
        HttpContextStub.EnsureInit();
        _connection.Open();
        using var schema = NewDb(null);
        schema.Database.EnsureCreated();
        schema.Database.ExecuteSqlRaw("INSERT INTO \"HotelServiceBinding\" (HotelId, BindingCode, ServiceId, CreatedDate, CreatedUser) VALUES (1, 'ROOM_DAY', 5, '2026-01-01 00:00:00', 0)");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var item in _owned) item.Dispose();
        _connection.Dispose();
    }

    private ProbeOperationalContext NewDb(HotelContext? hotel)
        => new(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_connection).Options) { Ambient = hotel };

    private async Task<(ProbeOperationalContext Db, HotelContext Hotel)> RequestAsync()
    {
        var hotel = new HotelContext(new FakeCurrentUserService(Dept1), new FakeAuthorizedUserResolver(), new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1 }), NullLogger<HotelContext>.Instance);
        await hotel.PrefetchAsync();
        var db = NewDb(hotel);
        _owned.Add(db);
        return (db, hotel);
    }

    /// <summary>Tiền đề của dòng hạ tầng: <see cref="HotelServiceBinding"/> có phạm vi khách sạn nhưng KHÔNG có thuộc tính <c>Id</c>.</summary>
    [Fact]
    public async Task HotelServiceBinding_CoPhamVi_KhongCoCotId()
    {
        var (db, _) = await RequestAsync();
        var type = db.Model.FindEntityType(typeof(HotelServiceBinding))!;
        type.FindProperty("Id").Should().BeNull();
        type.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal("HotelId", "BindingCode");
    }

    /// <summary>Sửa / xoá một dòng gán vừa bị người khác xoá (cùng khách sạn) ⇒ UPDATE / DELETE chạm 0 hàng ⇒ ném lại ĐÚNG <c>DbUpdateConcurrencyException</c> gốc (module dịch thành «hàng không còn»), không <c>InvalidOperationException</c>, không ghi vi phạm khách sạn.</summary>
    /// <param name="remove">true = xoá dòng; false = sửa dòng.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DongGanBiXoaChen_NemLaiLoiDongThoiGoc_KhongPhaiLoiThieuId(bool remove)
    {
        var (db, hotel) = await RequestAsync();
        var binding = await db.Set<HotelServiceBinding>().SingleAsync(x => x.BindingCode == "ROOM_DAY");
        db.Database.ExecuteSqlRaw("DELETE FROM \"HotelServiceBinding\" WHERE BindingCode = 'ROOM_DAY'");   // người khác xoá (tự commit)
        if (remove) db.Remove(binding);
        else binding.ServiceId = 9;

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowExactlyAsync<DbUpdateConcurrencyException>("mục khoá tổ hợp bị bỏ qua khi dịch ⇒ lỗi gốc được ném lại");
        hotel.Violation.Should().BeNull("hàng không còn ở cùng khách sạn là xung đột đồng thời thật, không phải truy cập chéo khách sạn");
    }
}
