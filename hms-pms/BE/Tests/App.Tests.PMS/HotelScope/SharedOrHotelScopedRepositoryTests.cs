using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Dạng <see cref="ISharedOrHotelScoped"/> (MOD-14; A-82 mục 5): <c>HotelId</c> trống = mẫu CHUNG mọi khách sạn đều thấy. Khách sạn đang chọn thấy mẫu chung + mẫu của mình, KHÔNG thấy mẫu khách sạn khác;
/// ghi vào mẫu chung từ ngữ cảnh khách sạn bị CHẶN mặc định (<c>AllowSharedWrites</c> = false), chỉ mở khi lớp con bật.
/// </summary>
public sealed class SharedOrHotelScopedRepositoryTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Doc_ThayMauChungVaMauCuaMinh_KhongThayMauKhachSanKhac()
    {
        var s = _rig.Shared(HotelScopeRig.Dept1);
        (await s.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["Chung", "S-H1"]);
        (await s.Repo.SearchAsync()).Select(x => x.Name).Should().BeEquivalentTo(["Chung", "S-H1"]);
        (await s.Repo.CountAsync(x => true)).Should().Be(2);
        (await s.Repo.AnyAsync(x => x.Name == "S-H2")).Should().BeFalse();

        var s2 = _rig.Shared(HotelScopeRig.Dept2);
        (await s2.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["Chung", "S-H2"]);
    }

    [Fact]
    public async Task TheoId_MauChungVaMauCuaMinh_Duoc_MauKhachSanKhac_TuChoi()
    {
        var s = _rig.Shared(HotelScopeRig.Dept1);
        (await s.Repo.GetByIdAsync(_rig.SharedCommonId))!.HotelId.Should().BeNull();
        (await s.Repo.GetByIdAsync(_rig.SharedHotel1Id))!.HotelId.Should().Be(1);
        (await s.Repo.FindAsync(_rig.SharedCommonId)).Should().NotBeNull();
        (await s.Repo.ExistsAsync(_rig.SharedCommonId)).Should().BeTrue();

        await FluentActions.Awaiting(() => s.Repo.GetByIdAsync(_rig.SharedHotel2Id)).Should().ThrowAsync<HotelAccessDeniedException>();
        await FluentActions.Awaiting(() => s.Repo.FindAsync(_rig.SharedHotel2Id)).Should().ThrowAsync<HotelAccessDeniedException>();
        await FluentActions.Awaiting(() => s.Repo.ExistsAsync(_rig.SharedHotel2Id)).Should().ThrowAsync<HotelAccessDeniedException>();
        await FluentActions.Awaiting(() => s.Repo.GetByIdsAsync([_rig.SharedCommonId, _rig.SharedHotel2Id])).Should().ThrowAsync<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task Add_HotelIdLayTuNguCanh_KhongTaoDuocMauChungTuNguCanhKhachSan()
    {
        var s = _rig.Shared(HotelScopeRig.Dept1);
        await s.Repo.AddAsync(new TestSharedEntity { HotelId = null, Name = "xin-mau-chung" });     // client xin "chung"
        await s.Repo.AddAsync(new TestSharedEntity { HotelId = 2, Name = "xin-khach-san-2" });      // client xin khách sạn 2
        await s.Repo.SaveChangesAsync();

        _rig.RawSharedRows().Where(x => x.Name.StartsWith("xin-")).Should().OnlyContain(x => x.HotelId == 1);
    }

    [Fact]
    public async Task SuaVaXoaMauChung_BiChanMacDinh()
    {
        var s = _rig.Shared(HotelScopeRig.Dept1);
        var common = (await s.Repo.GetByIdAsync(_rig.SharedCommonId, asNoTracking: false))!;
        common.Name = "sua-mau-chung";

        Action update = () => s.Repo.Update(common);
        update.Should().Throw<HotelAccessDeniedException>("mẫu chung không ghi được từ ngữ cảnh khách sạn");
        Action delete = () => s.Repo.Delete(common);
        delete.Should().Throw<HotelAccessDeniedException>();
        (await s.Repo.DeleteWhereAsync(x => x.Name == "Chung")).Should().Be(0, "xoá theo điều kiện cũng không đụng mẫu chung");

        _rig.RawSharedRows().Should().Contain(x => x.Id == _rig.SharedCommonId && x.Name == "Chung");
    }

    [Fact]
    public async Task SuaMauCuaMinh_Duoc_MauKhachSanKhac_TuChoi()
    {
        var s = _rig.Shared(HotelScopeRig.Dept1);
        var own = (await s.Repo.GetByIdAsync(_rig.SharedHotel1Id, asNoTracking: false))!;
        own.Name = "S-H1-moi";
        s.Repo.Update(own);
        await s.Repo.SaveChangesAsync();
        _rig.RawSharedRows().Single(x => x.Id == _rig.SharedHotel1Id).Name.Should().Be("S-H1-moi");

        var forged = new TestSharedEntity { Id = _rig.SharedHotel2Id, HotelId = 1, Name = "cuop" };
        s.Repo.Update(forged);
        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawSharedRows().Single(x => x.Id == _rig.SharedHotel2Id).Name.Should().Be("S-H2");
    }

    [Fact]
    public async Task KhiLopConBatAllowSharedWrites_GhiDuocMauChung_NhungVanKhongGhiMauKhachSanKhac()
    {
        var s = _rig.SharedWritable(HotelScopeRig.Dept1);
        await s.Repo.AddAsync(new TestSharedEntity { HotelId = null, Name = "mau-chung-moi" });
        await s.Repo.AddAsync(new TestSharedEntity { HotelId = 2, Name = "van-ve-khach-san-1" });
        await s.Repo.SaveChangesAsync();
        _rig.RawSharedRows().Single(x => x.Name == "mau-chung-moi").HotelId.Should().BeNull("giữ null = mẫu chung khi được phép");
        _rig.RawSharedRows().Single(x => x.Name == "van-ve-khach-san-1").HotelId.Should().Be(1, "giá trị khác null vẫn lấy từ ngữ cảnh");

        var common = (await s.Repo.GetByIdAsync(_rig.SharedCommonId, asNoTracking: false))!;
        common.Name = "Chung-da-sua";
        s.Repo.Update(common);
        await s.Repo.SaveChangesAsync();
        _rig.RawSharedRows().Single(x => x.Id == _rig.SharedCommonId).Should().Match<TestSharedEntity>(x => x.Name == "Chung-da-sua" && x.HotelId == null);

        s.Repo.Update(new TestSharedEntity { Id = _rig.SharedHotel2Id, HotelId = 1, Name = "cuop" });
        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task DocCheo_ChiTraMauRiengCuaKhachSanNguon()
    {
        var s = _rig.Shared(HotelScopeRig.Dept1);
        (await s.Repo.GetAllFromHotelAsync(2)).Select(x => x.Name).Should().BeEquivalentTo(["S-H2"], "mẫu chung không thuộc khách sạn nguồn");
    }
}
