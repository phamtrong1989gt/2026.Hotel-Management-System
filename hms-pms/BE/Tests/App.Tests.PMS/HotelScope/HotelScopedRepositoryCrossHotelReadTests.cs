using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Đọc CHÉO khách sạn TƯỜNG MINH (A-82 mục 6 — sao chép danh mục M02-F15, sao chép / tìm hồ sơ khách M03-F08, D76 / D77): chỉ qua <c>GetAllFromHotelAsync</c>, chỉ đọc (không theo dõi), KHÔNG đổi ngữ cảnh của request
/// — các hàm khác vẫn chỉ thấy khách sạn đang chọn.
/// </summary>
public sealed class HotelScopedRepositoryCrossHotelReadTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DocKhachSanNguon_TraDungDuLieuCuaNo_KhongTheoDoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var rows = await s.Repo.GetAllFromHotelAsync(2);
        rows.Select(x => x.Name).Should().BeEquivalentTo(["H2-A", "H2-B"]);
        rows.Should().OnlyContain(x => x.HotelId == 2);
        s.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty("đường đọc chéo chỉ đọc, không theo dõi thay đổi");
    }

    [Fact]
    public async Task KhongDoiNguCanh_CacHamKhacVanChiThayKhachSanDangChon()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await s.Repo.GetAllFromHotelAsync(2);
        (await s.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["H1-A", "H1-B"]);
        await FluentActions.Awaiting(() => s.Repo.GetByIdAsync(_rig.Hotel2Ids[0])).Should().ThrowAsync<HotelAccessDeniedException>();
        (await s.Context.GetHotelIdAsync()).Should().Be(1);
    }

    [Fact]
    public async Task CoTheLocThemBangDieuKien()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.GetAllFromHotelAsync(2, x => x.Name == "H2-B")).Select(x => x.Name).Should().BeEquivalentTo(["H2-B"]);
        (await s.Repo.GetAllFromHotelAsync(2, x => x.HotelId == 1)).Should().BeEmpty("điều kiện thêm chỉ thu hẹp, không thể kéo dữ liệu khách sạn 1 qua đường này");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task KhachSanNguonKhongHopLe_NemLoi(int sourceHotelId)
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await FluentActions.Awaiting(() => s.Repo.GetAllFromHotelAsync(sourceHotelId)).Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task KhiNguCanhRong_VanChan()
    {
        var s = _rig.Hotel(HotelScopeRig.DeptUnmapped);
        await FluentActions.Awaiting(() => s.Repo.GetAllFromHotelAsync(2)).Should().ThrowAsync<HotelContextRequiredException>();
    }
}
