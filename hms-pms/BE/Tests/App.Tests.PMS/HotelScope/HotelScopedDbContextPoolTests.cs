using App.Modules.PMS.Application.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.AspNetCore;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Câu hỏi của review: bộ lọc <c>HasQueryFilter</c> có bị cache sai giữa hai request khác khách sạn khi context dùng POOL không? <c>OperationalContext</c> được đăng ký bằng <c>AddDbContextPool</c> (<c>AddRoleDbContext</c> của lõi). Ở đây dựng DI thật:
/// <c>AddDbContextPool</c> + <c>AddHotelScope</c> + <c>IHttpContextAccessor</c> + <c>CurrentUserService</c> THẬT của lõi (header <c>RoleCode</c> + claim <c>sid</c>) — khách sạn lấy qua <c>IHttpContextAccessor</c> → <c>RequestServices</c> → <c>IHotelContext</c> (không có tham số constructor nào ngoài options).
/// Các request nối tiếp dùng CÙNG MỘT instance context lấy lại từ pool, khác khách sạn, và mỗi request phải thấy đúng dữ liệu của mình.
/// </summary>
public sealed class HotelScopedDbContextPoolTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();
    private readonly FixedHttpContextAccessor _accessor = new();
    private readonly ServiceProvider _root;

    /// <summary>Dựng DI như host: pool + ngữ cảnh khách sạn + người dùng hiện tại thật.</summary>
    public HotelScopedDbContextPoolTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHttpContextAccessor>(_accessor);
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IAuthorizedUserResolver>(_rig.Users);
        services.AddSingleton<IHotelResolver>(_rig.Resolver);
        services.AddHotelScope();
        services.AddDbContextPool<HotelScopeTestDbContext>(options => options.UseSqlite(_rig.Connection));
        _root = services.BuildServiceProvider();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _root.Dispose();
        _rig.Dispose();
    }

    /// <summary>Một «request»: scope mới + header RoleCode / tài khoản; trả instance context (lấy từ pool) và dữ liệu thấy được.</summary>
    private async Task<(HotelScopeTestDbContext Db, List<string> Hotel, List<string> Shared)> Request(string roleCode, int userId = 7)
    {
        using var scope = _root.CreateScope();
        _accessor.HttpContext = FixedHttpContextAccessor.Request(roleCode, userId, scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<IHotelContext>().PrefetchAsync();   // việc HotelScopeViolationFilter làm ở đầu action
        var db = scope.ServiceProvider.GetRequiredService<HotelScopeTestDbContext>();
        var hotel = await db.Set<TestHotelEntity>().OrderBy(x => x.Id).Select(x => x.Name).ToListAsync();
        var shared = await db.Set<TestSharedEntity>().OrderBy(x => x.Id).Select(x => x.Name).ToListAsync();
        return (db, hotel, shared);
    }

    [Fact]
    public async Task HaiRequestNoiTiep_CungInstanceContextTuPool_KhacKhachSan_MoiRequestThayDungDuLieuCuaMinh()
    {
        var a = await Request("admin-11");
        var b = await Request("admin-22");
        var c = await Request("admin-99");   // đơn vị chưa gán khách sạn
        var d = await Request("admin-11");

        b.Db.Should().BeSameAs(a.Db, "pool trả lại ĐÚNG instance đã dùng ở request trước — nếu không thì test này không chứng minh được gì về cache");
        c.Db.Should().BeSameAs(a.Db);
        d.Db.Should().BeSameAs(a.Db);

        a.Hotel.Should().Equal("H1-A", "H1-B");
        a.Shared.Should().Equal("Chung", "S-H1");
        b.Hotel.Should().Equal("H2-A", "H2-B");
        b.Shared.Should().Equal("Chung", "S-H2");
        c.Hotel.Should().BeEmpty();
        c.Shared.Should().BeEmpty();
        d.Hotel.Should().Equal(["H1-A", "H1-B"], "request cuối quay lại khách sạn 1 — không dính giá trị của request trước");
    }

    [Fact]
    public async Task VaiTroKhongThuocTaiKhoan_RequestThuHaiThayNguCanhRong_DuCungInstancePool()
    {
        _rig.Users.OnlyHolds((7, "admin", 11));   // tài khoản 7 chỉ giữ «admin» ở đơn vị 11

        var legit = await Request("admin-11");
        var forged = await Request("admin-22");   // client đổi RoleCode sang đơn vị của khách sạn 2

        forged.Db.Should().BeSameAs(legit.Db);
        legit.Hotel.Should().Equal("H1-A", "H1-B");
        forged.Hotel.Should().BeEmpty("không giữ vai trò ở đơn vị 22 ⇒ ngữ cảnh rỗng ⇒ bộ lọc trả rỗng");
        forged.Shared.Should().BeEmpty();
    }

    [Fact]
    public async Task GhiTrongRequest_DungKhachSanCuaRequest_VaChanKhachSanKhac()
    {
        using (var scope = _root.CreateScope())
        {
            _accessor.HttpContext = FixedHttpContextAccessor.Request("admin-22", 7, scope.ServiceProvider);
            await scope.ServiceProvider.GetRequiredService<IHotelContext>().PrefetchAsync();   // việc HotelScopeViolationFilter làm ở đầu action
            var db = scope.ServiceProvider.GetRequiredService<HotelScopeTestDbContext>();
            db.Add(new TestHotelEntity { HotelId = 2, Name = "H2-moi" });
            await db.SaveChangesAsync();

            db.Add(new TestHotelEntity { HotelId = 1, Name = "gai-vao-khach-san-1" });
            await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
            scope.ServiceProvider.GetRequiredService<IHotelContext>().Violation.Should().BeOfType<HotelAccessDeniedException>();
        }

        _rig.RawHotelRows().Select(x => x.Name).Should().Contain("H2-moi").And.NotContain("gai-vao-khach-san-1");
    }
}
