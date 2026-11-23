using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// LỚP PHÒNG THỦ THỨ HAI của repository (A-84: giữ cả hai lớp). Mọi test repository khác chạy trên context đã có lớp 1 (<c>HotelScopedDbContext</c>: bộ lọc + concurrency token + kiểm lúc lưu) nên một lỗi ở lớp 2 — bỏ vế phạm vi trong <c>And()</c>,
/// bỏ câu thăm dò CSDL ở bước kiểm trước khi lưu — KHÔNG làm test nào đỏ (review BE vòng bốn: đột biến A và B sống). Ở đây repository chạy trên <see cref="HotelScopeRawDbContext"/> — KHÔNG bộ lọc, KHÔNG token, KHÔNG kiểm lúc lưu — nên CHỈ lớp 2
/// đứng giữa dữ liệu và người gọi: từng hàm đọc (≈ 20 hàm, gồm <c>GetSingle(ignoreQueryFilter)</c> và <c>GetAllFromHotelAsync</c> — cùng dùng <c>And()</c>) chỉ thấy khách sạn của ngữ cảnh; thăm dò CSDL lúc lưu chặn thực thể rời giả mạo; ghi hàng loạt chỉ trong phạm vi GHI.
/// </summary>
public sealed class HotelScopedRepositoryLayerTwoTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static readonly string[] Hotel1Names = ["H1-A", "H1-B"];
    private static readonly string[] Hotel2Names = ["H2-A", "H2-B"];

    // ═══ ĐỌC ═══════════════════════════════════════════════════════════════════

    [Fact]
    public async Task NenKhongCoLop1_ThayCaBonHang_ChungMinhBaiTestDoLopHai()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        (await s.Db.Set<TestHotelEntity>().CountAsync()).Should().Be(4, "context thô KHÔNG có bộ lọc — nếu repository trả đúng 2 hàng thì là nhờ LỚP 2");
        s.Db.Model.FindEntityType(typeof(TestHotelEntity))!.GetDeclaredQueryFilters().Should().BeEmpty();
        s.Db.Model.FindEntityType(typeof(TestHotelEntity))!.FindProperty("HotelId")!.IsConcurrencyToken.Should().BeFalse();
    }

    [Fact]
    public async Task MoiHamDocCuaLopHai_ChiThayKhachSanCuaNguCanh()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        var r = s.Repo;

        (await r.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await r.GetAllAsync(x => x.Amount >= 0)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await r.GetAllAsync(x => x.HotelId == 2)).Should().BeEmpty("điều kiện người dùng chỉ THU HẸP");
        (await r.FirstOrDefaultAsync(x => x.Name == "H2-A")).Should().BeNull();
        (await r.FirstOrDefaultAsync(x => x.Name == "H1-A"))!.HotelId.Should().Be(1);
        (await r.SearchAsync()).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await r.SearchAsync(x => x.HotelId == 2)).Should().BeEmpty();
        (await r.SearchAsync(asNoTracking: true)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await r.SearchAsync(true, x => x.HotelId == 2)).Should().BeEmpty();
        (await r.SearchAsync<string>(select: x => x.Name)).Should().BeEquivalentTo(Hotel1Names);
        (await r.SearchAsync<string>(x => x.HotelId == 2, select: x => x.Name)).Should().BeEmpty();
        (await r.SearchTopAsync(10)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await r.SearchTopAsync(10, x => x.HotelId == 2)).Should().BeEmpty();
        var page = await r.SearchPagedAsync(1, 10);
        page.Data.Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        page.Total.Should().Be(2);
        (await r.SearchPagedAsync(1, 10, x => x.HotelId == 2)).Total.Should().Be(0);
        (await r.SearchPagedByCursorAsync(10, x => true, q => q.OrderBy(x => x.Id), x => x.Id)).Items.Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        (await r.SearchPagedByCursorAsync(10, x => x.HotelId == 2, q => q.OrderBy(x => x.Id), x => x.Id)).Items.Should().BeEmpty();
        (await r.CountAsync(x => true)).Should().Be(2);
        (await r.CountAsync(x => x.HotelId == 2)).Should().Be(0);
        (await r.SumAsync(x => true, x => x.Amount)).Should().Be(30m);
        (await r.SumAsync(x => x.HotelId == 2, x => x.Amount)).Should().Be(0m);
        (await r.AnyAsync(x => x.Name == "H1-A")).Should().BeTrue();
        (await r.AnyAsync(x => x.Name == "H2-A")).Should().BeFalse();
    }

    [Fact]
    public async Task GetSingle_KeCaIgnoreQueryFilter_VaDocCheo_DungChungAnd_ChiDungPhamVi()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        var r = s.Repo;

        (await r.GetSingleAsync(true, x => x.Name == "H1-B"))!.HotelId.Should().Be(1);
        (await r.GetSingleAsync(true, x => x.Name == "H2-B")).Should().BeNull();
        (await r.GetSingleAsync(false, ignoreQueryFilter: true, x => x.Name == "H1-A"))!.HotelId.Should().Be(1);
        (await r.GetSingleAsync(true, ignoreQueryFilter: true, x => x.Name == "H2-A")).Should().BeNull("ignoreQueryFilter không gỡ được điều kiện phạm vi của repository (nằm trong Where)");

        // đọc chéo tường minh: And(điều kiện khách sạn NGUỒN, predicate) — đúng khách sạn nguồn, predicate chỉ thu hẹp
        (await r.GetAllFromHotelAsync(2)).Select(x => x.Name).Should().BeEquivalentTo(Hotel2Names);
        (await r.GetAllFromHotelAsync(2, x => x.Name == "H2-B")).Select(x => x.Name).Should().BeEquivalentTo(["H2-B"]);
        (await r.GetAllFromHotelAsync(2, x => x.HotelId == 1)).Should().BeEmpty("predicate không kéo được dữ liệu khách sạn 1 qua đường đọc chéo của khách sạn 2");
        (await r.GetAllFromHotelAsync(1)).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
    }

    [Fact]
    public async Task HamTheoId_CuaLopHai_CuaMinhDuoc_KhachSanKhacTuChoi_KhongTonTaiNull()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        var r = s.Repo;
        var own = _rig.Hotel1Ids[0];
        var foreign = _rig.Hotel2Ids[0];

        (await r.GetByIdAsync(own))!.HotelId.Should().Be(1);
        await FluentActions.Awaiting(() => r.GetByIdAsync(foreign)).Should().ThrowAsync<HotelAccessDeniedException>("trên context thô, nếu And() mất vế phạm vi thì GetById TRẢ bản ghi khách sạn 2");
        (await r.GetByIdAsync(987654)).Should().BeNull();

        (await r.FindAsync(own))!.HotelId.Should().Be(1);
        await FluentActions.Awaiting(() => r.FindAsync(foreign)).Should().ThrowAsync<HotelAccessDeniedException>();
        s.Db.ChangeTracker.Entries<TestHotelEntity>().Should().NotContain(e => e.Entity.HotelId == 2);
        (await r.FindAsync(987654)).Should().BeNull();

        (await r.ExistsAsync(own)).Should().BeTrue();
        await FluentActions.Awaiting(() => r.ExistsAsync(foreign)).Should().ThrowAsync<HotelAccessDeniedException>();
        (await r.ExistsAsync(987654)).Should().BeFalse();

        (await r.GetByIdsAsync([.. _rig.Hotel1Ids, 987654])).Select(x => x.Name).Should().BeEquivalentTo(Hotel1Names);
        await FluentActions.Awaiting(() => r.GetByIdsAsync([own, foreign])).Should().ThrowAsync<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task DangChung_LopHai_ThayMauChungVaCuaMinh_KhongThayKhachSanKhac()
    {
        var s = _rig.SharedOnRaw(HotelScopeRig.Dept1);
        (await s.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["Chung", "S-H1"]);
        (await s.Repo.CountAsync(x => true)).Should().Be(2);
        (await s.Repo.GetByIdAsync(_rig.SharedCommonId))!.HotelId.Should().BeNull();
        await FluentActions.Awaiting(() => s.Repo.GetByIdAsync(_rig.SharedHotel2Id)).Should().ThrowAsync<HotelAccessDeniedException>();
        (await s.Repo.GetAllFromHotelAsync(2)).Select(x => x.Name).Should().BeEquivalentTo(["S-H2"]);
    }

    // ═══ GHI ═══════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Add_LopHai_LayHotelIdTuNguCanh_BoGiaTriClient()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept2);
        await s.Context.PrefetchAsync();
        s.Repo.Add(new TestHotelEntity { HotelId = 1, Name = "sync" });
        await s.Repo.AddAsync(new TestHotelEntity { HotelId = 1, Name = "async" });
        await s.Repo.AddRangeAsync([new TestHotelEntity { HotelId = 0, Name = "range" }]);
        await s.Repo.SaveChangesAsync();

        _rig.RawHotelRows().Where(x => x.Name is "sync" or "async" or "range").Should().OnlyContain(x => x.HotelId == 2);
    }

    [Fact]
    public async Task ThucTheRoiGiaMaoUpdate_LuuQuaRepository_ThamDoCsdlLopHaiChan_HangNguyenVen()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();
        s.Repo.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop", Amount = 1 });   // khớp ngữ cảnh nhưng Id của khách sạn 2 — đồng bộ không thể kiểm CSDL

        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>(
            "trên context thô KHÔNG có concurrency token — chỉ câu thăm dò CSDL của repository trước khi lưu mới chặn được; bỏ nó thì UPDATE ghi đè hàng khách sạn 2");
        var row = _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]);
        (row.Name, row.HotelId, row.Amount).Should().Be(("H2-A", 2, 100m));
    }

    [Fact]
    public async Task ThucTheRoiGiaMaoDelete_LuuQuaRepository_ThamDoCsdlLopHaiChan_HangConNguyen()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();
        s.Repo.Delete(new TestHotelEntity { Id = _rig.Hotel2Ids[1], HotelId = 1, Name = "xoa-ho" });

        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().Contain(x => x.Id == _rig.Hotel2Ids[1]);
    }

    [Fact]
    public async Task LoLuu_CoMotBanGhiGiaMao_BiTuChoiNguyenKhoi_KhongGhiGiCa()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        var own = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0], asNoTracking: false))!;
        own.Name = "hop-le";
        s.Repo.Update(own);
        s.Repo.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop" });

        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Select(x => x.Name).Should().BeEquivalentTo(["H1-A", "H1-B", "H2-A", "H2-B"]);
    }

    [Fact]
    public async Task UpdateDelete_BanGhiKhachSanKhacLayQuaDocCheo_TuChoiDongBo()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        var foreign = (await s.Repo.GetAllFromHotelAsync(2)).First();

        Action update = () => s.Repo.Update(foreign);
        update.Should().Throw<HotelAccessDeniedException>();
        Action delete = () => s.Repo.Delete(foreign);
        delete.Should().Throw<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task XoaHangLoat_LopHai_ChiTrongPhamViGhi_KhongDungKhachSanKhac()
    {
        var s = _rig.HotelOnRaw(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();

        s.Repo.DeleteWhere(x => x.Name == "H1-A" || x.Name == "H2-A");   // H2-A khớp điều kiện nhưng thuộc khách sạn 2
        await s.Repo.SaveChangesAsync();
        _rig.RawHotelRows().Select(x => x.Name).Should().BeEquivalentTo(["H1-B", "H2-A", "H2-B"]);

        (await s.Repo.DeleteWhereAsync(x => true)).Should().Be(1, "ExecuteDelete không có bộ lọc trung tâm — chỉ còn WriteScope của repository chặn");
        _rig.RawHotelRows().Select(x => x.Name).Should().BeEquivalentTo(["H2-A", "H2-B"]);
    }

    [Fact]
    public async Task DangChung_LopHai_GhiMauChungBiChan_VaMauKhachSanKhacGiaMaoBiThamDoChan()
    {
        var s = _rig.SharedOnRaw(HotelScopeRig.Dept1);
        await s.Context.PrefetchAsync();

        s.Repo.Update(new TestSharedEntity { Id = _rig.SharedHotel2Id, HotelId = 1, Name = "cuop-mau-khach-san-2" });
        await FluentActions.Awaiting(() => s.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawSharedRows().Single(x => x.Id == _rig.SharedHotel2Id).Name.Should().Be("S-H2");

        var s2 = _rig.SharedOnRaw(HotelScopeRig.Dept1);
        await s2.Context.PrefetchAsync();
        s2.Repo.Update(new TestSharedEntity { Id = _rig.SharedCommonId, HotelId = 1, Name = "cuop-mau-chung" });   // hàng thật là mẫu chung (HotelId null)
        await FluentActions.Awaiting(() => s2.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("mẫu chung không thuộc phạm vi GHI mặc định");
        _rig.RawSharedRows().Single(x => x.Id == _rig.SharedCommonId).Name.Should().Be("Chung");

        var writable = _rig.SharedWritableOnRaw(HotelScopeRig.Dept1);
        await writable.Context.PrefetchAsync();
        writable.Repo.Update(new TestSharedEntity { Id = _rig.SharedHotel2Id, HotelId = 1, Name = "van-cuop" });
        await FluentActions.Awaiting(() => writable.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("AllowSharedWrites mở mẫu chung chứ không mở khách sạn khác");
    }

    // ═══ chỉ gỡ ĐÚNG bộ lọc phạm vi (A-84 vòng bốn mục 6) ═══════════════════════════════

    [Fact]
    public async Task DocCheoVaThamDo_ChiGoBoLocPhamVi_BoLocXoaMemVanAp()
    {
        var s = _rig.SoftDelete(HotelScopeRig.Dept1);

        (await s.Repo.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["SD-1"], "khách sạn 1 và chưa xoá mềm");
        (await s.Repo.GetAllFromHotelAsync(2)).Select(x => x.Name).Should().BeEquivalentTo(["SD-2"], "đọc chéo chỉ gỡ bộ lọc phạm vi — hàng xoá mềm «SD-2-xoa» của khách sạn 2 VẪN bị ẩn");

        var liveForeign = (await _rig.NewRawDb().Set<TestSoftDeleteEntity>().IgnoreQueryFilters().ToListAsync()).Single(x => x.Name == "SD-2").Id;
        var deletedForeign = (await _rig.NewRawDb().Set<TestSoftDeleteEntity>().IgnoreQueryFilters().ToListAsync()).Single(x => x.Name == "SD-2-xoa").Id;
        await FluentActions.Awaiting(() => s.Repo.GetByIdAsync(liveForeign)).Should().ThrowAsync<HotelAccessDeniedException>("bản ghi còn sống của khách sạn khác ⇒ 403");
        (await s.Repo.GetByIdAsync(deletedForeign)).Should().BeNull("bản ghi đã xoá mềm của khách sạn khác coi như không tồn tại (thăm dò chỉ gỡ bộ lọc phạm vi, không gỡ xoá mềm)");
    }
}
