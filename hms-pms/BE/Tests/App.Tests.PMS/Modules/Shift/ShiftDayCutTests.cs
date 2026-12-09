using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PTCore.Persistence.Sources;
using Xunit;
using ShiftDayCutEntity = App.Modules.PMS.Domain.ShiftDayCut;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// F-10-07 K36 (A-126): bên nhận EV-10 / EV-11 ghi <c>ShiftDayCut</c> — đúng MỘT dòng, nhận lặp không trùng, phong bì thiếu, khách sạn khác, lỗi không lan (A-123); báo cáo bàn giao chia theo ngày kinh doanh
/// và mốc bị Mở lại ngày (kể cả sau khi ca đóng) biến mất (R-10-05-20, 21). Mỗi nhánh có đột biến chứng minh (bài học #3, #29).
/// </summary>
public sealed class ShiftDayCutTests : IDisposable
{
    private static readonly DateTime ClosedAt = new(2026, 1, 2, 23, 15, 0);

    private readonly ShiftDayCutRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task EV10_GhiDungMotDong_DungCotTuPhongBi_KhongSuaCaNao()
    {
        var shiftId = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Open, "2026-01-02 08:00:00");
        var (recorder, log, db) = _rig.Recorder();

        await new ShiftDayClosedHandler(recorder).HandleAsync(new NightAuditClosedEvent(1, 41, new DateTime(2026, 1, 2), 3, 1, ClosedAt, ShiftDayCutRig.Manager));

        var row = await db.Set<ShiftDayCutEntity>().AsNoTracking().SingleAsync();
        row.Should().BeEquivalentTo(new
        {
            HotelId = 1, NightAuditLogId = 41, Action = ENightAuditAction.Close, BusinessDate = (DateTime?)new DateTime(2026, 1, 2), CutAt = ClosedAt,
            CutByUserId = (int?)ShiftDayCutRig.Manager, EventId = "EV-10:1:41", CreatedDate = ShiftDayCutRig.Received,
        });
        log.Entries.Should().NotContain(x => x.Level >= LogLevel.Warning);
        _rig.Shift.Base.Count($"SELECT COUNT(*) FROM \"Shift\" WHERE Id = {shiftId} AND UpdatedDate IS NULL AND Status = 0").Should().Be(1);   // R-10-07-5: không sửa Shift
    }

    [Fact]
    public async Task NhanLap_CungSuKienHoacCungMaDong_KhongGhiDongThuHai()
    {
        var (recorder, _, _) = _rig.Recorder();
        var closed = new NightAuditClosedEvent(1, 41, new DateTime(2026, 1, 2), 0, 0, ClosedAt, ShiftDayCutRig.Manager);

        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(closed))).Should().Be(ShiftDayCutOutcome.Written);
        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(closed))).Should().Be(ShiftDayCutOutcome.Duplicate);
        // cùng (HotelId, NightAuditLogId) nhưng khác EventId ⇒ vẫn là lặp (R-10-07-3)
        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(closed) with { EventId = "khac" })).Should().Be(ShiftDayCutOutcome.Duplicate);

        _rig.Cuts().Should().Be(1);
    }

    [Fact]
    public async Task EV11_GhiThemReopen_GiuNguyenClose()
    {
        var (recorder, _, db) = _rig.Recorder();
        await new ShiftDayClosedHandler(recorder).HandleAsync(new NightAuditClosedEvent(1, 41, new DateTime(2026, 1, 2), 0, 0, ClosedAt, ShiftDayCutRig.Manager));
        await new ShiftDayReopenedHandler(recorder).HandleAsync(new NightAuditReopenedEvent(1, 42, new DateTime(2026, 1, 2), ClosedAt.AddHours(1), ShiftDayCutRig.Owner));

        var rows = await db.Set<ShiftDayCutEntity>().AsNoTracking().OrderBy(x => x.NightAuditLogId).ToListAsync();
        rows.Select(x => (x.NightAuditLogId, x.Action, x.EventId)).Should().Equal((41, ENightAuditAction.Close, "EV-10:1:41"), (42, ENightAuditAction.Reopen, "EV-11:1:42"));
        rows[1].CutByUserId.Should().Be(ShiftDayCutRig.Owner);
    }

    [Fact]
    public async Task PhongBiThieuMaDongHoacThoiDiem_KhongGhi_LogLoiKemEventId_ThieuNguoiHoacNgay_VanGhiCotTrong()
    {
        var (recorder, log, db) = _rig.Recorder();

        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(new NightAuditClosedEvent(1, 0, new DateTime(2026, 1, 2), 0, 0, ClosedAt, 5)))).Should().Be(ShiftDayCutOutcome.Invalid);
        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(new NightAuditClosedEvent(1, 43, new DateTime(2026, 1, 2), 0, 0, default, 5)))).Should().Be(ShiftDayCutOutcome.Invalid);
        _rig.Cuts().Should().Be(0);
        log.Entries.Where(x => x.Level == LogLevel.Error).Select(x => x.Message).Should().HaveCount(2)
            .And.Contain(m => m.Contains("EV-10:1:0", StringComparison.Ordinal) && m.Contains(ShiftDayCutRules.EnvelopeInvalidCode, StringComparison.Ordinal))
            .And.Contain(m => m.Contains("EV-10:1:43", StringComparison.Ordinal) && m.Contains("CutAt", StringComparison.Ordinal));

        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(new NightAuditClosedEvent(1, 44, default, 0, 0, ClosedAt, 0)))).Should().Be(ShiftDayCutOutcome.Written);
        var row = await db.Set<ShiftDayCutEntity>().AsNoTracking().SingleAsync();
        row.CutByUserId.Should().BeNull();
        row.BusinessDate.Should().BeNull();
    }

    [Fact]
    public async Task SuKienCuaKhachSanKhac_KhongGhi_KhongNem()
    {
        var (recorder, log, _) = _rig.Recorder();

        (await recorder.RecordAsync(ShiftDayCutRules.FromClosed(new NightAuditClosedEvent(2, 41, new DateTime(2026, 1, 2), 0, 0, ClosedAt, 5)))).Should().Be(ShiftDayCutOutcome.HotelMismatch);

        _rig.Cuts().Should().Be(0);
        log.Entries.Should().Contain(x => x.Level == LogLevel.Error && x.Message.Contains(ShiftDayCutRules.HotelMismatchCode, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoiGhi_KhongNem_BenNhanDungSauVanDuocGoi()
    {
        var (recorder, log, _) = _rig.Recorder();
        _rig.Shift.Base.Execute("DROP TABLE \"ShiftDayCut\"");   // lỗi kỹ thuật thật ở CSDL
        var after = new List<int>();
        var services = new ServiceCollection();
        services.AddScoped<IEventHandler<NightAuditClosedEvent>>(_ => new ShiftDayClosedHandler(recorder));
        services.AddScoped<IEventHandler<NightAuditClosedEvent>>(_ => new CallbackHandler(e => after.Add(e.NightAuditLogId)));
        var publisher = new InProcessEventPublisher(services.BuildServiceProvider(), new ListLogger<InProcessEventPublisher>());

        var act = () => publisher.PublishAsync(new NightAuditClosedEvent(1, 41, new DateTime(2026, 1, 2), 0, 0, ClosedAt, 5));

        await act.Should().NotThrowAsync();   // A-123 / A-126 mục 3: đóng ngày đã commit — lỗi bên nhận không lan
        after.Should().Equal(41);   // bên nhận đứng sau (vd Buồng phòng) vẫn chạy
        log.Entries.Should().Contain(x => x.Level == LogLevel.Error && x.Exception != null && x.Message.Contains("EV-10:1:41", StringComparison.Ordinal));
    }

    [Fact]
    public async Task HaiLuotCungSuKien_LuotThuaVoChiMuc_CoiNhuDaXuLy_KhongDeDongChuaLuu()
    {
        _rig.SeedCut(41, ENightAuditAction.Close, "2026-01-02 23:15:00");   // lượt kia đã ghi
        var cache = new MemoryCache(new MemoryCacheOptions());
        var (recorder, log, db) = _rig.Recorder(dayCuts: (context, hotel) => new LateSeeingDayCutRepository(context, cache, hotel));

        var outcome = await recorder.RecordAsync(ShiftDayCutRules.FromClosed(new NightAuditClosedEvent(1, 41, new DateTime(2026, 1, 2), 0, 0, ClosedAt, 5)));

        outcome.Should().Be(ShiftDayCutOutcome.Duplicate);
        _rig.Cuts().Should().Be(1);
        db.ChangeTracker.Entries<ShiftDayCutEntity>().Should().BeEmpty();   // dòng vỡ chỉ mục đã tách khỏi bộ theo dõi
        log.Entries.Should().NotContain(x => x.Level == LogLevel.Error);
    }

    [Fact]
    public void DangKyThat_HaiBenNhan_TruocBuongPhong_VaBoGhiMocTheoVaiTro()
    {
        var services = new ServiceCollection().AddPmsModule();

        services.Where(d => d.ServiceType == typeof(IEventHandler<NightAuditReopenedEvent>)).Select(d => d.ImplementationType).Should().Contain(typeof(ShiftDayReopenedHandler));
        // Kiểu THẬT của từng bên nhận EV-10 theo thứ tự đăng ký (= thứ tự InProcessEventPublisher gọi): đăng ký thường lấy ImplementationType; AddRoleService (nhà máy) lấy từ bản ghi
        // RoleServiceRegistration mà nó thêm NGAY TRƯỚC nhà máy — không suy từ «null».
        var list = services.ToList();
        Type? ImplOf(int i) => list[i].ImplementationType
            ?? (i > 0 && list[i - 1].ImplementationInstance is RoleServiceRegistration r && r.ServiceType == list[i].ServiceType ? r.ImplementationType : null);
        var order = Enumerable.Range(0, list.Count).Where(i => list[i].ServiceType == typeof(IEventHandler<NightAuditClosedEvent>)).Select(ImplOf).ToList();
        order.Should().NotContainNulls().And.Contain(typeof(ShiftDayClosedHandler)).And.Contain(typeof(HousekeepingDayClosedHandler));
        order.IndexOf(typeof(ShiftDayClosedHandler)).Should().BeLessThan(order.IndexOf(typeof(HousekeepingDayClosedHandler)));   // Ca ghi mốc TRƯỚC Buồng phòng
        services.Should().Contain(d => d.ServiceType == typeof(ShiftDayCutRecorder) && d.ImplementationFactory != null);   // AddRoleService (ITransactionExecutor theo vai trò)
    }

    [Fact]
    public async Task BaoCao_ChiaTheoNgayKinhDoanh_VaMocDongNgay_MocBiMoLaiSauKhiCaDongCungBienMat()
    {
        var shiftId = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Closed, "2026-01-01 08:00:00", "2026-01-03 08:00:00", opening: 0m, expected: 300m, counted: 300m, difference: 0m);
        _rig.SeedTransaction(shiftId, -100m, "2026-01-01 00:00:00", "2026-01-01 09:00:00", ShiftDayCutRig.Owner);
        _rig.SeedTransaction(shiftId, -200m, "2026-01-02 00:00:00", "2026-01-02 09:00:00", ShiftDayCutRig.Owner);
        _rig.SeedTransaction(shiftId, 50m, "2026-01-02 00:00:00", "2026-01-02 10:00:00", ShiftDayCutRig.Owner, isCash: false);
        _rig.SeedCut(10, ENightAuditAction.Close, "2026-01-01 23:00:00", "2026-01-01 00:00:00");
        _rig.SeedCut(12, ENightAuditAction.Close, "2026-01-02 23:00:00", "2026-01-02 00:00:00");
        _rig.SeedCut(13, ENightAuditAction.Reopen, "2026-01-03 10:00:00", "2026-01-02 00:00:00");   // Mở lại ngày SAU khi ca đã đóng
        _rig.SeedCut(9, ENightAuditAction.Close, "2025-12-31 23:00:00", "2025-12-31 00:00:00");     // trước ca — không thuộc ca

        var report = (await _rig.Shift.Request(ShiftDayCutRig.Manager).Service.GetById(shiftId)).Data;

        report.Days.Select(x => (x.Date, x.CashIn, x.NonCashOut)).Should().Equal((new DateTime(2026, 1, 1), 100m, 0m), (new DateTime(2026, 1, 2), 200m, 50m));
        report.DayCuts.Select(x => x.BusinessDate).Should().Equal(new DateTime(2026, 1, 1));   // #12 bị #13 Mở lại ⇒ biến mất (R-10-05-21)
    }

    [Fact]
    public async Task BaoCao_CloseReopenCloseXenKeTrongCa_VaReopenSauKhiCaDong_DongLienSauDocDuTran()
    {
        // Trong ca: Close #20 → Reopen #21 → Close #22; SAU khi ca đóng: Reopen #23, Close #24. Dòng liền sau của #22 là #23 (dòng thứ 3 sau #20) ⇒ phải đọc tới trần 2 × số mốc Close (= 4);
        // trần chỉ bằng số mốc (= 2) thì #22 bị hiện sai (đột biến M6).
        var shiftId = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Closed, "2026-01-01 08:00:00", "2026-01-03 08:00:00", opening: 0m, expected: 0m, counted: 0m, difference: 0m);
        _rig.SeedCut(20, ENightAuditAction.Close, "2026-01-01 23:00:00", "2026-01-01 00:00:00");
        _rig.SeedCut(21, ENightAuditAction.Reopen, "2026-01-02 01:00:00", "2026-01-01 00:00:00");
        _rig.SeedCut(22, ENightAuditAction.Close, "2026-01-02 02:00:00", "2026-01-01 00:00:00");
        _rig.SeedCut(23, ENightAuditAction.Reopen, "2026-01-03 09:00:00", "2026-01-01 00:00:00");
        _rig.SeedCut(24, ENightAuditAction.Close, "2026-01-03 10:00:00", "2026-01-01 00:00:00");
        _rig.SeedCut(30, ENightAuditAction.Close, "2026-01-02 03:00:00", "2026-01-02 00:00:00", hotelId: 2);   // khách sạn khác — không thấy

        var report = (await _rig.Shift.Request(ShiftDayCutRig.Manager).Service.GetById(shiftId)).Data;

        report.DayCuts.Should().BeEmpty();
    }

    [Fact]
    public async Task BaoCao_ChuCaCuaCaChuaDong_KhongThayMocVaKhoiNgay_DemMuA108()
    {
        var shiftId = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Open, "2026-01-01 08:00:00");
        _rig.SeedTransaction(shiftId, -100m, "2026-01-01 00:00:00", "2026-01-01 09:00:00", ShiftDayCutRig.Owner);
        _rig.SeedCut(10, ENightAuditAction.Close, "2026-01-01 23:00:00", "2026-01-01 00:00:00");

        var mine = (await _rig.Shift.Request(ShiftDayCutRig.Owner).Service.GetById(shiftId)).Data;
        var manager = (await _rig.Shift.Request(ShiftDayCutRig.Manager).Service.GetById(shiftId)).Data;

        mine.NumbersHidden.Should().BeTrue();
        mine.Days.Should().BeEmpty();
        mine.DayCuts.Should().BeEmpty();
        manager.DayCuts.Should().ContainSingle();
    }

    /// <summary>Giả lập lượt thua của hai lượt cùng sự kiện: lần tra đầu «chưa thấy» (lượt kia chưa commit) ⇒ INSERT vỡ chỉ mục duy nhất.</summary>
    private sealed class LateSeeingDayCutRepository(DbContext context, IMemoryCache cache, App.Modules.PMS.Domain.HotelScope.IHotelContext hotel) : ShiftDayCutRepository(context, cache, hotel)
    {
        private int _calls;

        public override Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<ShiftDayCutEntity, bool>> predicate, CancellationToken cancellationToken = default)
            => ++_calls == 1 ? Task.FromResult(false) : base.AnyAsync(predicate, cancellationToken);
    }

    private sealed class CallbackHandler(Action<NightAuditClosedEvent> callback) : IEventHandler<NightAuditClosedEvent>
    {
        public Task HandleAsync(NightAuditClosedEvent @event, CancellationToken ct = default)
        {
            callback(@event);
            return Task.CompletedTask;
        }
    }
}
