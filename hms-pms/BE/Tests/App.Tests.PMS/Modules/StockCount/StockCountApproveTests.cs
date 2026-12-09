using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Stock;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// HÀNH VI của K63 Duyệt / K64 Từ chối (F-12-06, A-132 DEV CHỐT 2, 3): người thứ hai (khác người lập, khác người gửi), phiếu qua ngày chỉ còn Từ chối, Duyệt ghi theo tồn đã hiện,
/// Duyệt dở dang giữ Chờ duyệt, Từ chối đã commit thì Duyệt sau nhận ERR-STATE, đặt ngưỡng CF-21 + kiểm NA-27 của #38 thấy phiếu chờ.
/// </summary>
public sealed class StockCountApproveTests : IDisposable
{
    private readonly StockCountRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Approve_NguoiLap_BiChan_CauNguoiLap()
    {
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);   // lập + gửi đều là Creator
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);

        var result = await _rig.Request(StockCountRig.Creator).Service.Approve(_rig.Approve(id));

        Assert.False(result.Status);
        Assert.Equal(StockCountRules.CodeApproverIsCreator, result.Data.ResultCode);
        Assert.Equal("Người duyệt phải khác người lập phiếu.", result.Message);
        Assert.Empty(_rig.Adjustments());
    }

    [Fact]
    public async Task Approve_NguoiGui_BiChan_CaTuChoi()
    {
        var id = _rig.Count(EStockCountStatus.PendingApproval, createdUser: StockCountRig.ThirdPerson, submittedUser: StockCountRig.SecondPerson, threshold: 0m);
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var service = _rig.Request(StockCountRig.SecondPerson).Service;

        var approve = await service.Approve(_rig.Approve(id));
        var reject = await service.Reject(_rig.Reject(id));

        Assert.Equal(StockCountRules.CodeApproverIsSubmitter, approve.Data.ResultCode);
        Assert.Equal("Người duyệt phải khác người gửi phiếu.", approve.Message);
        Assert.Equal(StockCountRules.CodeApproverIsSubmitter, reject.Data.ResultCode);
        Assert.Equal(EStockCountStatus.PendingApproval, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task Approve_NguoiThuHai_GhiTheoTonHienTai_DongKhoCuaNguoiDuyet_PhieuDaGhi()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 10m);
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 8m);
        var request = _rig.Request(StockCountRig.SecondPerson);

        var result = await request.Service.Approve(_rig.Approve(id));

        Assert.True(result.Status, result.Message + request.Errors);
        var movement = Assert.Single(_rig.Adjustments());
        Assert.Equal(-2m, movement.Quantity);
        Assert.Equal(StockCountRig.SecondPerson, movement.CreatedUser);        // R-12-06-12: CreatedUser = NGƯỜI DUYỆT
        var row = _rig.Read(id)!;
        Assert.Equal(EStockCountStatus.Posted, row.Status);
        Assert.Equal(StockCountRig.SecondPerson, row.ResolvedUser);
        Assert.Equal("Đã kiểm tra lại", row.ResolveNote);
        Assert.Contains(_rig.LogActions(), x => x.StartsWith("ApproveStockCount:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Approve_TonDaDoi_KhongMangTon_DongTonDaDoi_GiuChoDuyet_MangTonDaHienThiGhi()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 10m);
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 1, 2m);         // tồn hiện tại 8, lúc đếm 10
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 7m);

        var partial = await _rig.Request(StockCountRig.SecondPerson).Service.Approve(_rig.Approve(id, "approve-a"));

        Assert.True(partial.Status, partial.Message);
        Assert.Equal(1, partial.Data.StockChangedCount);
        Assert.Equal(EStockCountStatus.PendingApproval, _rig.Read(id)!.Status);   // R-12-06-15 kết cục thứ hai
        Assert.Null(_rig.Read(id)!.ResolvedUser);
        Assert.Empty(_rig.Adjustments());

        var shown = _rig.Approve(id, "approve-b");
        shown.Lines = [new StockCountExpectedStockItem { LineId = lineId, ExpectedStock = 8m }];
        var done = await _rig.Request(StockCountRig.SecondPerson).Service.Approve(shown);

        Assert.True(done.Status, done.Message);
        Assert.Equal(-1m, Assert.Single(_rig.Adjustments()).Quantity);         // 7 − 8
        Assert.Equal(10m, Assert.Single(_rig.Lines(id)).ExpectedStock);       // R-12-06-11: Duyệt KHÔNG đổi ExpectedStock
        Assert.Equal(EStockCountStatus.Posted, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task Approve_PhieuQuaNgay_BiChan_TuChoiVanDuoc_KhongGhiKho()
    {
        var id = _rig.Count(EStockCountStatus.PendingApproval, countDate: StockRig.Today.AddDays(-1), threshold: 0m);
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 4m);
        var service = _rig.Request(StockCountRig.SecondPerson).Service;

        var approve = await service.Approve(_rig.Approve(id));
        var reject = await service.Reject(_rig.Reject(id));

        Assert.Equal(StockCountRules.CodeApproveAfterDay, approve.Data.ResultCode);
        Assert.True(reject.Status, reject.Message);
        var row = _rig.Read(id)!;
        Assert.Equal(EStockCountStatus.Rejected, row.Status);
        Assert.Equal(StockCountRig.SecondPerson, row.ResolvedUser);
        Assert.Equal("Đếm sai, đếm lại", row.ResolveNote);
        Assert.Empty(_rig.Adjustments());
        Assert.Contains(_rig.LogActions(), x => x.StartsWith("RejectStockCount:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Approve_SauKhiDaTuChoi_ErrState_KhongChuyenVeDaGhi()
    {
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 4m);
        var staleApprove = _rig.Approve(id, "late-approve");
        await _rig.Request(StockCountRig.ThirdPerson).Service.Reject(_rig.Reject(id));

        var result = await _rig.Request(StockCountRig.SecondPerson).Service.Approve(staleApprove);

        Assert.False(result.Status);
        Assert.Equal(CommandRequestGuard.CodeErrState, result.Data.ResultCode);
        Assert.Equal(EStockCountStatus.Rejected, _rig.Read(id)!.Status);
        Assert.Empty(_rig.Adjustments());
    }

    [Theory]
    [InlineData(null, "Vui lòng nhập ghi chú.")]
    [InlineData("   ", "Vui lòng nhập ghi chú.")]
    public async Task Approve_ThieuGhiChu_TuChoi(string? note, string message)
    {
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);

        var result = await _rig.Request(StockCountRig.SecondPerson).Service.Approve(_rig.Approve(id, note: note));

        Assert.Equal(message, result.Message);
        Assert.Equal(EStockCountStatus.PendingApproval, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task GetById_NguoiXemLaNguoiLap_KhoaDuyet_KemCauHuongDan()
    {
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);

        var mine = await _rig.Request(StockCountRig.Creator).Service.GetById(id);
        var other = await _rig.Request(StockCountRig.SecondPerson).Service.GetById(id);

        Assert.False(mine.Data.CanResolve);
        Assert.Equal(StockCountRules.MsgSecondPersonGuide, mine.Data.ResolveBlockedMessage);
        Assert.True(other.Data.CanResolve);
        Assert.Null(other.Data.ResolveBlockedMessage);
    }

    [Fact]
    public async Task SetThreshold_TaoDong_NhacNguoiThuHai_TatThiTrong_SoLeBiChan()
    {
        var service = _rig.Request().Service;

        var on = await service.SetThreshold(new SetStockCountThresholdCommand { UseThreshold = true, Threshold = 500000m, RequestId = "t-1" });
        var off = await _rig.Request().Service.SetThreshold(new SetStockCountThresholdCommand { UseThreshold = false, Threshold = 1m, RequestId = "t-2" });
        var bad = await _rig.Request().Service.SetThreshold(new SetStockCountThresholdCommand { UseThreshold = true, Threshold = 1.5m, RequestId = "t-3" });
        var missing = await _rig.Request().Service.SetThreshold(new SetStockCountThresholdCommand { Threshold = 1m, RequestId = "t-4" });

        Assert.True(on.Status, on.Message);
        Assert.Equal(StockCountRules.MsgSecondPersonReminder, on.Data.Reminder);
        Assert.True(off.Status, off.Message);
        Assert.Null(off.Data.Threshold);
        Assert.Null(off.Data.Reminder);
        Assert.Equal(StockCountRules.MsgThresholdInvalid, bad.Message);
        Assert.False(missing.Status);                                        // UseThreshold bắt buộc (lessons #13)
        Assert.Equal(1, _rig.Stock.Base.Count("SELECT COUNT(*) FROM \"StockSetting\""));
        Assert.Null((await _rig.Request().Service.GetFormContext()).Data.Threshold);
        Assert.Equal(2, _rig.LogActions().Count(x => x.Contains("CountApprovalThreshold", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Approve_SoDemDoiTrongLucGhi_KhongGhiDong_GiuChoDuyet()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 10m);
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 8m, unitPrice: 1000m);
        var request = _rig.Request(StockCountRig.SecondPerson);
        request.CountLock.AfterLock = call =>
        {
            if (call == 2) _rig.Stock.Base.Execute($"UPDATE \"StockCountLine\" SET \"CountedQuantity\" = '1.0' WHERE \"Id\" = {lineId}");
        };

        var result = await request.Service.Approve(_rig.Approve(id));

        Assert.True(result.Status, result.Message + request.Errors);
        Assert.Equal(1, result.Data.NeedsReviewCount);
        Assert.Empty(_rig.Adjustments());
        Assert.Equal(EStockCountStatus.PendingApproval, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task NA27_KiemDongNgayCua38_ThayPhieuChoDuyet_VaPhieuNhapQuaNgay()
    {
        var pending = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        var oldDraft = _rig.Count(countDate: StockRig.Today.AddDays(-2));
        var todayDraft = _rig.Count();
        var check = new StockPendingCountNightAuditCheck(_rig.Stock.Request().Collector);

        var findings = await _rig.Stock.Request().Collector.PendingCountsAsync(StockRig.Today, CancellationToken.None);

        Assert.Equal("NA-27", check.Descriptor.CheckCode);
        Assert.Equal([pending, oldDraft], findings.Select(x => x.ObjectId!.Value).OrderBy(x => x).ToList());
        Assert.DoesNotContain(findings, x => x.ObjectId == todayDraft);
        Assert.Contains(findings, x => x.FixLink == "/main/stock-count/approve?id=" + pending);
    }
}
