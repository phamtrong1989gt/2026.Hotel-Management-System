using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.AspNetCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// <see cref="HotelContext"/> (A-83, thay A-82 mục 1 và 7): khách sạn suy từ <c>DepartmentId</c> của request (header <c>RoleCode</c> «{mã vai trò}-{mã đơn vị}», đọc bằng <see cref="ICurrentUserService"/> thật của lõi)
/// qua <see cref="IHotelResolver"/> giả: đơn vị → khách sạn đúng · chưa ánh xạ ⇒ rỗng · thiếu đơn vị ⇒ rỗng và không hỏi resolver · đổi <c>RoleCode</c> giữa hai request ⇒ khách sạn đổi theo · resolver chỉ được gọi MỘT lần mỗi request.
/// </summary>
public sealed class HotelContextTests
{
    private static readonly Dictionary<int, int> Map = new() { [11] = 1, [22] = 2 };

    private const int UserId = 7;

    /// <summary>Request giả: header <c>RoleCode</c> + claim <c>sid</c> = tài khoản <paramref name="userId"/> (0 = chưa đăng nhập) — đọc bằng <see cref="CurrentUserService"/> THẬT của lõi.</summary>
    private static HttpContext RequestWithRoleCode(string? roleCodeHeader, int userId = UserId)
        => FixedHttpContextAccessor.Request(roleCodeHeader, userId);

    private static CurrentUserService UserWithRoleCode(string? roleCodeHeader, int userId = UserId)
        => new(new FixedHttpContextAccessor { HttpContext = RequestWithRoleCode(roleCodeHeader, userId) });

    /// <summary>Ngữ cảnh khách sạn thật; mặc định bộ kiểm vai trò giả cho tài khoản GIỮ mọi vai trò.</summary>
    private static HotelContext NewContext(ICurrentUserService user, IHotelResolver resolver, IAuthorizedUserResolver? users = null, ILogger<HotelContext>? logger = null)
        => new(user, users ?? new FakeAuthorizedUserResolver(), resolver, logger ?? NullLogger<HotelContext>.Instance);

    [Fact]
    public async Task DonViThanhKhachSan_DungTheoRoleCode()
    {
        var resolver = new FakeHotelResolver(Map);
        (await NewContext(UserWithRoleCode("admin-11"), resolver).GetHotelIdAsync()).Should().Be(1);
        (await NewContext(UserWithRoleCode("le-tan-22"), resolver).GetHotelIdAsync()).Should().Be(2, "mã vai trò có '-' — đơn vị là số cuối");
        resolver.Asked.Should().Equal(11, 22);
    }

    // ═══ A-84 mục 2: TỰ xác nhận tài khoản giữ vai trò (endpoint chỉ [Authorize] không có PermissionFilter) ═══

    [Fact]
    public async Task TaiKhoanKhongGiuVaiTroOLonVi_NguCanhRong_KhongHoiResolver()
    {
        var resolver = new FakeHotelResolver(Map);
        var users = new FakeAuthorizedUserResolver();
        users.OnlyHolds((UserId, "admin", 11));   // tài khoản chỉ giữ vai trò «admin» ở đơn vị 11 (khách sạn 1)

        // client đặt RoleCode sang đơn vị 22 (khách sạn 2) mà tài khoản KHÔNG giữ vai trò ở đó
        var forged = NewContext(UserWithRoleCode("admin-22"), resolver, users);
        (await forged.GetHotelIdAsync()).Should().BeNull("header RoleCode do client gửi — tài khoản không giữ vai trò ở đơn vị 22 thì ngữ cảnh phải RỖNG");
        resolver.Calls.Should().Be(0, "không hỏi resolver khi vai trò không thuộc tài khoản");

        // đổi cả mã vai trò sang vai trò khác ở đơn vị mình có
        (await NewContext(UserWithRoleCode("ke-toan-11"), resolver, users).GetHotelIdAsync()).Should().BeNull("tài khoản không giữ vai trò «ke-toan» ở đơn vị 11");

        // giữ vai trò ⇒ đúng khách sạn
        (await NewContext(UserWithRoleCode("admin-11"), resolver, users).GetHotelIdAsync()).Should().Be(1);
        users.Calls.Should().Be(3);
    }

    [Fact]
    public async Task ChuaDangNhap_NguCanhRong()
    {
        var resolver = new FakeHotelResolver(Map);
        (await NewContext(UserWithRoleCode("admin-11", userId: 0), resolver).GetHotelIdAsync()).Should().BeNull("không có claim sid ⇒ không xác nhận được vai trò");
        resolver.Calls.Should().Be(0);
    }

    [Fact]
    public async Task KiemVaiTroChiMotLanMoiRequest()
    {
        var users = new FakeAuthorizedUserResolver();
        var context = NewContext(UserWithRoleCode("admin-11"), new FakeHotelResolver(Map), users);
        await context.GetHotelIdAsync();
        await context.GetHotelIdAsync();
        context.GetHotelId();
        users.Calls.Should().Be(1, "kết quả được nhớ cả request");
    }

    // ═══ A-84 mục E + vòng bốn mục 3: resolver / bộ kiểm vai trò ném lỗi ⇒ HotelResolveFailedException (400, mã HOTEL_RESOLVE_FAILED), GHI NHẬT KÝ lỗi gốc, không 200 + ServerError ═══

    [Fact]
    public async Task ResolverNemLoi_BocThanhHotelResolveFailed_VaGhiViPham()
    {
        var resolver = new FakeHotelResolver(Map) { Hook = _ => Task.FromException(new InvalidOperationException("mất kết nối CSDL")) };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver);

        var ex = (await FluentActions.Awaiting(() => context.GetHotelIdAsync().AsTask()).Should().ThrowAsync<HotelResolveFailedException>()).Which;
        ex.InnerException.Should().BeOfType<InvalidOperationException>();
        context.Violation.Should().BeSameAs(ex, "bộ lọc đọc Violation để trả 400");
        Action sync = () => context.GetHotelId();
        sync.Should().Throw<HotelResolveFailedException>("chưa phân giải được vì LỖI HẠ TẦNG ⇒ đường đồng bộ báo ĐÚNG nguyên nhân, không nhầm với «chưa gán khách sạn»");
    }

    [Fact]
    public async Task BoKiemVaiTroNemLoi_CungBocThanhHotelResolveFailed()
    {
        var users = new FakeAuthorizedUserResolver { Hook = () => throw new TimeoutException("cache lõi lỗi") };
        var context = NewContext(UserWithRoleCode("admin-11"), new FakeHotelResolver(Map), users);

        await FluentActions.Awaiting(() => context.GetHotelIdAsync().AsTask()).Should().ThrowAsync<HotelResolveFailedException>();
    }

    [Fact]
    public async Task LoiHaTang_DuocGhiNhatKyError_KemLoiGoc_KeCaKhiPrefetchNuotLoi()
    {
        var logger = new ListLogger<HotelContext>();
        var resolver = new FakeHotelResolver(Map) { Hook = _ => Task.FromException(new TimeoutException("bộ tra khách sạn chậm")) };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver, logger: logger);

        await context.PrefetchAsync();   // nuốt (không ném, không ghi Violation) NHƯNG phải để lại dấu vết

        var entry = logger.Entries.Should().ContainSingle().Which;
        entry.Level.Should().Be(LogLevel.Error);
        entry.Exception.Should().BeOfType<TimeoutException>("ghi LỖI GỐC để vận hành thấy nguyên nhân thật");
        entry.Message.Should().NotContain("$", "mẫu nhật ký tĩnh (R70), không nội suy chuỗi").And.NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task HuyKhiTraKhachSan_KhongBocVaKhongGhiViPham()
    {
        using var cts = new CancellationTokenSource();
        var resolver = new FakeHotelResolver(Map) { Hook = _ => { cts.Cancel(); return Task.FromCanceled(cts.Token); } };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver);

        await FluentActions.Awaiting(() => context.GetHotelIdAsync(cts.Token).AsTask()).Should().ThrowAsync<OperationCanceledException>();
        context.Violation.Should().BeNull("huỷ không phải vi phạm phạm vi");
    }

    [Fact]
    public void PermitSharedWrites_ChiChoKieuDaKhai()
    {
        var context = NewContext(UserWithRoleCode("admin-11"), new FakeHotelResolver(Map));
        context.IsSharedWritePermitted(typeof(TestSharedEntity)).Should().BeFalse("mặc định không kiểu nào được ghi mẫu chung");
        context.PermitSharedWrites(typeof(TestSharedEntity));
        context.IsSharedWritePermitted(typeof(TestSharedEntity)).Should().BeTrue();
        context.IsSharedWritePermitted(typeof(TestHotelEntity)).Should().BeFalse();
    }

    [Fact]
    public async Task DonViChuaAnhXa_NguCanhRong()
    {
        var resolver = new FakeHotelResolver(Map);
        (await NewContext(UserWithRoleCode("admin-99"), resolver).GetHotelIdAsync()).Should().BeNull();
        resolver.Asked.Should().Equal(99);
    }

    [Theory]
    [InlineData(null)]          // request không mang header RoleCode (job nền / endpoint công khai)
    [InlineData("admin")]       // thiếu phần đơn vị
    [InlineData("admin-abc")]   // đơn vị không phải số
    [InlineData("admin-0")]     // đơn vị 0
    public async Task ThieuDonVi_NguCanhRong_KhongHoiResolver(string? header)
    {
        var resolver = new FakeHotelResolver(Map);
        var context = NewContext(UserWithRoleCode(header), resolver);
        (await context.GetHotelIdAsync()).Should().BeNull();
        context.GetHotelId().Should().BeNull();
        resolver.Calls.Should().Be(0);
    }

    [Fact]
    public async Task DoiRoleCodeGiuaHaiRequest_KhachSanDoiTheo()
    {
        var resolver = new FakeHotelResolver(Map);
        var accessor = new FixedHttpContextAccessor();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHttpContextAccessor>(accessor);
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IAuthorizedUserResolver>(new FakeAuthorizedUserResolver());
        services.AddSingleton<IHotelResolver>(resolver);
        services.AddHotelScope();
        using var root = services.BuildServiceProvider();

        async Task<int?> Request(string roleCode)
        {
            accessor.HttpContext = RequestWithRoleCode(roleCode);
            using var scope = root.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IHotelContext>().GetHotelIdAsync();
        }

        (await Request("admin-11")).Should().Be(1);
        (await Request("admin-22")).Should().Be(2, "đổi vai trò / đơn vị ở request kế tiếp ⇒ khách sạn đổi theo");
        (await Request("admin-11")).Should().Be(1);
        (await Request("admin-99")).Should().BeNull();
    }

    [Fact]
    public async Task ResolverChiDuocGoiMotLanMoiRequest_KeCaGoiSongSongVaDongBo()
    {
        // Đồng bộ hoá TẤT ĐỊNH: resolver báo «đã vào» rồi chờ tới khi test cho đi — các lời gọi song song chắc chắn xảy ra khi resolver còn đang chạy (không dựa vào thời gian).
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resolver = new FakeHotelResolver(Map) { Hook = async _ => { entered.TrySetResult(); await release.Task; } };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver);

        var calls = Enumerable.Range(0, 8).Select(_ => context.GetHotelIdAsync().AsTask()).ToList();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        release.SetResult();
        var results = await Task.WhenAll(calls).WaitAsync(TimeSpan.FromSeconds(10));
        results.Should().OnlyContain(r => r == 1);
        context.GetHotelId().Should().Be(1);
        (await context.GetHotelIdAsync()).Should().Be(1);
        resolver.Calls.Should().Be(1);
    }

    // ═══ A-84 vòng ba mục 4: phân giải BẤT ĐỒNG BỘ trước; đồng bộ chỉ ĐỌC, không chặn luồng, không chạy resolver ═══

    [Fact]
    public void GoiDongBoKhiChuaPhanGiai_NemLoiRo_KhongChayResolver_VaGhiViPham()
    {
        var resolver = new FakeHotelResolver(Map);
        var context = NewContext(UserWithRoleCode("admin-22"), resolver);

        var act = () => context.GetHotelId();
        act.Should().Throw<HotelContextRequiredException>().WithMessage("*chưa được phân giải*GetHotelIdAsync*");
        resolver.Calls.Should().Be(0, "đường đồng bộ KHÔNG được chạy bộ tra khách sạn (có thể đang dùng chính OperationalContext giữa một lệnh ⇒ second operation / treo)");
        context.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    [Fact]
    public async Task SauPrefetch_DongBoDocGiaTriDaNho_VaResolverChiHoiMotLan()
    {
        var resolver = new FakeHotelResolver(Map);
        var context = NewContext(UserWithRoleCode("admin-22"), resolver);

        await context.PrefetchAsync();
        context.GetHotelId().Should().Be(2);
        context.GetHotelId().Should().Be(2);
        (await context.GetHotelIdAsync()).Should().Be(2);
        resolver.Calls.Should().Be(1);
        context.Violation.Should().BeNull();
    }

    [Fact]
    public async Task Prefetch_ResolverLoi_NuotLoi_KhongGhiViPham_KhongNho_LanDungThatThuLaiVaBaoLoi()
    {
        var failing = true;
        var resolver = new FakeHotelResolver(Map) { Hook = _ => failing ? Task.FromException(new TimeoutException("bộ tra chậm")) : Task.CompletedTask };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver);

        await context.PrefetchAsync();   // không ném
        context.Violation.Should().BeNull("lỗi hạ tầng ở bước tải trước không được làm hỏng action không đụng dữ liệu có phạm vi");

        // dùng thật khi vẫn hỏng: đường đồng bộ báo lỗi rõ (chưa phân giải), đường bất đồng bộ thử lại và báo 400
        Action sync = () => context.GetHotelId();
        sync.Should().Throw<HotelResolveFailedException>("Prefetch đã thất bại vì lỗi hạ tầng ⇒ lần dùng thật báo ĐÚNG nguyên nhân");
        await FluentActions.Awaiting(() => context.GetHotelIdAsync().AsTask()).Should().ThrowAsync<HotelResolveFailedException>();

        failing = false;
        (await context.GetHotelIdAsync()).Should().Be(1, "hết lỗi thì lần dùng thật thử lại và thành công");
    }

    [Fact]
    public async Task Prefetch_HuyThiVanNem()
    {
        using var cts = new CancellationTokenSource();
        var resolver = new FakeHotelResolver(Map) { Hook = _ => { cts.Cancel(); return Task.FromCanceled(cts.Token); } };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver);

        await FluentActions.Awaiting(() => context.PrefetchAsync(cts.Token)).Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Prefetch_ThieuDonViHoacKhongGiuVaiTro_NguCanhRong_KhongLoi()
    {
        var resolver = new FakeHotelResolver(Map);
        var none = NewContext(UserWithRoleCode(null), resolver);
        await none.PrefetchAsync();
        none.GetHotelId().Should().BeNull("đã phân giải và rỗng — khác với «chưa phân giải»");
        resolver.Calls.Should().Be(0);
    }

    [Fact]
    public async Task ResolverLoi_KhongDuocNho_LanSauThuLai()
    {
        var failOnce = true;
        var resolver = new FakeHotelResolver(Map) { Hook = _ => failOnce ? Task.FromException(new InvalidOperationException("mất kết nối")) : Task.CompletedTask };
        var context = NewContext(UserWithRoleCode("admin-11"), resolver);

        await FluentActions.Awaiting(() => context.GetHotelIdAsync().AsTask()).Should().ThrowAsync<HotelResolveFailedException>("lỗi của resolver được bọc thành HotelResolveFailedException (400 HOTEL_RESOLVE_FAILED), không lọt thành 200 + ServerError");
        failOnce = false;
        (await context.GetHotelIdAsync()).Should().Be(1);
        resolver.Calls.Should().Be(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ResolverTraSoKhongHopLe_CoiLaChuaAnhXa(int returned)
    {
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [11] = returned });
        (await NewContext(UserWithRoleCode("admin-11"), resolver).GetHotelIdAsync()).Should().BeNull();
    }

    [Fact]
    public void ViPham_ChiNhoCaiDauTien()
    {
        var context = NewContext(UserWithRoleCode("admin-11"), new FakeHotelResolver(Map));
        var first = new HotelAccessDeniedException("một");
        context.RecordViolation(first);
        context.RecordViolation(new HotelContextRequiredException("hai"));
        context.Violation.Should().BeSameAs(first);
    }

    [Fact]
    public async Task AddHotelScope_DangKyDungVaKhongTrungLap()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICurrentUserService>(new FakeCurrentUserService(11));
        services.AddSingleton<IAuthorizedUserResolver>(new FakeAuthorizedUserResolver());
        services.AddHotelScope();
        services.AddHotelScope();   // gọi hai lần: an toàn
        services.AddMvcCore();
        using var root = services.BuildServiceProvider();

        root.GetRequiredService<IOptions<MvcOptions>>().Value.Filters.OfType<TypeFilterAttribute>()
            .Count(f => f.ImplementationType == typeof(HotelScopeViolationFilter)).Should().Be(1, "bộ lọc toàn cục chỉ thêm một lần");

        using var scope1 = root.CreateScope();
        using var scope2 = root.CreateScope();
        var a = scope1.ServiceProvider.GetRequiredService<IHotelContext>();
        a.Should().BeSameAs(scope1.ServiceProvider.GetRequiredService<HotelContext>(), "IHotelContext và HotelContext là CÙNG một thể hiện trong request");
        a.Should().NotBeSameAs(scope2.ServiceProvider.GetRequiredService<IHotelContext>(), "mỗi request một ngữ cảnh");
        scope1.ServiceProvider.GetRequiredService<IHotelResolver>().Should().BeOfType<NotConfiguredHotelResolver>();
        (await a.GetHotelIdAsync()).Should().BeNull("chưa có module Hotel ⇒ bản mặc định chưa ánh xạ đơn vị nào ⇒ ngữ cảnh rỗng ⇒ repository có phạm vi bị chặn");
    }

    [Fact]
    public void AddHotelScope_KhongDeBanThatCuaModuleHotel_DuDangKyTruocHaySau()
    {
        var before = new ServiceCollection();
        before.AddSingleton<IHotelResolver>(new FakeHotelResolver(Map));
        before.AddHotelScope();
        before.BuildServiceProvider().GetRequiredService<IHotelResolver>().Should().BeOfType<FakeHotelResolver>();

        var after = new ServiceCollection();
        after.AddHotelScope();
        after.AddSingleton<IHotelResolver>(new FakeHotelResolver(Map));
        after.BuildServiceProvider().GetRequiredService<IHotelResolver>().Should().BeOfType<FakeHotelResolver>();
    }
}
