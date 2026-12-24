using System.Text.RegularExpressions;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.AspNetCore;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// <see cref="PmsReportScopeProvider"/> — khoá <c>HotelId</c> của báo cáo tự tạo: dùng ĐÚNG <see cref="HotelContext"/> THẬT (đơn vị → khách sạn, kèm kiểm tài khoản giữ vai trò), không viết lại quy tắc.
/// Mọi trường hợp không xác định được khách sạn ⇒ từ điển RỖNG (lõi không chạy truy vấn); lỗi hạ tầng ⇒ ném (cũng không chạy).
/// </summary>
public sealed class PmsReportScopeProviderTests
{
    private static readonly Dictionary<int, int> Map = new() { [11] = 1, [22] = 2 };

    private static HotelContext Context(FakeCurrentUserService user, FakeHotelResolver resolver, FakeAuthorizedUserResolver? users = null)
        => new(user, users ?? new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);

    [Fact]
    public async Task Khoa_HotelId_bang_khach_san_cua_don_vi_dang_chon()
    {
        var provider = new PmsReportScopeProvider(Context(new FakeCurrentUserService(11), new FakeHotelResolver(Map)));

        var scope = await provider.GetScopeAsync();

        scope.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, long>("HotelId", 1));
    }

    [Fact]
    public async Task Doi_don_vi_giua_hai_request_thi_khoa_doi_theo()
    {
        var resolver = new FakeHotelResolver(Map);

        var first = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(11), resolver)).GetScopeAsync();
        var second = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(22), resolver)).GetScopeAsync();

        first["HotelId"].Should().Be(1);
        second["HotelId"].Should().Be(2);
    }

    [Fact]
    public async Task Khoa_dung_mau_ma_loi_yeu_cau_va_khop_ten_view()
    {
        var scope = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(11), new FakeHotelResolver(Map))).GetScopeAsync();

        scope.Keys.Should().OnlyContain(key => Regex.IsMatch(key, "^[A-Za-z][A-Za-z0-9_]{0,63}$"), "hợp đồng IReportScopeProvider");
        PmsReportScopeProvider.HotelKey.Should().Be("HotelId");
        ReportScriptFiles.Sql("2026-12-21_report-views.sql").Should().Contain($"SESSION_CONTEXT(N''{PmsReportScopeProvider.HotelKey}'')", "view lọc đúng khoá mà máy chủ ghi vào phiên");
    }

    [Fact]
    public async Task Don_vi_chua_gan_khach_san_thi_rong()
    {
        var scope = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(99), new FakeHotelResolver(Map))).GetScopeAsync();

        scope.Should().BeEmpty("đơn vị chưa ánh xạ khách sạn ⇒ lõi không chạy truy vấn");
    }

    [Fact]
    public async Task Chua_chon_don_vi_thi_rong_va_khong_hoi_resolver()
    {
        var resolver = new FakeHotelResolver(Map);

        var scope = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(0), resolver)).GetScopeAsync();

        scope.Should().BeEmpty();
        resolver.Calls.Should().Be(0);
    }

    [Fact]
    public async Task Tai_khoan_khong_giu_vai_tro_o_don_vi_do_thi_rong()
    {
        var resolver = new FakeHotelResolver(Map);
        var users = new FakeAuthorizedUserResolver();
        users.OnlyHolds((1, "admin", 11));   // chỉ giữ vai trò ở đơn vị 11 (khách sạn 1)

        // header RoleCode do client gửi — đổi sang đơn vị 22 (khách sạn 2) mà tài khoản không giữ vai trò ở đó
        var forged = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(22), resolver, users)).GetScopeAsync();
        var own = await new PmsReportScopeProvider(Context(new FakeCurrentUserService(11), resolver, users)).GetScopeAsync();

        forged.Should().BeEmpty("không lấy được khoá khách sạn khác dù gửi RoleCode giả");
        resolver.Asked.Should().Equal(11);
        own["HotelId"].Should().Be(1);
    }

    [Fact]
    public async Task Resolver_loi_ha_tang_thi_nem_chu_khong_tra_rong_giu_ho()
    {
        var resolver = new FakeHotelResolver(Map) { Hook = _ => throw new TimeoutException("mất kết nối CSDL") };
        var provider = new PmsReportScopeProvider(Context(new FakeCurrentUserService(11), resolver));

        var act = async () => await provider.GetScopeAsync();

        await act.Should().ThrowAsync<HotelResolveFailedException>("fail-closed: lõi không chạy truy vấn khi không biết khách sạn nào");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Id_khong_hop_le_thi_rong(int? hotelId)
    {
        var context = new Mock<IHotelContext>();
        context.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(hotelId));

        var scope = await new PmsReportScopeProvider(context.Object).GetScopeAsync();

        scope.Should().BeEmpty();
    }
}
