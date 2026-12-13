using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// HÀNH VI của bốn kiểm GATE-05 + kiểm GATE-06 của MOD-12 (F-12-05 R-12-05-25…35) và tab Kiểm toàn vẹn kho (R-12-05-38): đối soát PHÁT HIỆN lệch (A-118 DEV CHỐT 5).
/// </summary>
public sealed class StockIntegrityTests : IDisposable
{
    private readonly StockRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static NightAuditCheckContext Close(DateTime day, DateTime? lastCloseAt = null) => new()
    {
        HotelId = 1, Gate = NightAuditGate.Close, Mode = NightAuditCheckMode.Preview, Operation = ENightAuditAction.Close, BusinessDate = day, Now = day.AddHours(23), LastCloseAt = lastCloseAt,
    };

    [Fact]
    public async Task NA28_TonAmMotKho_DuTongCacKhoKhongAm_VanBao()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 5m);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 3m);
        var check = new StockNegativeNightAuditCheck(_rig.Request().Collector);

        var result = await check.RunAsync(Close(StockRig.Today), CancellationToken.None);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(StockIntegrityCollector.IssueNegative, issue.IssueCode);
        Assert.Equal(NightAuditIssueLevel.Warning, issue.Level);
        Assert.Contains("Quầy bar", issue.Message, StringComparison.Ordinal);
        Assert.Equal($"/main/stock?productId={_rig.Beer}&warehouseId={_rig.Bar}", issue.FixLink);   // Id, không gửi Mã (Mã có dấu cách / Unicode mất nút ở FE — review m5)
    }

    [Fact]
    public async Task NA28_TonBangKhong_KhongVuong_SanPhamKhongTheoDoi_KhongTinh()
    {
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 3m);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 3m);
        _rig.Movement(_rig.Untracked, _rig.Bar, 1, 3m);

        var result = await new StockNegativeNightAuditCheck(_rig.Request().Collector).RunAsync(Close(StockRig.Today), CancellationToken.None);

        Assert.Empty(result.Issues);
    }

    [Fact]
    public async Task NA29_DongBanThieuDongKho_PhatHien_DuDongKho_Dat()
    {
        var missing = _rig.Transaction();
        _rig.Item(missing, _rig.Beer, 2m, _rig.Main);
        var ok = _rig.Transaction();
        var okItem = _rig.Item(ok, _rig.Peanut, 1m, _rig.Main);
        _rig.Movement(_rig.Peanut, _rig.Main, 1, 1m, referenceItemId: okItem);

        var result = await new StockTransactionMismatchNightAuditCheck(_rig.Request().Collector).RunAsync(Close(StockRig.Today), CancellationToken.None);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(StockIntegrityCollector.IssueMismatch, issue.IssueCode);
        Assert.Contains("thiếu dòng kho", issue.Message, StringComparison.Ordinal);
        Assert.Equal(StockRig.ActorId, issue.ActorUser);
    }

    [Fact]
    public async Task NA29_DongKhoLechSoLuongHoacKho_PhatHien()
    {
        var tx = _rig.Transaction();
        var item = _rig.Item(tx, _rig.Beer, 2m, _rig.Main);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 2m, referenceItemId: item);   // sai kho

        var findings = await _rig.Request().Collector.TransactionMismatchAsync(StockRig.Today, CancellationToken.None);

        Assert.Contains("lệch", Assert.Single(findings).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NA29_DongKhoTuSinhMatNguon_PhatHien()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 1, 2m, referenceItemId: 987654);

        var findings = await _rig.Request().Collector.TransactionMismatchAsync(StockRig.Today, CancellationToken.None);

        Assert.Contains("không còn", Assert.Single(findings).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NA29_GiaoDichDaHuy_ThieuDongDoiUng_PhatHien()
    {
        var tx = _rig.Transaction(page: StockRules.CancelledPage);
        var item = _rig.Item(tx, _rig.Beer, 2m, _rig.Main);
        _rig.Movement(_rig.Beer, _rig.Main, 1, 2m, referenceItemId: item);

        var findings = await _rig.Request().Collector.TransactionMismatchAsync(StockRig.Today, CancellationToken.None);

        Assert.Contains("đối ứng", Assert.Single(findings).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GATE06_DemDongTuNgayMoi_TruCapHuyHaiDau()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 1, 2m, referenceItemId: 55);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 2m, referenceItemId: 55);   // cặp huỷ ⇒ không tính
        _rig.Movement(_rig.Beer, _rig.Main, 0, 7m);                         // nhập kho ngày mới ⇒ tính
        _rig.Movement(_rig.Beer, _rig.Main, 0, 7m, date: StockRig.Today.AddDays(-1));   // trước FromDate ⇒ không chặn
        var check = new StockNewDayReopenCheck(_rig.Request().Collector);

        var result = await check.RunAsync(new NightAuditCheckContext { HotelId = 1, Gate = NightAuditGate.Reopen, BusinessDate = StockRig.Today }, CancellationToken.None);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(StockIntegrityCollector.IssueNewDay, issue.IssueCode);
        Assert.Equal(NightAuditIssueLevel.Block, issue.Level);
        Assert.StartsWith("Kho đã có 1 dòng", issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GATE06_KhongCoDongNgayMoi_Dat()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 7m, date: StockRig.Today.AddDays(-1));

        var result = await new StockNewDayReopenCheck(_rig.Request().Collector).RunAsync(new NightAuditCheckContext { HotelId = 1, Gate = NightAuditGate.Reopen, BusinessDate = StockRig.Today }, CancellationToken.None);

        Assert.Empty(result.Issues);
    }

    [Fact]
    public async Task NA21_DongNgayTuongLai_Bao_TruCapHuy_VaDongGhiSauLanDong()
    {
        var tomorrow = StockRig.Today.AddDays(1);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, date: tomorrow);
        _rig.Movement(_rig.Beer, _rig.Main, 1, 2m, date: tomorrow, referenceItemId: 77);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 2m, date: tomorrow, referenceItemId: 77);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, date: StockRig.Today.AddDays(-2), createdDate: "2026-11-21 08:00:00");

        var result = await new StockWrongDateNightAuditCheck(_rig.Request().Collector).RunAsync(Close(StockRig.Today, lastCloseAt: StockRig.Today.AddHours(1)), CancellationToken.None);

        Assert.Equal(2, result.Issues.Count);
        Assert.All(result.Issues, x => Assert.Equal(NightAuditIssueLevel.ReasonWarning, x.Level));
    }

    [Fact]
    public async Task NA21_RaSoat_NgayDaDongSoVoiLanDongCuaNgayDo_NgayHeThongNhuDongNgay()
    {
        var today = StockRig.Today;
        var yesterday = today.AddDays(-1);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, date: yesterday, createdDate: "2026-11-21 08:00:00");   // ghi sau khi đã đóng hôm qua
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, date: yesterday, createdDate: "2026-11-20 10:00:00");   // ghi trong ngày: không vướng
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, date: today.AddDays(1));                                // ngày tương lai
        var check = new StockWrongDateNightAuditCheck(_rig.Request().Collector);
        var closedYesterday = yesterday.AddHours(23);

        NightAuditCheckContext Scan(DateTime day, DateTime? closedAt) => new()
        {
            HotelId = 1, Gate = NightAuditGate.Close, Mode = NightAuditCheckMode.Scan, Operation = ENightAuditAction.Close, BusinessDate = day, Now = today.AddHours(9), LastCloseAt = closedYesterday,
            LatestOpenClose = closedAt is { } at ? new NightAuditLog { CreatedDate = at } : null, SystemDate = today, ScanToDate = today,
        };

        var closed = await check.RunAsync(Scan(yesterday, closedYesterday), CancellationToken.None);
        var current = await check.RunAsync(Scan(today, null), CancellationToken.None);
        var skipped = await check.RunAsync(Scan(today.AddDays(-5), null), CancellationToken.None);

        Assert.True(check.SupportsScan);
        Assert.Contains("nhưng ghi sau lần đóng ngày", Assert.Single(closed.Issues).Message);
        Assert.Equal(2, current.Issues.Count);   // dòng tương lai (báo ở ngày cuối khoảng) + dòng lùi ngày ghi sau lần đóng gần nhất
        Assert.Empty(skipped.Issues);            // ngày đã qua không có dòng đóng: không có mốc để so
    }

    [Fact]
    public async Task NA27_PhieuChoDuyet_HoacNhapLapTruocNgay_Bao()
    {
        _rig.Base.SeedRaw("StockCount", ("HotelId", 1), ("WarehouseId", _rig.Main), ("Status", 1), ("CountDate", StockRig.Text(StockRig.Today.AddDays(-5))), ("Reason", "Kiểm cuối tháng"),
            ("CreatedDate", "2026-11-16 08:00:00"), ("CreatedUser", 9));
        _rig.Base.SeedRaw("StockCount", ("HotelId", 1), ("WarehouseId", _rig.Main), ("Status", 0), ("CountDate", StockRig.Text(StockRig.Today)), ("Reason", "Nháp hôm nay"),
            ("CreatedDate", "2026-11-21 08:00:00"), ("CreatedUser", 9));

        var result = await new StockPendingCountNightAuditCheck(_rig.Request().Collector).RunAsync(Close(StockRig.Today), CancellationToken.None);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(StockIntegrityCollector.IssuePendingCount, issue.IssueCode);
        Assert.Equal(9, issue.ActorUser);
    }

    [Fact]
    public async Task TabKiemToanVen_ChayLaiDungBoThu_LocMaKiem_KhongCat200()
    {
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 3m);
        var service = _rig.Request().Service;

        var all = await service.SearchIntegrity(new StockIntegritySearchCommand { PageIndex = 1, PageSize = 50 });
        var only = await service.SearchIntegrity(new StockIntegritySearchCommand { CheckCode = "na-28" });
        var future = await service.SearchIntegrity(new StockIntegritySearchCommand { Date = DateOnly.FromDateTime(StockRig.Today.AddDays(1)) });

        Assert.True(all.Status, all.Message);
        Assert.Equal(StockIntegrityCollector.CheckNegative, Assert.Single(all.Data).CheckCode);
        Assert.Single(only.Data);
        Assert.False(future.Status);
    }

    [Fact]
    public async Task TabKiemToanVen_KhachSanChuaCoNgayHeThong_KhongChay()
    {
        var result = await _rig.Request(StockRig.Dept2).Service.SearchIntegrity(new StockIntegritySearchCommand());

        Assert.False(result.Status);
        Assert.Equal(StockTransferRules.MsgNoSystemDate, result.Message);
    }

    [Fact]
    public void BonKiem_DangKyDungMaKiemVaModule()
    {
        var collector = _rig.Request().Collector;
        INightAuditCheck[] checks = [new StockWrongDateNightAuditCheck(collector), new StockPendingCountNightAuditCheck(collector), new StockNegativeNightAuditCheck(collector), new StockTransactionMismatchNightAuditCheck(collector)];

        Assert.Equal(["NA-21", "NA-27", "NA-28", "NA-29"], checks.Select(x => x.Descriptor.CheckCode));
        Assert.All(checks, x => Assert.Equal(("MOD-12", NightAuditGate.Close), (x.Descriptor.Module, x.Descriptor.Gate)));
        Assert.All(checks.Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)), pair => Assert.Contains(pair, NightAuditRules.RequiredClosePairs));
    }
}
