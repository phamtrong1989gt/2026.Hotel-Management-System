using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.AspNetCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// H1b — ràng buộc 4: giấy phép / sổ KHÔNG rò sang request khác. <c>OperationalContext</c> chạy trong POOL (<c>AddDbContextPool</c>): hai request nối tiếp nhận CÙNG MỘT instance context, nên mọi trạng thái đặt trên context sẽ sống sang request sau —
/// vì vậy sổ nằm ở <c>IHotelContext</c> (scoped DI). Dựng DI thật như host (pool + <c>AddHotelScope</c> + <c>CurrentUserService</c> thật); mỗi «request» là một scope mới.
/// </summary>
public sealed class NewHotelWritePoolTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();
    private readonly FixedHttpContextAccessor _accessor = new();
    private readonly ServiceProvider _root;

    /// <summary>Dựng DI như host.</summary>
    public NewHotelWritePoolTests()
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

    private sealed record Req(IServiceScope Scope, HotelScopeTestDbContext Db, IHotelContext Hotel, TestHotelRepository Tax, TestSoftDeleteRepository Warehouse);

    private async Task<Req> BeginRequestAsync(string roleCode)
    {
        var scope = _root.CreateScope();
        _accessor.HttpContext = FixedHttpContextAccessor.Request(roleCode, 7, scope.ServiceProvider);
        var hotel = scope.ServiceProvider.GetRequiredService<IHotelContext>();
        await hotel.PrefetchAsync();
        var db = scope.ServiceProvider.GetRequiredService<HotelScopeTestDbContext>();
        return new(scope, db, hotel, new TestHotelRepository(db, _rig.Cache, hotel), new TestSoftDeleteRepository(db, _rig.Cache, hotel));
    }

    [Fact]
    public async Task RequestSau_CungInstanceContextTuPool_KhongThuaHuongKhachSanMoiLanGiayPhepCuaRequestTruoc()
    {
        // request 1 (đơn vị chưa gán khách sạn): INSERT khách sạn, cấp phép một bản ghi con nhưng KHÔNG lưu — request kết thúc, giao dịch tự huỷ.
        HotelScopeTestDbContext firstDb;
        IHotelContext firstHotel;
        int staleHotelId;
        var staleChild = new TestHotelEntity { Name = "con-request-1" };
        var first = await BeginRequestAsync("admin-99");
        using (first.Scope)
        {
            firstDb = first.Db;
            firstHotel = first.Hotel;
            await using var tx = await first.Db.Database.BeginTransactionAsync();
            var root = new TestHotelRoot { Name = "KS-request-1" };
            first.Db.Add(root);
            await first.Db.SaveChangesAsync();
            staleHotelId = root.Id;
            await first.Tax.AddForNewHotelAsync(root, staleChild);
            first.Hotel.NewHotelWrites.TryGetGrant(staleChild, out _).Should().BeTrue();
        }

        // request 2 (khách sạn 1): cùng instance từ pool
        var second = await BeginRequestAsync("admin-11");
        using (second.Scope)
        {
            second.Db.Should().BeSameAs(firstDb, "pool trả lại ĐÚNG instance — nếu không thì test không chứng minh được gì");
            second.Hotel.Should().NotBeSameAs(firstHotel);
            second.Hotel.NewHotelWrites.Should().NotBeSameAs(firstHotel.NewHotelWrites);
            second.Hotel.NewHotelWrites.WasInsertedIn(staleHotelId, Guid.NewGuid()).Should().BeFalse();
            second.Hotel.NewHotelWrites.TryGetGrant(staleChild, out _).Should().BeFalse("giấy phép của request trước không sang request sau");

            await using var tx = await second.Db.Database.BeginTransactionAsync();
            // (a) xin cấp phép cho khách sạn mà request trước đã INSERT (Id có thể trùng khi SQLite cấp lại) ⇒ sổ request này rỗng
            await FluentActions.Awaiting(() => second.Tax.AddForNewHotelAsync(new TestHotelRoot { Id = staleHotelId }, new TestHotelEntity { Name = "lach-request-2" }))
                .Should().ThrowAsync<HotelAccessDeniedException>();
            // (b) thực thể từng được cấp phép ở request trước, nay đi đường thường với HotelId của khách sạn mới ⇒ chặn
            staleChild.HotelId = staleHotelId;
            staleChild.Id = 0;
            second.Db.Add(staleChild);
            await FluentActions.Awaiting(() => second.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        }

        _rig.RawHotelRows().Should().NotContain(x => x.Name == "con-request-1" || x.Name == "lach-request-2");
    }

    [Fact]
    public async Task HaiK77NoiTiep_CungPool_MoiRequestGhiDungKhachSanMoiCuaMinh_KhongLanSang()
    {
        var ids = new List<int>();
        HotelScopeTestDbContext? sameDb = null;
        foreach (var roleCode in new[] { "admin-99", "admin-11", "admin-99" })   // khách sạn đầu tiên · khách sạn 1 · lại đơn vị chưa gán
        {
            var request = await BeginRequestAsync(roleCode);
            using (request.Scope)
            {
                sameDb ??= request.Db;
                request.Db.Should().BeSameAs(sameDb);
                await using var tx = await request.Db.Database.BeginTransactionAsync();
                var hotel = new TestHotelRoot { Name = $"KS-{roleCode}-{ids.Count}" };
                request.Db.Add(hotel);
                await request.Db.SaveChangesAsync();
                ids.Add(hotel.Id);
                for (var i = 1; i <= 3; i++) await request.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = $"Thue-{hotel.Id}-{i}" });
                await request.Warehouse.AddForNewHotelAsync(hotel, new TestSoftDeleteEntity { Name = $"Kho-{hotel.Id}" });
                await request.Db.SaveChangesAsync();
                await tx.CommitAsync();
                request.Hotel.Violation.Should().BeNull();
            }
        }

        ids.Should().OnlyHaveUniqueItems().And.OnlyContain(id => id > 2);
        foreach (var id in ids)
        {
            _rig.RawHotelRows().Where(x => x.HotelId == id).Select(x => x.Name).Should().Equal($"Thue-{id}-1", $"Thue-{id}-2", $"Thue-{id}-3");
            _rig.RawSoftDeleteRows().Single(x => x.HotelId == id).Name.Should().Be($"Kho-{id}");
        }
    }
}
