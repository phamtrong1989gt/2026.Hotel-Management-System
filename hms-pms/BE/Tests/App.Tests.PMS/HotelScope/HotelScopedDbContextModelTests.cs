using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Dựng MÔ HÌNH của <see cref="HotelScopedDbContext"/> (A-84 vòng ba mục 2 và 3): (2) bộ lọc phạm vi khách sạn là bộ lọc CÓ TÊN «HotelScope» nên CÙNG tồn tại với bộ lọc có tên khác (xoá mềm), không ghi đè;
/// bộ lọc KHÔNG TÊN sẵn có thì bị từ chối rõ ràng (thay vì mất lặng lẽ); (3) kiểu dẫn xuất (TPH…) cài giao diện phạm vi mà kiểu gốc không cài ⇒ NÉM lỗi lúc dựng mô hình (EF chỉ đặt bộ lọc ở kiểu gốc).
/// </summary>
public sealed class HotelScopedDbContextModelTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<HotelScopedDbContext> RequestAsync(HotelContextKind kind, int departmentId) => (await _rig.RequestAsync(kind, departmentId)).Db;

    // ═══ mục 2: bộ lọc CÓ TÊN ═══════════════════════════════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task BoLocCoTen_HotelScopeCungTonTaiVoiBoLocXoaMem_KhongGhiDe(HotelContextKind kind)
    {
        var db = await RequestAsync(kind, HotelScopeRig.Dept1);

        db.Model.FindEntityType(typeof(TestSoftDeleteEntity))!.GetDeclaredQueryFilters().Select(f => f.Key)
            .Should().BeEquivalentTo([HotelScopedDbContext.HotelScopeFilterKey, HotelScopeTestModel.SoftDeleteFilterKey], "hai bộ lọc có tên khác nhau cùng hiệu lực");
        db.Model.FindEntityType(typeof(TestHotelEntity))!.GetDeclaredQueryFilters().Select(f => f.Key)
            .Should().Equal([HotelScopedDbContext.HotelScopeFilterKey]);

        (await db.Set<TestSoftDeleteEntity>().Select(x => x.Name).ToListAsync()).Should().BeEquivalentTo(["SD-1"], "chỉ khách sạn 1 VÀ chưa xoá mềm — cả hai bộ lọc cùng áp");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task IgnoreQueryFilters_ChiGoBoLocDuocChiDinh(HotelContextKind kind)
    {
        var db = await RequestAsync(kind, HotelScopeRig.Dept1);

        (await db.Set<TestSoftDeleteEntity>().IgnoreQueryFilters([HotelScopeTestModel.SoftDeleteFilterKey]).Select(x => x.Name).ToListAsync())
            .Should().BeEquivalentTo(["SD-1", "SD-1-xoa"], "gỡ riêng xoá mềm (vd màn khôi phục) — phạm vi khách sạn VẪN áp, không thấy SD-2*");
        (await db.Set<TestSoftDeleteEntity>().IgnoreQueryFilters([HotelScopedDbContext.HotelScopeFilterKey]).Select(x => x.Name).ToListAsync())
            .Should().BeEquivalentTo(["SD-1", "SD-2"], "gỡ riêng phạm vi khách sạn — xoá mềm vẫn áp (đây là thứ gate cấm ngoài lớp nền)");
        (await db.Set<TestSoftDeleteEntity>().IgnoreQueryFilters().CountAsync()).Should().Be(4, "IgnoreQueryFilters() trần gỡ CẢ HAI — vì thế gate cấm nó ngoài lớp nền");
    }

    [Fact]
    public void BoLocKhongTenSanCo_BiTuChoiRoRang()
    {
        using var db = new UnnamedFilterContext(new DbContextOptionsBuilder<UnnamedFilterContext>().UseSqlite(_rig.Connection).Options);

        var act = () => db.Model;
        act.Should().Throw<InvalidOperationException>().WithMessage("*TestUnnamedFilterEntity*KHÔNG TÊN*", "để bộ lọc sẵn có không bị mất lặng lẽ khi H1 đặt bộ lọc có tên");
    }

    // ═══ mục 3: kế thừa (TPH) ═══════════════════════════════════════════════════

    [Fact]
    public void KieuDanXuatCaiGiaoDienMaGocKhongCai_NemLoiLucDungMoHinh()
    {
        using var db = new BadTphContext(new DbContextOptionsBuilder<BadTphContext>().UseSqlite(_rig.Connection).Options);

        var act = () => db.Model;
        act.Should().Throw<InvalidOperationException>().WithMessage("*TphBadDerived*TphBadRoot*kiểu GỐC*");
    }

    [Fact]
    public void KieuDanXuatKhacDangGiaoDienVoiGoc_NemLoi()
    {
        using var db = new MismatchTphContext(new DbContextOptionsBuilder<MismatchTphContext>().UseSqlite(_rig.Connection).Options);

        var act = () => db.Model;
        act.Should().Throw<InvalidOperationException>().WithMessage("*TphMismatchDerived*KHÁC dạng*");
    }

    [Fact]
    public void GocCaiGiaoDien_DanXuatKeThua_DungDuoc_BoLocODuocDatOGoc()
    {
        using var db = new GoodTphContext(new DbContextOptionsBuilder<GoodTphContext>().UseSqlite(_rig.Connection).Options);

        var root = db.Model.FindEntityType(typeof(TphGoodRoot))!;
        root.GetDeclaredQueryFilters().Select(f => f.Key).Should().Equal([HotelScopedDbContext.HotelScopeFilterKey]);
        root.FindProperty("HotelId")!.IsConcurrencyToken.Should().BeTrue();
        db.Model.FindEntityType(typeof(TphGoodDerived))!.GetRootType().Should().BeSameAs(root);
    }

    // ═══ entity + context thử cho các ca trên (mỗi kiểu context một mô hình — EF cache theo kiểu) ═══

    private class TestUnnamedFilterEntity : IHotelScoped, IAggregateRoot
    {
        public int Id { get; set; }

        public int HotelId { get; set; }

        public bool IsDeleted { get; set; }
    }

    private sealed class UnnamedFilterContext : HotelScopedDbContext
    {
        public UnnamedFilterContext(DbContextOptions<UnnamedFilterContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TestUnnamedFilterEntity>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasQueryFilter(x => !x.IsDeleted);   // bộ lọc KHÔNG TÊN
            });
            ApplyHotelScope(modelBuilder);
        }
    }

    private class TphBadRoot : IAggregateRoot
    {
        public int Id { get; set; }
    }

    private class TphBadDerived : TphBadRoot, IHotelScoped
    {
        public int HotelId { get; set; }
    }

    private sealed class BadTphContext : HotelScopedDbContext
    {
        public BadTphContext(DbContextOptions<BadTphContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TphBadRoot>().HasKey(x => x.Id);
            modelBuilder.Entity<TphBadDerived>();
            ApplyHotelScope(modelBuilder);
        }
    }

    private class TphStrictRoot : IHotelScoped, IAggregateRoot
    {
        public int Id { get; set; }

        public int HotelId { get; set; }
    }

    private class TphMismatchDerived : TphStrictRoot, ISharedOrHotelScoped
    {
        int? ISharedOrHotelScoped.HotelId { get; set; }
    }

    private sealed class MismatchTphContext : HotelScopedDbContext
    {
        public MismatchTphContext(DbContextOptions<MismatchTphContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TphStrictRoot>().HasKey(x => x.Id);
            modelBuilder.Entity<TphMismatchDerived>();
            ApplyHotelScope(modelBuilder);
        }
    }

    private class TphGoodRoot : IHotelScoped, IAggregateRoot
    {
        public int Id { get; set; }

        public int HotelId { get; set; }
    }

    private class TphGoodDerived : TphGoodRoot
    {
        public string Extra { get; set; } = string.Empty;
    }

    private sealed class GoodTphContext : HotelScopedDbContext
    {
        public GoodTphContext(DbContextOptions<GoodTphContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TphGoodRoot>().HasKey(x => x.Id);
            modelBuilder.Entity<TphGoodDerived>();
            ApplyHotelScope(modelBuilder);
        }
    }
}
