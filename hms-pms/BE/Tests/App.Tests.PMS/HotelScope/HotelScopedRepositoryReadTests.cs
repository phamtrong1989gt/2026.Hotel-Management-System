using App.Modules.PMS.Domain.HotelScope;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// CÔ LẬP ĐỌC giữa hai khách sạn (A-10, A-82 mục 4; SRS §5.2, test M15 số 4): ở khách sạn 1 mọi hàm đọc của <c>HotelScopedRepository</c> chỉ thấy dữ liệu khách sạn 1; hàm THEO ID chạm bản ghi khách sạn 2 ⇒ <see cref="HotelAccessDeniedException"/>;
/// Id không tồn tại ⇒ null / rỗng như thường. Dữ liệu dựng sẵn ở <see cref="HotelScopeRig"/>.
/// </summary>
public sealed class HotelScopedRepositoryReadTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static readonly string[] Hotel1Names = ["H1-A", "H1-B"];

    [Fact]
    public async Task GetAll_ChiThayKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await s.Repo.GetAllAsync(x => x.Amount >= 0)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
    }

    [Fact]
    public async Task DieuKienCuaNguoiDung_KhongMoRongRaKhachSan2()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.GetAllAsync(x => x.HotelId == 2)).Should().BeEmpty("điều kiện người dùng chỉ THU HẸP, không thể mở sang khách sạn khác");
        (await s.Repo.GetAllAsync(x => x.HotelId == 2 || x.HotelId == 1)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
    }

    [Fact]
    public async Task FirstOrDefault_GetSingle_ChiTrongKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.FirstOrDefaultAsync(x => x.Name == "H1-A"))!.HotelId.Should().Be(1);
        (await s.Repo.FirstOrDefaultAsync(x => x.Name == "H2-A")).Should().BeNull();
        (await s.Repo.GetSingleAsync(true, x => x.Name == "H1-B"))!.HotelId.Should().Be(1);
        (await s.Repo.GetSingleAsync(true, x => x.Name == "H2-B")).Should().BeNull();
    }

    [Fact]
    public async Task GetSingle_IgnoreQueryFilter_KhongPhaiDuongVong()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.GetSingleAsync(true, ignoreQueryFilter: true, x => x.Name == "H2-A")).Should().BeNull("điều kiện khách sạn là Where, không phải bộ lọc toàn cục nên IgnoreQueryFilters không gỡ được");
        (await s.Repo.GetSingleAsync(false, ignoreQueryFilter: true, x => x.Name == "H1-A"))!.HotelId.Should().Be(1);
    }

    [Fact]
    public async Task GoiQuaGiaoDienLopNen_GetSingleVaAdd_VanCoPhamVi()
    {
        // GetSingleAsync ×2 và Add của lớp nền KHÔNG virtual: phải đi vào bản che (new) khi gọi qua giao diện.
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        IEntityBaseRepository<TestHotelEntity> viaInterface = s.Repo;
        (await viaInterface.GetSingleAsync(true, x => x.Name == "H2-A")).Should().BeNull();
        (await viaInterface.GetSingleAsync(true, true, x => x.Name == "H2-A")).Should().BeNull();

        var added = viaInterface.Add(new TestHotelEntity { HotelId = 2, Name = "qua-giao-dien" });
        added.HotelId.Should().Be(1, "Add qua giao diện cũng phải lấy HotelId từ ngữ cảnh");
    }

    [Fact]
    public async Task Search_MoiBienThe_ChiThayKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.SearchAsync()).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await s.Repo.SearchAsync(asNoTracking: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await s.Repo.SearchAsync<string>(select: x => x.Name)).Should().BeEquivalentTo(Hotel1Names);
        (await s.Repo.SearchTopAsync(10)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await s.Repo.SearchTopAsync(1, orderBy: q => q.OrderByDescending(x => x.Id))).Single().Name.Should().Be("H1-B");
    }

    [Fact]
    public async Task SearchPaged_TongSoVaTrang_ChiTinhKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var page = await s.Repo.SearchPagedAsync(1, 10);
        page.Data.Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        page.Total.Should().Be(2, "tổng số bản ghi cũng phải loại khách sạn 2 (không lộ quy mô dữ liệu khách sạn khác)");
    }

    [Fact]
    public async Task SearchPagedByCursor_ChiThayKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var result = await s.Repo.SearchPagedByCursorAsync(10, x => true, q => q.OrderBy(x => x.Id), x => x.Id);
        result.Items.Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
    }

    [Fact]
    public async Task CountSumAny_ChiTinhKhachSan1()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.CountAsync(x => true)).Should().Be(2);
        (await s.Repo.SumAsync(x => true, x => x.Amount)).Should().Be(30m, "10 + 20 của khách sạn 1, không cộng 100 + 200 của khách sạn 2");
        (await s.Repo.AnyAsync(x => x.Name == "H1-A")).Should().BeTrue();
        (await s.Repo.AnyAsync(x => x.Name == "H2-A")).Should().BeFalse();
    }

    [Fact]
    public async Task TruyVanRieng_QuaScopedQuery_ChiTinhKhachSanDangChon()
    {
        (await _rig.Hotel(HotelScopeRig.Dept1).Repo.CountByNamePrefixAsync("H")).Should().Be(2, "chỉ H1-A, H1-B; H2-* của khách sạn 2 không tính");
        (await _rig.Hotel(HotelScopeRig.Dept2).Repo.CountByNamePrefixAsync("H2")).Should().Be(2);
        await FluentActions.Awaiting(() => _rig.Hotel(HotelScopeRig.DeptUnmapped).Repo.CountByNamePrefixAsync("H")).Should().ThrowAsync<HotelContextRequiredException>();
    }

    [Fact]
    public async Task KhachSan2_ThayDungDuLieuCuaMinh()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept2);
        (await s.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["H2-A", "H2-B"]);
        (await s.Repo.CountAsync(x => true)).Should().Be(2);
    }

    [Fact]
    public async Task GetById_CuaMinh_TraVe_CuaKhachSanKhac_TuChoi_KhongTonTai_Null()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0]))!.HotelId.Should().Be(1);

        var act = () => s.Repo.GetByIdAsync(_rig.Hotel2Ids[0]);
        await act.Should().ThrowAsync<HotelAccessDeniedException>("bản ghi TỒN TẠI nhưng thuộc khách sạn 2 — phải bị từ chối chứ không phải null (SRS §5.2, M15 số 4)");

        (await s.Repo.GetByIdAsync(987654)).Should().BeNull("không tồn tại ⇒ null như thường");
    }

    [Fact]
    public async Task Find_CuaMinh_TraVe_CuaKhachSanKhac_TuChoi_VaKhongDeLaiTrongBoTheoDoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.FindAsync(_rig.Hotel1Ids[1]))!.HotelId.Should().Be(1);

        var act = () => s.Repo.FindAsync(_rig.Hotel2Ids[1]);
        await act.Should().ThrowAsync<HotelAccessDeniedException>();
        s.Db.ChangeTracker.Entries<TestHotelEntity>().Should().NotContain(e => e.Entity.HotelId == 2, "bản ghi khách sạn khác đã nạp phải được gỡ khỏi bộ theo dõi");

        (await s.Repo.FindAsync(987654)).Should().BeNull();
    }

    [Fact]
    public async Task Exists_CuaMinh_True_CuaKhachSanKhac_TuChoi_KhongTonTai_False()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.ExistsAsync(_rig.Hotel1Ids[0])).Should().BeTrue();
        (await s.Repo.ExistsAsync(987654)).Should().BeFalse();
        var act = () => s.Repo.ExistsAsync(_rig.Hotel2Ids[0]);
        await act.Should().ThrowAsync<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task GetByIds_CuaMinhVaIdKhongTonTai_TraVe_LanBanGhiKhachSanKhac_TuChoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        (await s.Repo.GetByIdsAsync([.. _rig.Hotel1Ids, 987654])).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names, "Id không tồn tại bị bỏ qua");
        (await s.Repo.GetByIdsAsync([])).Should().BeEmpty();

        var act = () => s.Repo.GetByIdsAsync([_rig.Hotel1Ids[0], _rig.Hotel2Ids[0]]);
        await act.Should().ThrowAsync<HotelAccessDeniedException>("lẫn một Id của khách sạn khác ⇒ từ chối cả lô, không trả một phần");
    }

    [Fact]
    public async Task TuChoi_DuocGhiVaoNguCanh_DeBoLocTra403()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        s.Context.Violation.Should().BeNull();
        await FluentActions.Awaiting(() => s.Repo.GetByIdAsync(_rig.Hotel2Ids[0])).Should().ThrowAsync<HotelAccessDeniedException>();
        s.Context.Violation.Should().BeOfType<HotelAccessDeniedException>("kể cả khi dịch vụ bắt ngoại lệ, bộ lọc vẫn biết để trả 403");
    }
}
