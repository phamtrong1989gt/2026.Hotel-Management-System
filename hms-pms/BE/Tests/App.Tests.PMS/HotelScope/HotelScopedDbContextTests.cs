using App.Api.PMS.Persistence;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// ĐIỂM CHẶN TRUNG TÂM theo khách sạn (A-84 mục 1) — KHÔNG đi qua repository: bộ lọc truy vấn, concurrency token <c>HotelId</c>, kiểm lúc lưu, và chứng minh đóng hai lỗ chặn của review bảo mật:
/// (1) thực thể rời giả mạo + <c>AddLogAsync</c> tự <c>SaveChanges</c> trên CÙNG context; (2) <c>BatchActionExecutor</c> nạp thẳng <c>_db.Set&lt;T&gt;().Where(Id in ids)</c>. Mỗi test chạy trên CẢ HAI loại context
/// (<c>[Theory]</c> theo <see cref="HotelContextKind"/>) nên mã của <c>OperationalContext</c> được chạy thật, không nhân bản.
/// </summary>
public sealed class HotelScopedDbContextTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <summary>Khởi tạo <c>AppHttpContext</c> giả (nhật ký / phản hồi của lõi cần).</summary>
    public HotelScopedDbContextTests() => HttpContextStub.EnsureInit();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private Task<(HotelScopedDbContext Db, HotelContext Hotel)> RequestAsync(HotelContextKind kind, int departmentId) => _rig.RequestAsync(kind, departmentId);

    private async Task<HotelContext> PrefetchedContextAsync(int departmentId)
    {
        var hotel = _rig.NewContext(departmentId);
        await hotel.PrefetchAsync();
        return hotel;
    }

    private static void SetAmbient(HotelScopedDbContext db, IHotelContext? hotel)
    {
        switch (db)
        {
            case HotelScopeTestDbContext t: t.Ambient = hotel; break;
            case ProbeOperationalContext p: p.Ambient = hotel; break;
        }
    }

    private static readonly string[] Hotel1Names = ["H1-A", "H1-B"];

    // ═══ bộ lọc truy vấn ═════════════════════════════════════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task TruyVanTrucTiepQuaContext_ChiThayKhachSanCuaRequest(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        (await db.Set<TestHotelEntity>().Select(x => x.Name).ToListAsync()).Should().BeEquivalentTo(Hotel1Names);
        (await db.Set<TestSharedEntity>().Select(x => x.Name).ToListAsync()).Should().BeEquivalentTo(["Chung", "S-H1"]);
        (await db.Set<TestHotelEntity>().Where(x => x.Id == _rig.Hotel2Ids[0]).ToListAsync()).Should().BeEmpty("lấy theo Id của khách sạn 2 cũng không thấy — không cần qua repository");
        (await db.Set<TestHotelEntity>().CountAsync()).Should().Be(2);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task NguCanhRong_BoLocTraRong_KhongNemLoi(HotelContextKind kind)
    {
        foreach (var department in new[] { HotelScopeRig.DeptUnmapped, 0 })
        {
            var (db, _) = await RequestAsync(kind, department);
            (await db.Set<TestHotelEntity>().ToListAsync()).Should().BeEmpty("ngữ cảnh rỗng ⇒ bộ lọc trả RỖNG (fail-closed)");
            (await db.Set<TestSharedEntity>().ToListAsync()).Should().BeEmpty("kể cả mẫu chung: không có khách sạn thì không thấy gì");
        }
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task CungMotContext_DoiKhachSanGiuaCacLanChay_BoLocKhongBiCacheSai(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        async Task<List<string>> Read() => await db.Set<TestHotelEntity>().OrderBy(x => x.Id).Select(x => x.Name).ToListAsync();

        (await Read()).Should().Equal("H1-A", "H1-B");
        SetAmbient(db, await PrefetchedContextAsync(HotelScopeRig.Dept2));
        (await Read()).Should().Equal("H2-A", "H2-B");
        SetAmbient(db, await PrefetchedContextAsync(HotelScopeRig.DeptUnmapped));
        (await Read()).Should().BeEmpty();
        SetAmbient(db, await PrefetchedContextAsync(HotelScopeRig.Dept1));
        (await Read()).Should().Equal("H1-A", "H1-B");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task MoHinh_CoBoLocVaConcurrencyTokenChoMoiEntityCoPhamVi(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        foreach (var type in new[] { typeof(TestHotelEntity), typeof(TestSharedEntity) })
        {
            var entityType = db.Model.FindEntityType(type)!;
            entityType.GetDeclaredQueryFilters().Should().NotBeEmpty($"{type.Name} có phạm vi khách sạn phải có bộ lọc truy vấn");
            entityType.FindProperty("HotelId")!.IsConcurrencyToken.Should().BeTrue($"HotelId của {type.Name} phải là concurrency token để UPDATE / DELETE mang HotelId trong WHERE");
        }
    }

    // ═══ lỗi chặn 1: thực thể rời giả mạo + lưu trực tiếp trên context (AddLogAsync tự SaveChanges) ═══

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ThucTheRoiGiaMao_Update_LuuTrucTiepTrenContext_BiChan_HangKhachSan2NguyenVen(HotelContextKind kind)
    {
        var (db, hotel) = await RequestAsync(kind, HotelScopeRig.Dept1);
        db.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop-ban-ghi", Amount = 1 });   // HotelId = khách sạn của mình, Id của khách sạn 2

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("UPDATE mang HotelId gốc trong WHERE ⇒ 0 hàng ⇒ hàng thật ở khách sạn khác ⇒ từ chối");
        hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        var row = _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]);
        (row.Name, row.HotelId, row.Amount).Should().Be(("H2-A", 2, 100m));

        // lần lưu kế tiếp (qua IUnitOfWork — đường LogRepository / SaveEntitiesAsync) cũng không lọt
        await FluentActions.Awaiting(() => ((IUnitOfWork)db).SaveEntitiesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]).Name.Should().Be("H2-A");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ThucTheRoiGiaMao_Delete_LuuTrucTiepTrenContext_BiChan(HotelContextKind kind)
    {
        var (db, hotel) = await RequestAsync(kind, HotelScopeRig.Dept1);
        db.Remove(new TestHotelEntity { Id = _rig.Hotel2Ids[1], HotelId = 1, Name = "xoa-ho" });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().Contain(x => x.Id == _rig.Hotel2Ids[1], "hàng thật của khách sạn 2 phải còn nguyên");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ChuoiLoThuc_RepositoryUpdate_ThenLogServiceSave_ThenRepositorySave(HotelContextKind kind)
    {
        // Đúng chuỗi của review: repo.Update(forged) [đồng bộ] → ILogService.AddLogAsync (LogRepository gọi UnitOfWork.SaveEntitiesAsync trên CÙNG context) → repo.SaveChangesAsync.
        var (db, hotel) = await RequestAsync(kind, HotelScopeRig.Dept1);
        var repository = new TestHotelRepository(db, _rig.Cache, hotel);
        repository.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop", Amount = 1 });

        await FluentActions.Awaiting(() => ((IUnitOfWork)db).SaveEntitiesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("bước nhật ký tự lưu — điểm chặn trung tâm phải bắt, không đợi repository.SaveChangesAsync");
        await FluentActions.Awaiting(() => repository.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]).Name.Should().Be("H2-A");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task MauChungGiaMao_TuNguCanhKhachSan_BiChan(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        db.Update(new TestSharedEntity { Id = _rig.SharedHotel2Id, HotelId = 1, Name = "cuop-mau-khach-san-2" });
        db.Update(new TestSharedEntity { Id = _rig.SharedCommonId, HotelId = 1, Name = "cuop-mau-chung" });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawSharedRows().Select(x => x.Name).Should().BeEquivalentTo(["Chung", "S-H1", "S-H2"]);
    }

    // ═══ kiểm lúc lưu ═══════════════════════════════════════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ThemBanGhiMangHotelIdKhachSanKhac_BiChan(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        db.Add(new TestHotelEntity { HotelId = 2, Name = "gai-vao-khach-san-2" });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().HaveCount(4, "không hàng nào được thêm");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task LuuKhiNguCanhRong_BiChan(HotelContextKind kind)
    {
        var (db, hotel) = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        db.Add(new TestHotelEntity { HotelId = 1, Name = "khong-co-ngu-canh" });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelContextRequiredException>();
        hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        _rig.RawHotelRows().Should().HaveCount(4);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task DoiHotelIdCuaBanGhiDangTheoDoi_BiChan(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        var entity = await db.Set<TestHotelEntity>().FirstAsync();
        entity.HotelId = 2;   // "chuyển" bản ghi sang khách sạn 2

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("HotelId bất biến sau khi tạo");
        _rig.RawHotelRows().Count(x => x.HotelId == 1).Should().Be(2);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task GhiHopLe_QuaContext_VanChay(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept2);
        db.Add(new TestHotelEntity { HotelId = 2, Name = "H2-C", Amount = 5 });
        var own = await db.Set<TestHotelEntity>().FirstAsync(x => x.Name == "H2-A");
        own.Name = "H2-A-moi";
        db.Remove(await db.Set<TestHotelEntity>().FirstAsync(x => x.Name == "H2-B"));
        await db.SaveChangesAsync();

        _rig.RawHotelRows().Where(x => x.HotelId == 2).Select(x => x.Name).Should().BeEquivalentTo(["H2-A-moi", "H2-C"]);
        _rig.RawHotelRows().Count(x => x.HotelId == 1).Should().Be(2, "khách sạn 1 không bị đụng");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task MauChung_GhiBiChanMacDinh_ChoQuaKhiRepositoryDaPermit(HotelContextKind kind)
    {
        var (db, hotel) = await RequestAsync(kind, HotelScopeRig.Dept1);
        db.Add(new TestSharedEntity { HotelId = null, Name = "mau-chung-moi" });

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("ghi mẫu chung từ ngữ cảnh khách sạn bị chặn mặc định");
        _rig.RawSharedRows().Should().NotContain(x => x.Name == "mau-chung-moi");

        hotel.PermitSharedWrites(typeof(TestSharedEntity));   // việc repository có AllowSharedWrites làm khi ghi
        await db.SaveChangesAsync();
        _rig.RawSharedRows().Single(x => x.Name == "mau-chung-moi").HotelId.Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task XungDotDongThoiThat_KhongBiDoiThanhTuChoi(HotelContextKind kind)
    {
        var (db, hotel) = await RequestAsync(kind, HotelScopeRig.Dept1);
        var entity = await db.Set<TestHotelEntity>().FirstAsync(x => x.Name == "H1-A");
        using (var other = _rig.NewRawDb())
        {
            other.Remove(other.Set<TestHotelEntity>().Single(x => x.Id == entity.Id));   // người khác xoá hàng cùng khách sạn
            other.SaveChanges();
        }
        entity.Name = "sua-hang-da-bi-xoa";

        await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateConcurrencyException>("hàng không còn nhưng cùng khách sạn ⇒ xung đột đồng thời thật, không phải truy cập chéo khách sạn");
        hotel.Violation.Should().BeNull();
    }

    // ═══ lỗi chặn 2: BatchActionExecutor nạp thẳng từ context ══════════════════════

    private BatchActionExecutor NewExecutor(HotelScopedDbContext db)
    {
        var dbContext = (IDbContext)db;
        var log = new Mock<ILogService>();
        // như LogService thật: AddAsync + SaveChangesAsync trên CÙNG context
        log.Setup(x => x.AddLogAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<LogType>(), It.IsAny<bool>())).Returns(async () => { await db.SaveChangesAsync(); });
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(1);
        return new BatchActionExecutor(
            dbContext, user.Object, log.Object, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            new TransactionExecutor(db), new Mock<ILogger<BatchActionExecutor>>().Object);
    }

    private static BatchActionConfig<TestHotelEntity> RemoveRows(HotelScopedDbContext db, bool atomic) => new()
    {
        ActionName = "BatchDelete",
        Atomic = atomic,
        Irreversible = true,
        PerRow = (entity, _, _) =>
        {
            db.Set<TestHotelEntity>().Remove(entity);
            return Task.CompletedTask;
        },
    };

    [Theory]
    [InlineData(HotelContextKind.Test, false)]
    [InlineData(HotelContextKind.Test, true)]
    [InlineData(HotelContextKind.Operational, false)]
    [InlineData(HotelContextKind.Operational, true)]
    public async Task BatchActionExecutor_BatchDeleteIdCuaKhachSan2_TuNguCanhKhachSan1_KhongThayBanGhi_NotFound(HotelContextKind kind, bool atomic)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        var executor = NewExecutor(db);

        var result = await executor.RunAsync(new BatchActionRequest { SelectedIds = [.. _rig.Hotel2Ids], ConfirmIrreversible = true }, RemoveRows(db, atomic));

        result.Data!.SuccessCount.Should().Be(0);
        result.Data.Failed.Select(f => f.Code).Should().OnlyContain(c => c == "NOT_FOUND", "executor nạp qua context ⇒ bộ lọc ẩn bản ghi khách sạn 2 ⇒ NOT_FOUND");
        result.Data.Failed.Select(f => f.Id).Should().BeEquivalentTo(_rig.Hotel2Ids);
        _rig.RawHotelRows().Should().HaveCount(4, "không hàng nào bị xoá");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task BatchActionExecutor_LoLanBanGhiCuaMinhVaCuaKhachSan2_ChiXuLyBanGhiCuaMinh(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.Dept1);
        var executor = NewExecutor(db);

        var result = await executor.RunAsync(
            new BatchActionRequest { SelectedIds = [_rig.Hotel1Ids[0], _rig.Hotel2Ids[0]], ConfirmIrreversible = true }, RemoveRows(db, atomic: false));

        result.Data!.SuccessIds.Should().Equal(_rig.Hotel1Ids[0]);
        result.Data.Failed.Should().ContainSingle(f => f.Id == _rig.Hotel2Ids[0] && f.Code == "NOT_FOUND");
        _rig.RawHotelRows().Select(x => x.Id).Should().BeEquivalentTo([_rig.Hotel1Ids[1], .. _rig.Hotel2Ids]);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task BatchActionExecutor_NguCanhRong_KhongThayBanGhiNao(HotelContextKind kind)
    {
        var (db, _) = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var executor = NewExecutor(db);

        var result = await executor.RunAsync(new BatchActionRequest { SelectedIds = [.. _rig.Hotel1Ids, .. _rig.Hotel2Ids], ConfirmIrreversible = true }, RemoveRows(db, atomic: false));

        result.Data!.SuccessCount.Should().Be(0);
        _rig.RawHotelRows().Should().HaveCount(4);
    }
}
