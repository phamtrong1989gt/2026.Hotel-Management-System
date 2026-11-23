using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// A-84 vòng ba mục 4 — phân giải khách sạn BẤT ĐỒNG BỘ trước khi EF cần. Kịch bản xấu nhất: resolver THẬT (module Hotel #7) đọc bảng bằng CHÍNH DbContext của request. Nếu getter <c>CurrentHotelId</c> chạy resolver ĐỒNG BỘ bên trong bước
/// EF lấy tham số (giữa một lệnh) thì «second operation» / treo. Nay: <c>HotelScopeViolationFilter</c> gọi <c>PrefetchAsync</c> ở đầu action (tuần tự, an toàn); đường đồng bộ chỉ ĐỌC giá trị đã nhớ — chưa nhớ thì ném lỗi rõ, KHÔNG chạy resolver.
/// </summary>
public sealed class HotelScopeAsyncResolveTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Request mà resolver truy vấn CHÍNH context của nó; <paramref name="db"/> được gắn <c>Ambient</c> = ngữ cảnh khách sạn đó.</summary>
    private (HotelScopedDbContext Db, HotelContext Hotel, DbBackedHotelResolver Resolver) Request(HotelContextKind kind)
    {
        HotelScopedDbContext? db = null;
        var resolver = new DbBackedHotelResolver(() => db!);
        var hotel = new HotelContext(new FakeCurrentUserService(HotelScopeRig.Dept1), _rig.Users, resolver, NullLogger<HotelContext>.Instance);
        db = _rig.NewScopedDb(kind, hotel);
        return (db, hotel, resolver);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ResolverTruyVanCungContext_CoPrefetch_KhongSecondOperation_KhongTreo(HotelContextKind kind)
    {
        var (db, hotel, resolver) = Request(kind);

        await hotel.PrefetchAsync().WaitAsync(TimeSpan.FromSeconds(10));   // resolver chạy MỘT mình trên context, tuần tự
        var names = await db.Set<TestHotelEntity>().OrderBy(x => x.Id).Select(x => x.Name).ToListAsync().WaitAsync(TimeSpan.FromSeconds(10));

        names.Should().Equal("H1-A", "H1-B");
        resolver.Calls.Should().Be(1);
        hotel.Violation.Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhongPrefetch_TruyVanDauTien_NemLoiRo_KhongChayResolverGiuaBuocLayThamSo(HotelContextKind kind)
    {
        var (db, hotel, resolver) = Request(kind);

        var act = () => db.Set<TestHotelEntity>().ToListAsync().WaitAsync(TimeSpan.FromSeconds(10));
        await act.Should().ThrowAsync<HotelContextRequiredException>("chưa phân giải ⇒ fail-closed với lỗi rõ ràng, KHÔNG phải InvalidOperationException «second operation» hay treo");
        resolver.Calls.Should().Be(0, "đường đồng bộ không được chạy resolver");
        hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task QuaRepository_DuongBatDongBoTuPhanGiai_KhongCanPrefetch(HotelContextKind kind)
    {
        var (db, hotel, resolver) = Request(kind);
        var repository = new TestHotelRepository(db, _rig.Cache, hotel);

        var all = await repository.GetAllAsync().WaitAsync(TimeSpan.FromSeconds(10));   // RequireHotelIdAsync chạy resolver tuần tự TRƯỚC khi mở truy vấn chính

        all.Select(x => x.Name).Should().BeEquivalentTo(["H1-A", "H1-B"]);
        resolver.Calls.Should().Be(1);
    }

    [Fact]
    public void HamDongBoCuaRepository_ChuaPhanGiai_NemLoiRo()
    {
        var (db, hotel, resolver) = Request(HotelContextKind.Test);
        var repository = new TestHotelRepository(db, _rig.Cache, hotel);

        var act = () => repository.Add(new TestHotelEntity { Name = "x" });
        act.Should().Throw<HotelContextRequiredException>().WithMessage("*chưa được phân giải*");
        resolver.Calls.Should().Be(0);
    }
}
