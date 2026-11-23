using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Điểm dễ thủng (a) của A-82: <c>isReadOnly: true</c> chuyển sang MỘT thể hiện repository KHÁC (<c>RoutedEntityRepository.ReadOnlyRepositoryAsync</c> → <c>WithRouteAsync</c> dựng bản mới trên context chỉ đọc).
/// Ở đây dựng DI THẬT (<c>AddRoutedRepository</c> + <c>AddHotelScope</c> + <c>IRoleContextProvider</c> khoá theo vai trò, context chỉ đọc là một <c>DbContext</c> KHÁC) và chứng minh bản chỉ đọc cũng bị lọc theo ngữ cảnh khách sạn của request.
/// </summary>
public sealed class HotelScopedRepositoryReadOnlyRouteTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();
    private readonly ServiceProvider _root;

    /// <summary>Dựng DI: fake <c>ICurrentUserService</c> theo scope được đặt qua <see cref="NewScope"/>.</summary>
    public HotelScopedRepositoryReadOnlyRouteTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddScoped<FakeCurrentUserService>(_ => new FakeCurrentUserService(0));
        services.AddScoped<ICurrentUserService>(sp => sp.GetRequiredService<FakeCurrentUserService>());
        services.AddSingleton<IAuthorizedUserResolver>(_rig.Users);
        services.AddSingleton<IHotelResolver>(_rig.Resolver);
        services.AddHotelScope();   // IHotelResolver đã có (AddSingleton ở trên) nên TryAdd không đè
        services.AddKeyedScoped<IRoleContextProvider>(RepositoryRole.Operational, (sp, _) => new TestRoleContextProvider(_rig, sp.GetRequiredService<IHotelContext>()));
        services.AddRoutedRepository<ITestHotelRepository, TestHotelRepository>(RepositoryRole.Operational);
        _root = services.BuildServiceProvider();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _root.Dispose();
        _rig.Dispose();
    }

    private (IServiceScope Scope, ITestHotelRepository Repo, TestRoleContextProvider Provider) NewScope(int departmentId)
    {
        var scope = _root.CreateScope();
        scope.ServiceProvider.GetRequiredService<FakeCurrentUserService>().DepartmentId = departmentId;
        var provider = scope.ServiceProvider.GetRequiredKeyedService<IRoleContextProvider>(RepositoryRole.Operational);
        var repo = scope.ServiceProvider.GetRequiredService<ITestHotelRepository>();
        return (scope, repo, (TestRoleContextProvider)provider);
    }

    private static readonly string[] Hotel1Names = ["H1-A", "H1-B"];

    [Fact]
    public async Task BanChiDoc_CungLocTheoKhachSanCuaRequest()
    {
        var (scope, repo, provider) = NewScope(HotelScopeRig.Dept1);
        using var _ = scope;

        (await repo.GetAllAsync(isReadOnly: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        provider.ReadOnlyRequests.Should().BeGreaterThan(0, "đường chỉ đọc phải thật sự dùng context chỉ đọc (một DbContext khác context mặc định)");
        provider.ReadOnly.Should().NotBeSameAs(provider.Default);

        (await repo.GetAllAsync(x => true, isReadOnly: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await repo.SearchAsync(isReadOnly: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await repo.SearchAsync(true, isReadOnly: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await repo.SearchAsync<string>(select: x => x.Name, isReadOnly: true)).Should().BeEquivalentTo(Hotel1Names);
        (await repo.SearchTopAsync(10, isReadOnly: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await repo.SearchPagedAsync(1, 10, isReadOnly: true)).Total.Should().Be(2);
        (await repo.SearchPagedByCursorAsync(10, x => true, q => q.OrderBy(x => x.Id), x => x.Id, isReadOnly: true)).Items.Should().HaveCount(2);
        (await repo.CountAsync(x => true, isReadOnly: true)).Should().Be(2);
        (await repo.GetSingleAsync(true, x => x.Name == "H2-A", isReadOnly: true)).Should().BeNull();
        (await repo.GetSingleAsync(true, true, x => x.Name == "H2-A", isReadOnly: true)).Should().BeNull();
    }

    [Fact]
    public async Task BanChiDoc_TheoId_BanGhiKhachSanKhac_TuChoi()
    {
        var (scope, repo, _) = NewScope(HotelScopeRig.Dept1);
        using var _ = scope;

        (await repo.GetByIdAsync(_rig.Hotel1Ids[0], isReadOnly: true))!.HotelId.Should().Be(1);
        await FluentActions.Awaiting(() => repo.GetByIdAsync(_rig.Hotel2Ids[0], isReadOnly: true)).Should().ThrowAsync<HotelAccessDeniedException>();
        await FluentActions.Awaiting(() => repo.GetByIdsAsync([_rig.Hotel1Ids[0], _rig.Hotel2Ids[0]], isReadOnly: true)).Should().ThrowAsync<HotelAccessDeniedException>();
        (await repo.GetByIdAsync(987654, isReadOnly: true)).Should().BeNull();
    }

    [Fact]
    public async Task BanChiDoc_NguCanhRong_ChanTruocKhiMoContextChiDoc()
    {
        var (scope, repo, provider) = NewScope(HotelScopeRig.DeptUnmapped);
        using var _ = scope;

        await FluentActions.Awaiting(() => repo.GetAllAsync(isReadOnly: true)).Should().ThrowAsync<HotelContextRequiredException>();
        provider.ReadOnlyRequests.Should().Be(0, "ngữ cảnh rỗng bị chặn trước khi mở kết nối chỉ đọc");
    }

    [Fact]
    public async Task DoiDonViGiuaHaiRequest_BanChiDocLocTheoKhachSanMoi()
    {
        var (scope1, repo1, _) = NewScope(HotelScopeRig.Dept1);
        using (scope1) (await repo1.GetAllAsync(isReadOnly: true)).Should().OnlyContain(x => x.HotelId == 1);

        var (scope2, repo2, _) = NewScope(HotelScopeRig.Dept2);
        using (scope2) (await repo2.GetAllAsync(isReadOnly: true)).Should().OnlyContain(x => x.HotelId == 2);
    }

    [Fact]
    public void DangKyTheoGiaoDienLopNen_CungMotTheHien()
    {
        var (scope, repo, _) = NewScope(HotelScopeRig.Dept1);
        using var _ = scope;
        scope.ServiceProvider.GetRequiredService<PTCore.Persistence.Base.IEntityBaseRepository<TestHotelEntity>>().Should().BeSameAs(repo);
        scope.ServiceProvider.GetRequiredService<IHotelContext>().Should().BeSameAs(scope.ServiceProvider.GetRequiredService<HotelContext>());
    }
}
