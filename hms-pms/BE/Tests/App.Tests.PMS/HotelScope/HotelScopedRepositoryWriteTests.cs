using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// GHI (A-82 mục 4; SRS §5.2 / D13): <c>HotelId</c> luôn lấy từ ngữ cảnh (giá trị client gửi bị bỏ), bất biến sau khi tạo; sửa / xoá bản ghi khách sạn khác bị từ chối — kể cả thực thể RỜI dựng với Id của khách sạn khác
/// (chặn ở bước lưu). Mọi khẳng định kết quả thật đọc THẲNG CSDL (<see cref="HotelScopeRig.RawHotelRows"/>), không qua repository.
/// </summary>
public sealed class HotelScopedRepositoryWriteTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task AddAsync_LayHotelIdTuNguCanh_BoGiaTriClientGui()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var entity = new TestHotelEntity { HotelId = 2, Name = "client-gui-khach-san-2" };   // client cố gài vào khách sạn 2
        await s.Repo.AddAsync(entity);
        await s.Repo.SaveChangesAsync();

        entity.HotelId.Should().Be(1);
        _rig.RawHotelRows().Single(x => x.Name == "client-gui-khach-san-2").HotelId.Should().Be(1);
    }

    [Fact]
    public async Task AddSync_VaAddRange_CungLayHotelIdTuNguCanh()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept2);
        await s.Context.PrefetchAsync();   // như HotelScopeViolationFilter ở đầu action — hàm đồng bộ chỉ ĐỌC giá trị đã phân giải
        s.Repo.Add(new TestHotelEntity { HotelId = 1, Name = "sync" });
        await s.Repo.AddRangeAsync([new TestHotelEntity { HotelId = 1, Name = "r1" }, new TestHotelEntity { HotelId = 0, Name = "r2" }]);
        await s.Repo.SaveChangesAsync();

        _rig.RawHotelRows().Where(x => x.Name is "sync" or "r1" or "r2").Should().OnlyContain(x => x.HotelId == 2);
    }

    [Fact]
    public async Task Update_BanGhiCuaMinh_Duoc_VaHotelIdKhongBiGhi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var entity = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0], asNoTracking: false))!;
        entity.Name = "H1-A-moi";
        s.Repo.Update(entity);
        await s.Repo.SaveChangesAsync();

        var row = _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel1Ids[0]);
        row.Name.Should().Be("H1-A-moi");
        row.HotelId.Should().Be(1);
    }

    [Fact]
    public async Task Update_DoiHotelId_TuChoi_BanGhiDangTheoDoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var entity = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0], asNoTracking: false))!;
        entity.HotelId = 2;   // thử "chuyển" bản ghi sang khách sạn 2

        var act = () => s.Repo.Update(entity);
        act.Should().Throw<HotelAccessDeniedException>();
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel1Ids[0]).HotelId.Should().Be(1);
    }

    [Fact]
    public async Task Update_ThucTheDungMoiTuMapper_HotelIdBang0_TuChoiKemGoiYDung()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();
        // entity dựng MỚI từ mapper / command (không phải nạp từ repository): HotelId = 0
        var fromMapper = new TestHotelEntity { Id = _rig.Hotel1Ids[0], Name = "dung-tu-mapper" };

        var act = () => s.Repo.Update(fromMapper);
        act.Should().Throw<HotelAccessDeniedException>().WithMessage("*HotelId = 0*nạp bản ghi có phạm vi*Map lên chính nó*");
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel1Ids[0]).Name.Should().Be("H1-A");
    }

    [Fact]
    public async Task Update_BanGhiDangTheoDoiCoHotelIdGocLaKhachSanKhac_DoiSangKhachSanMinh_TuChoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();   // như HotelScopeViolationFilter ở đầu action — hàm đồng bộ chỉ ĐỌC giá trị đã phân giải
        // ai đó gắn (Attach) bản ghi của khách sạn 2 với HotelId gốc = 2 rồi đổi thành 1 để "lách" kiểm tra HotelId hiện tại
        var tracked = s.Db.Attach(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 2, Name = "H2-A" }).Entity;
        tracked.HotelId = 1;

        var act = () => s.Repo.Update(tracked);
        act.Should().Throw<HotelAccessDeniedException>("HotelId hiện tại khớp ngữ cảnh nhưng giá trị gốc đã nạp là của khách sạn 2 — bất biến bị vi phạm");
    }

    [Fact]
    public async Task Update_BanGhiKhachSanKhac_TuChoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        // đường duy nhất lấy được bản ghi khách sạn 2 là đọc chéo tường minh (không theo dõi, rời)
        var foreign = (await s.Repo.GetAllFromHotelAsync(2)).First();
        foreign.Name = "bi-sua";

        var act = () => s.Repo.Update(foreign);
        act.Should().Throw<HotelAccessDeniedException>();
        _rig.RawHotelRows().Single(x => x.Id == foreign.Id).Name.Should().NotBe("bi-sua");
    }

    [Fact]
    public async Task Update_ThucTheRoiGiaIdKhachSan2_ChanOBuocLuu()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();   // như HotelScopeViolationFilter ở đầu action — hàm đồng bộ chỉ ĐỌC giá trị đã phân giải
        // thực thể rời: HotelId = khách sạn 1 (khớp ngữ cảnh) nhưng Id là của khách sạn 2 — đòn "cướp" bản ghi
        var forged = new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop-ban-ghi", Amount = 1 };
        s.Repo.Update(forged);   // đồng bộ không thể kiểm CSDL

        var act = () => s.Repo.SaveChangesAsync();
        await act.Should().ThrowAsync<HotelAccessDeniedException>();
        var row = _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]);
        row.Name.Should().Be("H2-A");
        row.HotelId.Should().Be(2);
    }

    [Fact]
    public async Task Delete_BanGhiCuaMinh_Duoc()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var entity = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[1], asNoTracking: false))!;
        s.Repo.Delete(entity);
        await s.Repo.SaveChangesAsync();

        _rig.RawHotelRows().Should().NotContain(x => x.Id == _rig.Hotel1Ids[1]);
    }

    [Fact]
    public async Task Delete_BanGhiKhachSanKhac_TuChoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var foreign = (await s.Repo.GetAllFromHotelAsync(2)).First();

        var act = () => s.Repo.Delete(foreign);
        act.Should().Throw<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().Contain(x => x.Id == foreign.Id);
    }

    [Fact]
    public async Task Delete_ThucTheRoiGiaIdKhachSan2_ChanOBuocLuu()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();   // như HotelScopeViolationFilter ở đầu action — hàm đồng bộ chỉ ĐỌC giá trị đã phân giải
        var forged = new TestHotelEntity { Id = _rig.Hotel2Ids[1], HotelId = 1, Name = "xoa-ho" };
        s.Repo.Delete(forged);

        var act = () => s.Repo.SaveChangesAsync();
        await act.Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().Contain(x => x.Id == _rig.Hotel2Ids[1], "hàng thật của khách sạn 2 phải còn nguyên");
    }

    [Fact]
    public async Task DeleteWhere_VaDeleteWhereAsync_ChiXoaTrongKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();   // như HotelScopeViolationFilter ở đầu action — hàm đồng bộ chỉ ĐỌC giá trị đã phân giải
        s.Repo.DeleteWhere(x => x.Name == "H1-A" || x.Name == "H2-A");
        await s.Repo.SaveChangesAsync();
        _rig.RawHotelRows().Select(x => x.Name).Should().BeEquivalentTo(["H1-B", "H2-A", "H2-B"], "H2-A cùng khớp điều kiện nhưng thuộc khách sạn 2 nên không bị đụng");

        var s2 = _rig.Hotel(HotelScopeRig.Dept1);
        (await s2.Repo.DeleteWhereAsync(x => true)).Should().Be(1, "chỉ còn H1-B của khách sạn 1");
        _rig.RawHotelRows().Select(x => x.Name).Should().BeEquivalentTo(["H2-A", "H2-B"]);
    }

    [Fact]
    public async Task UpdateWhereAsync_BiChan()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var act = () => s.Repo.UpdateWhereAsync(x => true, set => set.SetProperty(x => x.HotelId, 2));
        await act.Should().ThrowAsync<NotSupportedException>("không kiểm soát được việc đặt lại HotelId bằng ExecuteUpdate");
        _rig.RawHotelRows().Should().OnlyContain(x => (x.Name.StartsWith("H1") && x.HotelId == 1) || (x.Name.StartsWith("H2") && x.HotelId == 2));
    }

    [Fact]
    public async Task LuuMotLo_CoMotBanGhiKhachSanKhac_KhongLuuGiCa()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var own = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0], asNoTracking: false))!;
        own.Name = "hop-le";
        s.Repo.Update(own);
        s.Repo.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop" });

        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Select(x => x.Name).Should().BeEquivalentTo(["H1-A", "H1-B", "H2-A", "H2-B"], "lô bị từ chối nguyên khối");
    }
}
