using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Từng LỚP phòng thủ của đường ghi hẹp (H1b) được chứng minh ĐỘC LẬP — bài học của review H1: khi chạy qua cả hai lớp, lớp này che lớp kia nên lỗi ở một lớp không làm test nào đỏ.
/// (1) <b>Lớp 1 — <c>HotelScopedDbContext</c></b>: KHÔNG repository; giấy phép cấp thẳng vào sổ (<c>NewHotelWriteLedger</c>, internal) rồi lưu bằng <c>SaveChangesAsync</c> / <c>SaveChanges</c>.
/// (2) <b>Lớp 2 — <c>HotelScopedRepository</c></b> trên context THÔ (<see cref="HotelScopeRawDbContext"/> — không bộ lọc, không kiểm lúc lưu): chỉ repository đứng giữa dữ liệu và người gọi; nếu lớp 2 hở thì dòng sai LỌT VÀO CSDL và test đỏ.
/// </summary>
public sealed class NewHotelWriteLayerTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ═══ LỚP 1 — HotelScopedDbContext, không repository ═════════════════════════════

    private async Task<(HotelScopedDbContext Db, HotelContext Hotel, IDbContextTransaction Tx, TestHotelRoot Root)> BeginHotelAsync(HotelContextKind kind, int department)
    {
        var (db, hotel) = await _rig.RequestAsync(kind, department);
        var tx = await db.Database.BeginTransactionAsync();
        var root = new TestHotelRoot { Name = "KS-moi" };
        db.Add(root);
        await db.SaveChangesAsync();
        return (db, hotel, tx, root);
    }

    private static TestHotelEntity GrantedChild(HotelScopedDbContext db, HotelContext hotel, IDbContextTransaction tx, TestHotelRoot root, string name = "con")
    {
        var child = new TestHotelEntity { Name = name, HotelId = root.Id };
        hotel.NewHotelWrites.Authorize(child, root.Id, tx.TransactionId);
        db.Add(child);
        return child;
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_GhiNhanKhachSanVuaInsert_DungGiaoDich_KhongGhiNhanKhachSanCoTuTruoc(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var txScope = tx;

        hotel.NewHotelWrites.WasInsertedIn(root.Id, tx.TransactionId).Should().BeTrue("context ghi nhận Id Hotel vừa INSERT, kèm giao dịch lúc đó");
        hotel.NewHotelWrites.WasInsertedIn(root.Id, Guid.NewGuid()).Should().BeFalse("giao dịch khác");
        hotel.NewHotelWrites.WasInsertedIn(root.Id, null).Should().BeFalse("không có giao dịch");
        hotel.NewHotelWrites.WasInsertedIn(1, tx.TransactionId).Should().BeFalse("khách sạn có từ trước KHÔNG được ghi nhận");
        hotel.NewHotelWrites.WasInsertedIn(2, tx.TransactionId).Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_KhachSanInsertNgoaiGiaoDich_GhiNhanKemGiaoDichNull_KhongBaoGioCapPhepDuoc(HotelContextKind kind)
    {
        var (db, hotel) = await _rig.RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var root = new TestHotelRoot { Name = "ngoai-giao-dich" };
        db.Add(root);
        await db.SaveChangesAsync();   // không BeginTransaction

        await using var tx = await db.Database.BeginTransactionAsync();
        hotel.NewHotelWrites.WasInsertedIn(root.Id, tx.TransactionId).Should().BeFalse();
        FluentActions.Invoking(() => hotel.NewHotelWrites.Authorize(new TestHotelEntity(), root.Id, tx.TransactionId)).Should().Throw<HotelAccessDeniedException>();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_GiayPhepHopLe_LuuDuocKhiNguCanhRong_RoiGiayPhepBiHuy(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var txScope = tx;
        var child = GrantedChild(db, hotel, tx, root);

        await db.SaveChangesAsync();   // ngữ cảnh rỗng nhưng entry có giấy phép ⇒ qua, không cần phân giải khách sạn của request

        _rig.RawHotelRows().Should().Contain(x => x.HotelId == root.Id && x.Name == "con");
        hotel.NewHotelWrites.TryGetGrant(child, out _).Should().BeFalse("giấy phép dùng một lần — lớp 1 huỷ sau khi lưu");
        hotel.Violation.Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_GiayPhepDaDung_ThucTheKhacCungHotelId_BiChan(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.Dept1);
        await using var txScope = tx;
        GrantedChild(db, hotel, tx, root);
        await db.SaveChangesAsync();

        db.Add(new TestHotelEntity { Name = "khong-phep", HotelId = root.Id });
        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        FluentActions.Invoking(() => db.SaveChanges()).Should().Throw<HotelAccessDeniedException>("đường đồng bộ cũng chặn");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_SuaHotelIdSauKhiCapPhep_BiChan_CaDongBoLanBatDongBo(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var txScope = tx;
        var child = GrantedChild(db, hotel, tx, root);
        child.HotelId = 1;

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*bị đổi sau khi cấp phép*");
        FluentActions.Invoking(() => db.SaveChanges()).Should().Throw<HotelAccessDeniedException>();
        hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "con");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_TrangThaiModified_BiChan_KhongBaoGioQuaDuongNay(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var txScope = tx;
        var child = GrantedChild(db, hotel, tx, root);
        child.Id = _rig.Hotel1Ids[0];
        db.Entry(child).State = EntityState.Modified;

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*chỉ cho INSERT*");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_GiaoDichKhacLucLuu_BiChan(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.DeptUnmapped);
        GrantedChild(db, hotel, tx, root);
        await tx.RollbackAsync();
        await tx.DisposeAsync();

        await using var other = await db.Database.BeginTransactionAsync();
        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*ĐÚNG giao dịch*");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task Lop1_KhongConGiaoDichLucLuu_BiChan(HotelContextKind kind)
    {
        var (db, hotel, tx, root) = await BeginHotelAsync(kind, HotelScopeRig.DeptUnmapped);
        GrantedChild(db, hotel, tx, root);
        await tx.CommitAsync();
        await tx.DisposeAsync();

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "con");
    }

    // ═══ LỚP 2 — HotelScopedRepository trên context THÔ ═════════════════════════════

    private async Task<(RawRepoScope<TestHotelRepository> Scope, IDbContextTransaction Tx, TestHotelRoot Root)> BeginRawHotelAsync(int department, bool record = true)
    {
        var scope = _rig.HotelOnRaw(department);
        await scope.Context.PrefetchAsync();
        var tx = await scope.Db.Database.BeginTransactionAsync();
        var root = new TestHotelRoot { Name = "KS-moi" };
        scope.Db.Add(root);
        await scope.Db.SaveChangesAsync();
        if (record) scope.Context.NewHotelWrites.RecordInserted(root.Id, tx.TransactionId);   // context thô không tự ghi nhận (không có lớp 1) — dựng sổ tay để đo RIÊNG lớp 2
        return (scope, tx, root);
    }

    [Theory]
    [InlineData(HotelScopeRig.DeptUnmapped)]
    [InlineData(0)]
    [InlineData(HotelScopeRig.Dept1)]
    public async Task Lop2_GiayPhepHopLe_LuuQuaRepository_KhiNguCanhRongVanDuoc(int department)
    {
        var (scope, tx, root) = await BeginRawHotelAsync(department);
        await using var txScope = tx;

        await scope.Repo.AddForNewHotelAsync(root, new TestHotelEntity { Name = "con-lop2", HotelId = 999 });
        await scope.Repo.SaveChangesAsync();   // lớp 2: không RequireHotelIdAsync cho bản ghi có giấy phép

        _rig.RawHotelRows().Single(x => x.Name == "con-lop2").HotelId.Should().Be(root.Id);
    }

    [Fact]
    public async Task Lop2_KhachSanKhongGhiNhan_CapPhepBiTuChoi_KhongThemGiVaoBoTheoDoi()
    {
        var (scope, tx, root) = await BeginRawHotelAsync(HotelScopeRig.DeptUnmapped, record: false);
        await using var txScope = tx;

        await FluentActions.Awaiting(() => scope.Repo.AddForNewHotelAsync(root, new TestHotelEntity { Name = "khong-so" })).Should().ThrowAsync<HotelAccessDeniedException>();
        scope.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();
        scope.Context.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task Lop2_KhongCoGiaoDich_NemInvalidOperation()
    {
        var scope = _rig.HotelOnRaw(HotelScopeRig.DeptUnmapped);
        await scope.Context.PrefetchAsync();
        var root = new TestHotelRoot { Name = "KS" };
        scope.Db.Add(root);
        await scope.Db.SaveChangesAsync();   // ngoài giao dịch
        scope.Context.NewHotelWrites.RecordInserted(root.Id, Guid.NewGuid());

        await FluentActions.Awaiting(() => scope.Repo.AddForNewHotelAsync(root, new TestHotelEntity { Name = "x" })).Should().ThrowAsync<InvalidOperationException>().WithMessage("*giao dịch*");
    }

    [Theory]
    [InlineData(HotelScopeRig.DeptUnmapped)]
    [InlineData(HotelScopeRig.Dept1)]
    public async Task Lop2_SuaHotelIdSauKhiCapPhep_LuuQuaRepository_BiChan_KhongLotVaoCsdl(int department)
    {
        var (scope, tx, root) = await BeginRawHotelAsync(department);
        await using var txScope = tx;
        var child = new TestHotelEntity { Name = "doi-hotel-lop2" };
        await scope.Repo.AddForNewHotelAsync(root, child);
        child.HotelId = 2;

        await FluentActions.Awaiting(() => scope.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*bị đổi sau khi cấp phép*");
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "doi-hotel-lop2", "context thô không có lớp 1 — nếu lớp 2 hở thì dòng này đã vào CSDL");
    }

    [Fact]
    public async Task Lop2_TrangThaiModified_LuuQuaRepository_BiChan_HangKhachSanKhacNguyenVen()
    {
        var (scope, tx, root) = await BeginRawHotelAsync(HotelScopeRig.DeptUnmapped);
        await using var txScope = tx;
        var child = new TestHotelEntity { Name = "modified-lop2" };
        await scope.Repo.AddForNewHotelAsync(root, child);
        child.Id = _rig.Hotel2Ids[0];
        scope.Db.Entry(child).State = EntityState.Modified;

        await FluentActions.Awaiting(() => scope.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*chỉ cho INSERT*");
        scope.Db.ChangeTracker.Clear();
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]).Name.Should().Be("H2-A");
    }

    [Fact]
    public async Task Lop2_GiaoDichKhacLucLuu_BiChan()
    {
        var (scope, tx, root) = await BeginRawHotelAsync(HotelScopeRig.DeptUnmapped);
        await scope.Repo.AddForNewHotelAsync(root, new TestHotelEntity { Name = "giao-dich-khac-lop2" });
        await tx.RollbackAsync();
        await tx.DisposeAsync();

        await using var other = await scope.Db.Database.BeginTransactionAsync();
        await FluentActions.Awaiting(() => scope.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*ĐÚNG giao dịch*");
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "giao-dich-khac-lop2");
    }

    [Fact]
    public async Task Lop2_KhongConGiaoDichLucLuu_BiChan_KhongSinhBanGhiMoCoi()
    {
        var (scope, tx, root) = await BeginRawHotelAsync(HotelScopeRig.DeptUnmapped);
        await scope.Repo.AddForNewHotelAsync(root, new TestHotelEntity { Name = "mo-coi-lop2" });
        await tx.CommitAsync();
        await tx.DisposeAsync();

        await FluentActions.Awaiting(() => scope.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "mo-coi-lop2");
    }

    [Fact]
    public async Task Lop2_BanGhiKhongCoGiayPhep_VanSoVoiKhachSanCuaRequest_KhachSanKhacBiChan()
    {
        // giấy phép chỉ miễn cho ĐÚNG thực thể được cấp — dòng thường cùng lượt vẫn bị lớp 2 so với khách sạn của request.
        var (scope, tx, root) = await BeginRawHotelAsync(HotelScopeRig.Dept1);
        await using var txScope = tx;
        await scope.Repo.AddForNewHotelAsync(root, new TestHotelEntity { Name = "hop-le-lop2" });
        scope.Db.Add(new TestHotelEntity { Name = "gai-lop2", HotelId = 2 });   // thêm thẳng vào context, bỏ qua Stamp của repository

        await FluentActions.Awaiting(() => scope.Repo.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "gai-lop2" || x.Name == "hop-le-lop2");
    }
}
