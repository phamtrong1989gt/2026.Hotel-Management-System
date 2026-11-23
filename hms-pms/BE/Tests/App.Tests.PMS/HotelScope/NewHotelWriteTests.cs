using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// ĐƯỜNG GHI HẸP cho khách sạn MỚI (H1b — K77 của module Hotel #7; PRD Hotel §9.4 GAP G2) chạy trên CẢ HAI loại context (<see cref="HotelContextKind"/>) với toàn bộ chồng thật: <c>HotelScopedDbContext</c> (lớp 1) + <c>HotelScopedRepository</c> (lớp 2) +
/// <see cref="HotelContext"/> thật. <c>TestHotelRoot</c> đóng vai <c>Hotel</c>, <c>TestHotelEntity</c> ×3 đóng vai <c>TaxAndServiceCharge</c>, <c>TestSoftDeleteEntity</c> đóng vai <c>Warehouse</c>.
/// Mỗi ràng buộc bảo mật (1 chỉ INSERT · 2 chỉ khách sạn vừa INSERT trong request · 3 cần giao dịch · 4 dùng một lần, không rò sang request sau · 5 HotelId khác vẫn chặn, bộ lọc đọc không đổi) có test hành vi riêng; từng lớp phòng thủ
/// còn được chứng minh ĐỘC LẬP ở <see cref="NewHotelWriteLayerTests"/>.
/// </summary>
public sealed class NewHotelWriteTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Một «request K77»: ngữ cảnh + context CÓ phạm vi + hai repository con (thuế ×3, kho ×1).</summary>
    private sealed record K77(HotelScopedDbContext Db, HotelContext Hotel, TestHotelRepository Tax, TestSoftDeleteRepository Warehouse);

    private async Task<K77> RequestAsync(HotelContextKind kind, int departmentId)
    {
        var (db, hotel) = await _rig.RequestAsync(kind, departmentId);
        return new(db, hotel, new TestHotelRepository(db, _rig.Cache, hotel), new TestSoftDeleteRepository(db, _rig.Cache, hotel));
    }

    /// <summary>Bước «ghi Hotel» của K77: thêm + lưu để CSDL cấp Id (Hotel không phải entity có phạm vi).</summary>
    private static async Task<TestHotelRoot> SaveHotelAsync(HotelScopedDbContext db, string name = "KS-moi")
    {
        var hotel = new TestHotelRoot { Name = name };
        db.Add(hotel);
        await db.SaveChangesAsync();
        return hotel;
    }

    /// <summary>Ba dòng «thuế phí» + một dòng «kho» cho khách sạn mới, qua đường ghi hẹp. <c>HotelId = 999</c> client / mapper đặt phải bị bỏ.</summary>
    private static async Task AddChildrenAsync(K77 r, TestHotelRoot hotel)
    {
        for (var i = 1; i <= 3; i++) await r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = $"Thue-{i}", HotelId = 999 });
        await r.Warehouse.AddForNewHotelAsync(hotel, new TestSoftDeleteEntity { Name = "KHO_CHINH", HotelId = 999 });
    }

    private static async Task SaveAsync(K77 r, string route)
    {
        switch (route)
        {
            case "context": await r.Db.SaveChangesAsync(); break;
            case "uow": await ((IUnitOfWork)r.Db).SaveEntitiesAsync(); break;
            default: await r.Tax.SaveChangesAsync(); break;   // repository: lớp 2 rồi lớp 1
        }
    }

    /// <summary>Hai loại context × các đơn vị: chưa gán khách sạn (khách sạn ĐẦU TIÊN) · không mang đơn vị · khách sạn 1 · khách sạn 2.</summary>
    public static IEnumerable<object[]> KindsAndDepartments()
    {
        foreach (var kind in new[] { HotelContextKind.Test, HotelContextKind.Operational })
            foreach (var department in new[] { HotelScopeRig.DeptUnmapped, 0, HotelScopeRig.Dept1, HotelScopeRig.Dept2 })
                yield return [kind, department];
    }

    /// <summary>Như <see cref="KindsAndDepartments"/> nhân với ba đường lưu (context · IUnitOfWork · repository).</summary>
    public static IEnumerable<object[]> KindsDepartmentsAndSaveRoutes()
    {
        foreach (var row in KindsAndDepartments())
            foreach (var route in new[] { "context", "uow", "repository" })
                yield return [row[0], row[1], route];
    }

    // ═══ DƯƠNG: K77 hợp lệ ═══════════════════════════════════════════════════════

    [Theory]
    [MemberData(nameof(KindsDepartmentsAndSaveRoutes))]
    public async Task K77_BonBanGhiCon_CungGiaoDich_Commit_MangHotelIdCuaKhachSanMoi_BoGiaTriClientGui(HotelContextKind kind, int department, string route)
    {
        var r = await RequestAsync(kind, department);
        await using var tx = await r.Db.Database.BeginTransactionAsync();

        var hotel = await SaveHotelAsync(r.Db);
        hotel.Id.Should().BeGreaterThan(2, "hai khách sạn đã có từ trước mang Id 1 và 2");
        await AddChildrenAsync(r, hotel);
        await SaveAsync(r, route);
        await tx.CommitAsync();

        _rig.RawHotelRows().Where(x => x.HotelId == hotel.Id).Select(x => x.Name).Should().Equal("Thue-1", "Thue-2", "Thue-3");
        _rig.RawHotelRows().Should().NotContain(x => x.HotelId == 999, "HotelId client / mapper đặt phải bị bỏ — repository đặt = Id khách sạn mới");
        _rig.RawSoftDeleteRows().Single(x => x.HotelId == hotel.Id).Name.Should().Be("KHO_CHINH");
        _rig.RawRootRows().Should().Contain(x => x.Id == hotel.Id);
        r.Hotel.Violation.Should().BeNull("đường ghi hẹp hợp lệ không được sinh vi phạm / 400 / 403");
        _rig.RawHotelRows().Count(x => x.HotelId is 1 or 2).Should().Be(4, "dữ liệu hai khách sạn có từ trước nguyên vẹn");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task K77_KhachSanDau_NguCanhRong_LuuDongBo_KhongCanKhachSanCuaRequest(HotelContextKind kind)
    {
        // ngữ cảnh rỗng + đường ĐỒNG BỘ SaveChanges(): GetHotelId() chỉ ném khi còn bản ghi cần so với khách sạn của request — bản ghi con của khách sạn mới thì không.
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await AddChildrenAsync(r, hotel);
        r.Db.SaveChanges();
        await tx.CommitAsync();

        _rig.RawHotelRows().Count(x => x.HotelId == hotel.Id).Should().Be(3);
        _rig.RawSoftDeleteRows().Count(x => x.HotelId == hotel.Id).Should().Be(1);
        r.Hotel.Violation.Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task K77_ResolverLoiHaTang_VanGhiDuoc_VaKhongSinhViPham(HotelContextKind kind)
    {
        // bộ tra khách sạn hỏng: bản ghi con của khách sạn MỚI không phụ thuộc ngữ cảnh khách sạn của request nên K77 không được vỡ theo.
        _rig.Resolver.Hook = _ => throw new TimeoutException("CSDL hết thời gian chờ");
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await AddChildrenAsync(r, hotel);
        await r.Db.SaveChangesAsync();
        await tx.CommitAsync();

        _rig.RawHotelRows().Count(x => x.HotelId == hotel.Id).Should().Be(3);
        r.Hotel.Violation.Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task K77_SaiGiuaChung_TransactionExecutor_RollbackToanBo_KhongConKhachSanLanBanGhiCon(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var executor = new TransactionExecutor(r.Db);
        var rootsBefore = _rig.RawRootRows().Count;
        int? newHotelId = null;

        await FluentActions.Awaiting(() => executor.ExecuteInTransactionAsync(async () =>
        {
            var hotel = await SaveHotelAsync(r.Db);
            newHotelId = hotel.Id;
            await AddChildrenAsync(r, hotel);
            await r.Db.SaveChangesAsync();      // bốn bản ghi con ĐÃ lưu trong giao dịch…
            throw new InvalidOperationException("phát EV-18 lỗi");   // …rồi bước cuối lỗi
        })).Should().ThrowAsync<InvalidOperationException>().WithMessage("phát EV-18 lỗi");

        newHotelId.Should().NotBeNull();
        _rig.RawRootRows().Should().HaveCount(rootsBefore, "R-02-01-30: lỗi ở bất kỳ phần nào ⇒ không tạo khách sạn");
        _rig.RawHotelRows().Should().NotContain(x => x.HotelId == newHotelId, "không còn dòng thuế phí nào");
        _rig.RawSoftDeleteRows().Should().NotContain(x => x.HotelId == newHotelId, "không còn Kho chính");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task K77_Rollback_GiaoDichKetThuc_KhongConGiLaiTrongCsdl(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        int newHotelId;
        await using (var tx = await r.Db.Database.BeginTransactionAsync())
        {
            var hotel = await SaveHotelAsync(r.Db);
            newHotelId = hotel.Id;
            await AddChildrenAsync(r, hotel);
            await r.Db.SaveChangesAsync();
            await tx.RollbackAsync();
        }

        _rig.RawRootRows().Should().NotContain(x => x.Id == newHotelId);
        _rig.RawHotelRows().Should().NotContain(x => x.HotelId == newHotelId);
        _rig.RawSoftDeleteRows().Should().NotContain(x => x.HotelId == newHotelId);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task SauK77_KhachSanCuaRequestKhongThayBanGhiCuaKhachSanMoi_BoLocDocKhongDoi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await AddChildrenAsync(r, hotel);
        await r.Db.SaveChangesAsync();
        await tx.CommitAsync();

        (await r.Db.Set<TestHotelEntity>().Select(x => x.Name).ToListAsync()).Should().BeEquivalentTo(["H1-A", "H1-B"], "bộ lọc đọc KHÔNG đổi: request của khách sạn 1 không thấy dòng của khách sạn mới");
        (await r.Db.Set<TestSoftDeleteEntity>().Select(x => x.Name).ToListAsync()).Should().BeEquivalentTo(["SD-1"]);
        var newRowId = _rig.RawHotelRows().First(x => x.HotelId == hotel.Id).Id;
        await FluentActions.Awaiting(() => r.Tax.GetByIdAsync(newRowId)).Should().ThrowAsync<HotelAccessDeniedException>("đọc hàng khách sạn khác theo Id vẫn 403");
        (await r.Tax.GetAllAsync()).Select(x => x.Name).Should().BeEquivalentTo(["H1-A", "H1-B"]);
        (await r.Tax.GetAllFromHotelAsync(hotel.Id)).Should().HaveCount(3, "đường ĐỌC chéo tường minh (H1) vẫn là đường duy nhất thấy dữ liệu khách sạn khác");
    }

    // ═══ ÂM — ràng buộc 2: chỉ khách sạn VỪA INSERT trong chính request / giao dịch này ═══════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhachSanCoTuTruoc_HoacIdLa_BiTuChoi403_KhongThemGiVaoBoTheoDoi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();

        foreach (var id in new[] { 1, 2, 987654 })   // khách sạn của chính request · khách sạn khác · Id không tồn tại (Id do client / header đưa)
        {
            var exception = await Record.ExceptionAsync(() => r.Tax.AddForNewHotelAsync(new TestHotelRoot { Id = id, Name = "gia-mao" }, new TestHotelEntity { Name = "lach" }));
            exception.Should().BeOfType<HotelAccessDeniedException>($"Id {id} không phải khách sạn vừa INSERT trong request này");
        }

        r.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("ghi vi phạm để HotelScopeViolationFilter trả 403 + nhật ký bảo mật");
        r.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();
        await r.Db.SaveChangesAsync();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "lach");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhachSanCoTuTruocDuocSuaTrongCungGiaoDich_KhongThanhKhachSanMoi(HotelContextKind kind)
    {
        // Edit khách sạn có từ trước (Modified) KHÔNG phải INSERT ⇒ không vào sổ — nếu không, K77 / Edit gộp nhau sẽ «mở cửa» ghi bản ghi con cho khách sạn cũ.
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var existing = await r.Db.Set<TestHotelRoot>().AsTracking().SingleAsync(x => x.Id == 2);
        existing.Name = "KS 2 (Edit)";
        await r.Db.SaveChangesAsync();
        _rig.RawRootRows().Single(x => x.Id == 2).Name.Should().Be("KS 2 (Edit)", "bản Edit đã lưu thật");

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(existing, new TestHotelEntity { Name = "lach-khach-san-cu" })).Should().ThrowAsync<HotelAccessDeniedException>();
        r.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhachSanChuaLuu_IdBang0_NemInvalidOperation(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var unsaved = new TestHotelRoot { Name = "chua-luu" };

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(unsaved, new TestHotelEntity { Name = "x" }))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*chưa có Id*");
        r.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhachSanDaCommitOGiaoDichTruoc_CungRequest_GiaoDichSauBiTuChoi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        TestHotelRoot hotel;
        await using (var first = await r.Db.Database.BeginTransactionAsync())
        {
            hotel = await SaveHotelAsync(r.Db);
            await first.CommitAsync();
        }

        await using var second = await r.Db.Database.BeginTransactionAsync();
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "muon" }))
            .Should().ThrowAsync<HotelAccessDeniedException>("khách sạn đã commit ở giao dịch trước KHÔNG còn là «khách sạn vừa INSERT trong giao dịch này» — K77 phải là MỘT giao dịch");
    }

    // ═══ ÂM — ràng buộc 3: cần giao dịch đang mở ════════════════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhongCoGiaoDich_NemInvalidOperationRoRang_KhongGhiGi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var hotel = await SaveHotelAsync(r.Db);   // lưu NGOÀI giao dịch
        r.Db.Database.CurrentTransaction.Should().BeNull();

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "khong-giao-dich" }))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*giao dịch*MỘT giao dịch*");
        await FluentActions.Awaiting(() => r.Warehouse.AddForNewHotelAsync(hotel, new TestSoftDeleteEntity { Name = "kho" }))
            .Should().ThrowAsync<InvalidOperationException>();

        r.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "khong-giao-dich");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhachSanInsertNgoaiGiaoDich_RoiMoGiaoDichMoi_BiTuChoi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var hotel = await SaveHotelAsync(r.Db);   // INSERT khi không có giao dịch ⇒ sổ ghi «không giao dịch» ⇒ không bao giờ cấp phép được
        await using var tx = await r.Db.Database.BeginTransactionAsync();

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "muon-giao-dich" }))
            .Should().ThrowAsync<HotelAccessDeniedException>();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task GiayPhepCapTrongGiaoDichDaRollback_LuuTrongGiaoDichMoi_BiChan(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var tx1 = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "mo-coi-1" });
        await tx1.RollbackAsync();   // khách sạn không còn trong CSDL; thực thể con vẫn nằm trong bộ theo dõi

        await using var tx2 = await r.Db.Database.BeginTransactionAsync();
        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("giấy phép gắn với ĐÚNG giao dịch lúc cấp");
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "mo-coi-1");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task GiayPhepCapRoiGiaoDichKetThucTruocKhiLuu_LuuNgoaiGiaoDich_BiChan_KhongSinhBanGhiMoCoi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using (var tx = await r.Db.Database.BeginTransactionAsync())
        {
            var hotel = await SaveHotelAsync(r.Db);
            await r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "mo-coi-2" });
            await tx.CommitAsync();   // commit mà CHƯA lưu bản ghi con
        }

        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("không còn giao dịch lúc cấp ⇒ giấy phép vô hiệu");
        await FluentActions.Awaiting(() => r.Tax.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "mo-coi-2");
    }

    // ═══ ÂM — ràng buộc 4: dùng một lần, tự đóng ═════════════════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task CapPhepHaiLanChoCungThucThe_NemInvalidOperation(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        var child = new TestHotelEntity { Name = "mot-lan" };
        await r.Tax.AddForNewHotelAsync(hotel, child);

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, child)).Should().ThrowAsync<InvalidOperationException>().WithMessage("*một lần*");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task SauKhiLuu_GiayPhepHetHan_ThucTheKhacCungHotelIdBiChan_KhachSanDau_NguCanhRong(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        var granted = new TestHotelEntity { Name = "hop-le" };
        await r.Tax.AddForNewHotelAsync(hotel, granted);
        await r.Db.SaveChangesAsync();   // dùng giấy phép

        // «cửa» đã đóng: thực thể KHÁC mang HotelId của khách sạn mới đi đường thường ⇒ chặn (ngữ cảnh rỗng ⇒ 400 HOTEL_NOT_ASSIGNED)
        r.Db.Add(new TestHotelEntity { Name = "lach-sau-khi-luu", HotelId = hotel.Id });
        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelContextRequiredException>();
        r.Db.ChangeTracker.Clear();

        // chính thực thể đã dùng giấy phép, thêm lại lần nữa ⇒ giấy phép đã huỷ ⇒ chặn
        granted.Id = 0;
        r.Db.Add(granted);
        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelContextRequiredException>();
        _rig.RawHotelRows().Select(x => x.Name).Should().NotContain(["lach-sau-khi-luu"]).And.ContainSingle(x => x == "hop-le");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task SauKhiLuu_GiayPhepHetHan_ThucTheKhacCungHotelIdBiChan_RequestKhachSan1(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        var granted = new TestHotelEntity { Name = "hop-le" };
        await r.Tax.AddForNewHotelAsync(hotel, granted);
        await r.Db.SaveChangesAsync();

        r.Db.Add(new TestHotelEntity { Name = "lach-sau-khi-luu", HotelId = hotel.Id });
        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        r.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        r.Db.ChangeTracker.Clear();

        r.Db.Entry(granted).State = EntityState.Detached;
        granted.Id = 0;
        r.Db.Add(granted);
        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>("giấy phép đã huỷ sau lần lưu — dùng một lần");
    }

    // ═══ ÂM — ràng buộc 1 + 5: chỉ INSERT; HotelId khác vẫn chặn ═════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ChenHotelIdKhac_KhiCoGiayPhepDangCho_BiChan_VaKhongLuuGiCaBanGhiHopLe(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await AddChildrenAsync(r, hotel);
        r.Db.Add(new TestHotelEntity { Name = "gai-vao-khach-san-2", HotelId = 2 });   // HotelId ≠ khách sạn mới, ≠ khách sạn của request

        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        r.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "gai-vao-khach-san-2" || x.HotelId == hotel.Id, "chặn trước khi chạm CSDL — kể cả các bản ghi con hợp lệ cùng lượt");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ChenHotelIdKhacTrenRepository_DuoiGiayPhepDangCho_BiChan(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "hop-le" });
        await r.Tax.AddAsync(new TestHotelEntity { Name = "duong-thuong", HotelId = 2 });   // đường thường: HotelId lấy từ ngữ cảnh = 1, không bị phép khách sạn mới nới

        await r.Tax.SaveChangesAsync();
        var rows = _rig.RawHotelRows();
        rows.Single(x => x.Name == "duong-thuong").HotelId.Should().Be(1, "đường thường vẫn đặt HotelId = khách sạn của request");
        rows.Single(x => x.Name == "hop-le").HotelId.Should().Be(hotel.Id);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task SuaHotelIdSauKhiCapPhep_BiChan_QuaCaHaiDuongLuu(HotelContextKind kind)
    {
        foreach (var route in new[] { "context", "repository" })
        {
            var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
            await using var tx = await r.Db.Database.BeginTransactionAsync();
            var hotel = await SaveHotelAsync(r.Db);
            var child = new TestHotelEntity { Name = $"doi-hotel-{route}" };
            await r.Tax.AddForNewHotelAsync(hotel, child);
            child.HotelId = 2;   // đổi sang khách sạn có từ trước sau khi được phép

            await FluentActions.Awaiting(() => SaveAsync(r, route)).Should().ThrowAsync<HotelAccessDeniedException>();
            _rig.RawHotelRows().Should().NotContain(x => x.Name == child.Name);
        }
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task DoiSangModified_SauKhiCapPhep_BiChan_ChiChoInsert(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        var child = new TestHotelEntity { Name = "chi-insert" };
        await r.Tax.AddForNewHotelAsync(hotel, child);

        // khai thác giấy phép để SỬA hàng thật của khách sạn khác: đổi Id sang hàng của khách sạn 2 rồi ép trạng thái Modified
        child.Id = _rig.Hotel2Ids[0];
        r.Db.Entry(child).State = EntityState.Modified;

        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>().WithMessage("*chỉ cho INSERT*");
        r.Db.ChangeTracker.Clear();
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]).Name.Should().Be("H2-A", "hàng khách sạn 2 không bị ghi đè");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task SuaVaXoaDongDaGhiCuaKhachSanMoi_SauKhiLuu_BiChan_KhachSanDauLaBadRequest_KhachSanKhacLa403(HotelContextKind kind)
    {
        // đường hẹp KHÔNG có Update / Delete: sửa hay xoá dòng đã ghi chỉ đi đường thường — mà đường thường chỉ cho khách sạn của request.
        foreach (var (department, expected) in new[] { (HotelScopeRig.DeptUnmapped, typeof(HotelContextRequiredException)), (HotelScopeRig.Dept1, typeof(HotelAccessDeniedException)) })
        {
            var r = await RequestAsync(kind, department);
            await using var tx = await r.Db.Database.BeginTransactionAsync();
            var hotel = await SaveHotelAsync(r.Db);
            var child = new TestHotelEntity { Name = $"khong-sua-{department}" };
            await r.Tax.AddForNewHotelAsync(hotel, child);
            await r.Db.SaveChangesAsync();

            child.Name = "da-sua";
            var edit = await Record.ExceptionAsync(() => r.Db.SaveChangesAsync());
            edit.Should().BeOfType(expected, "sửa dòng của khách sạn mới từ request khác khách sạn ấy");
            r.Db.ChangeTracker.Clear();

            var tracked = await r.Db.Set<TestHotelEntity>().IgnoreQueryFilters().AsTracking().SingleAsync(x => x.Name == $"khong-sua-{department}");
            r.Db.Remove(tracked);
            var delete = await Record.ExceptionAsync(() => r.Db.SaveChangesAsync());
            delete.Should().BeOfType(expected, "xoá cũng vậy");
            r.Db.ChangeTracker.Clear();

            _rig.RawHotelRows().Single(x => x.HotelId == hotel.Id).Name.Should().Be($"khong-sua-{department}", "dòng nguyên vẹn");
        }
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ThucTheRoiGiaMaoCuaKhachSanKhac_CungLuotVoiBanGhiCon_BiChan_KhongLuuGi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await AddChildrenAsync(r, hotel);
        r.Db.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop", Amount = 1 });   // Update giả mạo hàng của khách sạn 2
        r.Db.Remove(new TestHotelEntity { Id = _rig.Hotel2Ids[1], HotelId = 1, Name = "xoa-ho" });          // Delete giả mạo

        await FluentActions.Awaiting(() => r.Db.SaveChangesAsync()).Should().ThrowAsync<HotelAccessDeniedException>();
        var rows = _rig.RawHotelRows();
        rows.Single(x => x.Id == _rig.Hotel2Ids[0]).Name.Should().Be("H2-A");
        rows.Should().Contain(x => x.Id == _rig.Hotel2Ids[1]);
        rows.Should().NotContain(x => x.HotelId == hotel.Id);
    }

    // ═══ ràng buộc 5: entity KHÔNG theo khách sạn không bị ảnh hưởng; đường thường không bị nới ═══

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task EntityKhongCoPhamVi_LuuBinhThuong_KhiCoGiayPhepDangCho(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        await AddChildrenAsync(r, hotel);
        hotel.Name = "KS-moi-doi-ten";   // Hotel được sửa tiếp trong K77 (DefaultServiceCharge / DefaultTaxRate…) — không phải entity có phạm vi
        r.Db.Add(new TestHotelMapEntity { DepartmentId = 555, HotelId = hotel.Id });
        await r.Db.SaveChangesAsync();
        await tx.CommitAsync();

        _rig.RawRootRows().Single(x => x.Id == hotel.Id).Name.Should().Be("KS-moi-doi-ten");
        _rig.RawHotelRows().Count(x => x.HotelId == hotel.Id).Should().Be(3);
    }

    [Fact]
    public async Task EntityDangChung_KhongDungDuocDuongNay_NotSupported_DuDaBatAllowNewHotelWrites()
    {
        // repository dạng chung ĐÃ bật AllowNewHotelWrites (TestSharedWritableRepository) vẫn bị từ chối vì sai DẠNG entity — tách bạch với «chưa bật».
        var shared = _rig.SharedWritable(HotelScopeRig.Dept1);
        await using var tx = await shared.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(shared.Db);

        await FluentActions.Awaiting(() => shared.Repo.AddForNewHotelAsync(hotel, new TestSharedEntity { Name = "chung" }))
            .Should().ThrowAsync<NotSupportedException>().WithMessage("*IHotelScoped*");
    }

    // ═══ H1b vòng hai — minor 1: chỉ khách sạn có Id do CSDL cấp (Id tạm trước khi lưu) vào sổ ═════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task KhachSanMangIdGanSan_KhongVaoSo_KhongCapPhepDuoc(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var preset = new TestHotelRoot { Id = 777, Name = "id-gan-san" };   // Id do client / mapper đưa vào — KHÔNG do CSDL cấp
        r.Db.Add(preset);
        await r.Db.SaveChangesAsync();   // INSERT thành công (SQLite cho Id tường minh) nhưng không phải Id CSDL cấp
        preset.Id.Should().Be(777);

        r.Hotel.NewHotelWrites.WasInsertedIn(777, tx.TransactionId).Should().BeFalse("Id gán sẵn không được ghi nhận vào sổ");
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(preset, new TestHotelEntity { Name = "lach-id-gan-san" })).Should().ThrowAsync<HotelAccessDeniedException>();
        r.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();

        // đối chứng: cùng giao dịch, khách sạn có Id do CSDL cấp thì vẫn cấp phép được
        var normal = await SaveHotelAsync(r.Db);
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(normal, new TestHotelEntity { Name = "hop-le" })).Should().NotThrowAsync();
    }

    // ═══ minor 2: allowlist RUNTIME — repository không override AllowNewHotelWrites ⇒ NotSupported TRƯỚC khi cấp phép ═════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task RepositoryKhongBatAllowNewHotelWrites_NotSupported_TruocKhiCapPhep_KhongThemGiVaoSoHayBoTheoDoi(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        var closed = new TestHotelDefaultRepository(r.Db, _rig.Cache, r.Hotel);   // lớp nền cài ICrossHotelWriteRepository<T> cho MỌI repository, nhưng mặc định ĐÓNG
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        var entity = new TestHotelEntity { Name = "khong-duoc-bat" };

        await FluentActions.Awaiting(() => closed.AddForNewHotelAsync(hotel, entity)).Should().ThrowAsync<NotSupportedException>().WithMessage("*AllowNewHotelWrites*");

        r.Hotel.NewHotelWrites.TryGetGrant(entity, out _).Should().BeFalse("ném TRƯỚC khi cấp phép");
        r.Db.ChangeTracker.Entries<TestHotelEntity>().Should().BeEmpty();
        r.Hotel.Violation.Should().BeNull("lỗi cấu hình / dùng sai, không phải vi phạm bảo mật");
        // đối chứng: repository đã override true (đóng vai TaxAndServiceCharge) cùng giao dịch, cùng khách sạn thì ghi được
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "duoc-bat" })).Should().NotThrowAsync();
    }

    [Fact]
    public async Task RepositoryDangChungMacDinh_NotSupported_VeAllowNewHotelWrites()
    {
        var shared = _rig.Shared(HotelScopeRig.Dept1);   // TestSharedRepository: không override
        await using var tx = await shared.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(shared.Db);

        await FluentActions.Awaiting(() => shared.Repo.AddForNewHotelAsync(hotel, new TestSharedEntity { Name = "chung" }))
            .Should().ThrowAsync<NotSupportedException>().WithMessage("*AllowNewHotelWrites*");
    }

    // ═══ minor 5: AddAsync ném ⇒ giấy phép không treo ═════════════════════════════════════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task AddAsyncNem_GiayPhepDaCapBiHuy_KhongTreoDenHetRequest(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);
        r.Db.Attach(new TestHotelEntity { Id = 50001, HotelId = 1, Name = "dang-theo-doi" });   // đang theo dõi Id 50001
        var duplicate = new TestHotelEntity { Id = 50001, Name = "trung-khoa" };                 // thêm thực thể KHÁC cùng khoá ⇒ EF ném ở AddAsync

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, duplicate)).Should().ThrowAsync<InvalidOperationException>();

        r.Hotel.NewHotelWrites.TryGetGrant(duplicate, out _).Should().BeFalse("AddAsync ném ⇒ giấy phép phải bị huỷ, không treo tới hết request");
        r.Db.Entry(duplicate).State.Should().Be(EntityState.Detached);
    }

    // ═══ minor 6: đường SaveChanges() ĐỒNG BỘ cũng ghi nhận khách sạn vừa INSERT và huỷ giấy phép ═════

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task LuuKhachSanBangSaveChangesDongBo_VanGhiNhanVaoSo_VaCapPhepDuoc(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = new TestHotelRoot { Name = "KS-dong-bo" };
        r.Db.Add(hotel);
        r.Db.SaveChanges();   // ĐỒNG BỘ

        r.Hotel.NewHotelWrites.WasInsertedIn(hotel.Id, tx.TransactionId).Should().BeTrue("SaveChanges() đồng bộ cũng phải ghi nhận khách sạn vừa INSERT");
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity { Name = "con-dong-bo" })).Should().NotThrowAsync();
        await r.Db.SaveChangesAsync();
        _rig.RawHotelRows().Should().Contain(x => x.HotelId == hotel.Id && x.Name == "con-dong-bo");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task SaveChangesDongBo_HuyGiayPhepSauKhiLuu_ThucTheKhacCungHotelIdBiChan(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);   // ghi nhận khách sạn bằng đường BẤT ĐỒNG BỘ — chỉ việc HUỶ giấy phép đi qua đường đồng bộ
        var child = new TestHotelEntity { Name = "con-dong-bo-2" };
        await r.Tax.AddForNewHotelAsync(hotel, child);
        r.Hotel.NewHotelWrites.TryGetGrant(child, out _).Should().BeTrue();

        r.Db.SaveChanges();   // ĐỒNG BỘ

        r.Hotel.NewHotelWrites.TryGetGrant(child, out _).Should().BeFalse("SaveChanges() đồng bộ cũng phải huỷ giấy phép đã dùng");
        r.Db.Add(new TestHotelEntity { Name = "lach-sau-dong-bo", HotelId = hotel.Id });
        FluentActions.Invoking(() => r.Db.SaveChanges()).Should().Throw<HotelAccessDeniedException>();
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "lach-sau-dong-bo");
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task ThamSoNull_NemArgumentNull(HotelContextKind kind)
    {
        var r = await RequestAsync(kind, HotelScopeRig.Dept1);
        await using var tx = await r.Db.Database.BeginTransactionAsync();
        var hotel = await SaveHotelAsync(r.Db);

        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(null!, new TestHotelEntity())).Should().ThrowAsync<ArgumentNullException>();
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, null!)).Should().ThrowAsync<ArgumentNullException>();
        await FluentActions.Awaiting(() => r.Tax.AddForNewHotelAsync(hotel, new TestHotelEntity(), new CancellationToken(true))).Should().ThrowAsync<OperationCanceledException>();
    }
}
