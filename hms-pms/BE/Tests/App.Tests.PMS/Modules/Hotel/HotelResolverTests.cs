using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// <c>IHotelResolver</c> THẬT (PRD Hotel §10, §9.14; README H1) — ngoại lệ ĐƯỢC PHÉP viết test hành vi (rủi ro cao: nằm trên đường đi của MỌI request có <c>RoleCode</c>): đơn vị chưa gán ⇒ <c>null</c> (và được nhớ) · cache trúng · hết hạn sau 5 phút · XOÁ cache (K77 / đổi Code)
/// kể cả khi một lượt đọc đang dở · lỗi hạ tầng ⇒ NÉM và KHÔNG nhớ · dùng context RIÊNG không phải context có phạm vi. SQLite in-memory + đồng hồ giả.
/// </summary>
public sealed class HotelResolverTests : IDisposable
{
    private readonly HotelLookupFixture _db = new();
    private readonly ManualTimeProvider _time = new();
    private readonly HotelResolverCache _cache;
    private readonly HotelResolver _resolver;

    /// <summary>Dựng resolver thật trên context riêng + cache dùng đồng hồ giả.</summary>
    public HotelResolverTests()
    {
        _cache = new HotelResolverCache(_time);
        _resolver = new HotelResolver(_db, _cache);
    }

    /// <inheritdoc />
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task DonViChuaGan_TraNull_VaDuocNho_LanSauKhongChamCsdl()
    {
        (await _resolver.ResolveHotelIdAsync(50)).Should().BeNull("đơn vị chưa gán khách sạn ⇒ mọi entity có phạm vi bị chặn (A-83)");
        (await _resolver.ResolveHotelIdAsync(50)).Should().BeNull();

        _db.Creations.Should().Be(1, "kết quả null cũng được nhớ — lần hai trúng cache");
    }

    [Fact]
    public async Task DonViDaGan_TraIdKhachSan_VaTrungCache()
    {
        var hotelId = _db.AddHotel(departmentId: 21, code: "KS01");

        (await _resolver.ResolveHotelIdAsync(21)).Should().Be(hotelId);
        (await _resolver.ResolveHotelIdAsync(21)).Should().Be(hotelId);
        (await _resolver.ResolveHotelIdAsync(22)).Should().BeNull("đơn vị khác không dùng chung mục cache");

        _db.Creations.Should().Be(2, "đơn vị 21 đọc 1 lần, đơn vị 22 đọc 1 lần");
    }

    [Fact]
    public async Task HetHanSau5Phut_DocLaiCsdl_ThayDoiMoiNhanDuoc()
    {
        var hotelId = _db.AddHotel(21, "KS01");
        (await _resolver.ResolveHotelIdAsync(21)).Should().Be(hotelId);
        _db.MoveHotel(hotelId, 77);   // đổi Code ở bản chạy KHÁC của ứng dụng — bản này chưa biết

        _time.Advance(TimeSpan.FromMinutes(4) + TimeSpan.FromSeconds(59));
        (await _resolver.ResolveHotelIdAsync(21)).Should().Be(hotelId, "chưa đủ 5 phút ⇒ vẫn kết quả cũ (lệch tối đa TTL — chấp nhận, PRD 9.14)");

        _time.Advance(TimeSpan.FromSeconds(2));
        (await _resolver.ResolveHotelIdAsync(21)).Should().BeNull("hết hạn ⇒ đọc lại: đơn vị 21 không còn gắn khách sạn");
        (await _resolver.ResolveHotelIdAsync(77)).Should().Be(hotelId);
    }

    [Fact]
    public async Task XoaCache_K77HoacDoiCode_LanSauDocLaiNgay()
    {
        (await _resolver.ResolveHotelIdAsync(21)).Should().BeNull();   // đang nhớ «chưa gán»
        var hotelId = _db.AddHotel(21, "KS01");                         // K77 vừa ghi khách sạn của đơn vị 21
        (await _resolver.ResolveHotelIdAsync(21)).Should().BeNull("cache còn «chưa gán» cho tới khi bị xoá");

        _cache.Invalidate(21);

        (await _resolver.ResolveHotelIdAsync(21)).Should().Be(hotelId);

        // đổi Code ⇒ xoá cả đơn vị cũ lẫn mới
        _db.MoveHotel(hotelId, 22);
        _cache.Invalidate(21);
        _cache.Invalidate(22);
        (await _resolver.ResolveHotelIdAsync(21)).Should().BeNull();
        (await _resolver.ResolveHotelIdAsync(22)).Should().Be(hotelId);
    }

    [Fact]
    public void XoaCache_GiuaLuc_DocDangDo_KhongGhiKetQuaCuVaoCache()
    {
        // Cửa sổ chạy đua: lượt đọc bắt đầu TRƯỚC khi K77 commit, kết thúc SAU khi cache bị xoá — kết quả «chưa gán» cũ KHÔNG được nằm lại 5 phút.
        var generation = _cache.Generation(21);
        _cache.Invalidate(21);

        _cache.Set(21, null, generation).Should().BeFalse();
        _cache.TryGet(21, out _).Should().BeFalse();
        _cache.Set(21, 5, _cache.Generation(21)).Should().BeTrue("lượt đọc bắt đầu SAU lần xoá thì được nhớ");
        _cache.TryGet(21, out var cached).Should().BeTrue();
        cached.Should().Be(5);
    }

    [Fact]
    public async Task LoiHaTang_Nem_VaKhongDuocNho()
    {
        _db.FailWith = new TimeoutException("CSDL hết thời gian chờ");
        await FluentActions.Awaiting(() => _resolver.ResolveHotelIdAsync(21)).Should().ThrowAsync<TimeoutException>("để H1 đổi thành HOTEL_RESOLVE_FAILED");
        _cache.TryGet(21, out _).Should().BeFalse("lỗi không được nhớ");

        _db.FailWith = null;
        var hotelId = _db.AddHotel(21, "KS01");
        (await _resolver.ResolveHotelIdAsync(21)).Should().Be(hotelId, "hết lỗi thì đọc bình thường");
    }

    [Fact]
    public async Task DonViKhongHopLe_TraNull_KhongChamCsdl()
    {
        (await _resolver.ResolveHotelIdAsync(0)).Should().BeNull();
        (await _resolver.ResolveHotelIdAsync(-3)).Should().BeNull();
        _db.Creations.Should().Be(0);
    }

    [Fact]
    public void DungContextRieng_KhongPhaiContextCoPhamVi_VaKhongCoEntityTheoKhachSan()
    {
        // Ràng buộc của H1: bản thật KHÔNG dùng OperationalContext của request và KHÔNG chạm entity có phạm vi (nếu không: vòng lặp bộ lọc / «second operation»).
        typeof(HotelLookupDbContext).IsAssignableTo(typeof(HotelScopedDbContext)).Should().BeFalse();
        typeof(HotelLookupDbContext).IsAssignableTo(typeof(OperationalContext)).Should().BeFalse();

        using var db = _db.CreateDbContext();
        db.Model.GetEntityTypes().Select(t => t.ClrType).Should().NotContain(t => typeof(IHotelScoped).IsAssignableFrom(t) || typeof(ISharedOrHotelScoped).IsAssignableFrom(t));
        typeof(HotelResolver).GetConstructors().Single().GetParameters().Select(p => p.ParameterType)
            .Should().NotContain(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t), "resolver chỉ nhận nhà máy context riêng, không nhận DbContext của request");
    }
}
