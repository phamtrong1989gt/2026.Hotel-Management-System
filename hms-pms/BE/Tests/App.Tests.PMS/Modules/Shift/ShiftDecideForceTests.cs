using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Hành vi K29 Duyệt, K30 Từ chối (F-10-03) và K31 Đóng cưỡng bức (F-10-04): người thứ hai, tính lại kỳ vọng, EV-14, không đè dấu đếm.</summary>
public sealed class ShiftDecideForceTests : IDisposable
{
    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Ca của <see cref="ShiftRig.Owner"/> mở 100, đếm 40, ngưỡng 10 ⇒ yêu cầu chờ duyệt (chênh lệch -60).</summary>
    private async Task<(int ShiftId, int RequestId)> PendingAsync()
    {
        _rig.SetSetting(1, threshold: 10m);
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 100m);
        await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 40m, RequestId = "v1" });
        var close = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 40m, ExpectedCashSeen = 100m, DifferenceReason = "Mất tiền", RequestId = "c1" });
        close.Data.NeedsApproval.Should().BeTrue();
        return (shiftId, close.Data.CloseRequestId!.Value);
    }

    private static DecideShiftCloseRequestCommand Decide(int requestId, string note = "Đã kiểm", string id = "d1") => new() { CloseRequestId = requestId, DecisionNote = note, RequestId = id };

    [Fact]
    public async Task Duyet_NguoiThuHai_CaClosed_ClosedByBangApprovedBy_NguongTheoYeuCau_EV14()
    {
        var (shiftId, requestId) = await PendingAsync();
        _rig.SetSettingThreshold(1, 999m);   // đổi CF-05 sau lúc gửi KHÔNG đổi quyết định (R-10-03-11)
        var request = _rig.Request(ShiftRig.Manager);

        var response = await request.Service.Approve(Decide(requestId));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Rows($"SELECT Status, CloseKind, ClosedByUserId, ApprovedByUserId, CAST(ExpectedCash AS REAL), CAST(CountedCash AS REAL), CAST(Difference AS REAL), CAST(ThresholdAtClose AS REAL), ThresholdAtCloseSet, CAST(FirstCountedCash AS REAL) FROM \"Shift\" WHERE Id = {shiftId}")
            .Should().Equal($"1|0|{ShiftRig.Manager}|{ShiftRig.Manager}|100|40|-60|10|1|40");
        _rig.Base.Rows("SELECT Status, DecisionNote, UpdatedUser FROM \"ShiftCloseRequest\"").Should().Equal($"1|Đã kiểm|{ShiftRig.Manager}");
        request.Events.Events.Should().ContainSingle().Which.InTransaction.Should().BeTrue();
        request.Events.Events[0].Event.ApprovedByUserId.Should().Be(ShiftRig.Manager);
    }

    [Fact]
    public async Task Duyet_ChinhChuCa_SameUser_KhongLuuRequestId_KhongDoiGi()
    {
        var (shiftId, requestId) = await PendingAsync();

        var response = await _rig.Request(ShiftRig.Owner).Service.Approve(Decide(requestId));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("SAME_USER");
        response.Message.Should().Be("Người duyệt phải khác người đóng ca.");
        _rig.Base.Rows($"SELECT Status FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2");
        _rig.Base.Rows("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'd1'").Should().Equal("0");
    }

    [Fact]
    public async Task Duyet_ThieuGhiChu_LoiTheoO_VaSoLieuDoi_ErrState_YeuCauGiuPending()
    {
        var (shiftId, requestId) = await PendingAsync();
        var noNote = await _rig.Request(ShiftRig.Manager).Service.Approve(Decide(requestId, "   "));
        noNote.Field.Should().Be("DecisionNote");
        noNote.Message.Should().Be("Vui lòng nhập ghi chú duyệt.");

        _rig.Transaction(shiftId, -5_000m);   // kỳ vọng đổi sau lúc gửi yêu cầu
        var stale = await _rig.Request(ShiftRig.Manager).Service.Approve(Decide(requestId, id: "d2"));

        stale.Data.ResultCode.Should().Be("ERR-STATE");
        stale.Message.Should().Be("Số liệu của ca đã thay đổi so với yêu cầu; chủ ca cần rút yêu cầu và đếm lại.");
        _rig.Base.Rows("SELECT Status FROM \"ShiftCloseRequest\"").Should().Equal("0");
        _rig.Base.Rows($"SELECT Status FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2");
    }

    [Fact]
    public async Task NgayHeThong_YeuCauChoDuyet_GhiLucGuiVaLucDuyet_MocGioThatGiuNguyen()
    {
        _rig.SetSystemDate("2026-12-01");
        var (shiftId, requestId) = await PendingAsync();
        _rig.Base.Rows("SELECT substr(BusinessDate, 1, 10), DecidedBusinessDate IS NULL FROM \"ShiftCloseRequest\"").Should().Equal("2026-12-01|1");
        _rig.Base.Rows($"SELECT substr(FirstCountedBusinessDate, 1, 10) FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2026-12-01");
        (await _rig.Request(ShiftRig.Owner).Service.GetCurrent()).Data.RequestBusinessDate.Should().Be(new DateTime(2026, 12, 1), "phiếu chờ của chủ ca trả ngày hệ thống lúc gửi");

        _rig.SetSystemDate("2026-12-02");
        (await _rig.Request(ShiftRig.Manager).Service.Approve(Decide(requestId))).Status.Should().BeTrue();

        _rig.Base.Rows("SELECT substr(BusinessDate, 1, 10), substr(DecidedBusinessDate, 1, 10) FROM \"ShiftCloseRequest\"").Should().Equal("2026-12-01|2026-12-02");
        _rig.Base.Rows($"SELECT substr(ClosedBusinessDate, 1, 10), substr(FirstCountedBusinessDate, 1, 10) FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2026-12-02|2026-12-01");
        var dto = (await _rig.Request(ShiftRig.Manager).Service.GetCloseRequestById(requestId)).Data;
        (dto.BusinessDate, dto.DecidedBusinessDate, dto.OpenedBusinessDate).Should().Be((new DateTime(2026, 12, 1), new DateTime(2026, 12, 2), new DateTime(2026, 12, 1)));
    }

    [Fact]
    public async Task NgayHeThong_TuChoiYeuCau_GhiNgayQuyetDinh()
    {
        _rig.SetSystemDate("2026-12-01");
        var (_, requestId) = await PendingAsync();
        _rig.SetSystemDate("2026-12-03");

        (await _rig.Request(ShiftRig.Manager).Service.Reject(Decide(requestId, "Đếm lại"))).Status.Should().BeTrue();

        _rig.Base.Rows("SELECT substr(BusinessDate, 1, 10), substr(DecidedBusinessDate, 1, 10) FROM \"ShiftCloseRequest\"").Should().Equal("2026-12-01|2026-12-03");
    }

    [Fact]
    public async Task TuChoi_CaVeOpen_YeuCauRejected_KhongEV14_VaDuyetLaiErrState()
    {
        var (shiftId, requestId) = await PendingAsync();
        var request = _rig.Request(ShiftRig.Manager);

        var response = await request.Service.Reject(Decide(requestId, "Đếm lại"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Rows($"SELECT Status FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("0");
        _rig.Base.Rows("SELECT Status, DecisionNote FROM \"ShiftCloseRequest\"").Should().Equal("2|Đếm lại");
        request.Events.Events.Should().BeEmpty();

        var again = await _rig.Request(ShiftRig.Manager).Service.Approve(Decide(requestId, id: "d2"));
        again.Data.ResultCode.Should().Be("ERR-STATE", "yêu cầu đã được quyết (R-10-03-7)");
    }

    [Fact]
    public async Task DongCuongBuc_CaCuaChinhMinh_VaCaChoDuyet_BiChan()
    {
        var own = await _rig.OpenAsync(ShiftRig.Owner, 100m);
        var mine = await _rig.Request(ShiftRig.Owner).Service.ForceClose(new ForceCloseShiftCommand { ShiftId = own, CountedCash = 100m, ExpectedCashSeen = 100m, ForceReason = "x", RequestId = "f0" });
        mine.Data.ResultCode.Should().Be("OWN_SHIFT_BLOCKED");
        mine.Message.Should().Be("Không đóng cưỡng bức ca của chính bạn, hãy dùng chức năng Đóng ca.");

        var (pendingShift, _) = await PendingAsync2();
        var pending = await _rig.Request(ShiftRig.Manager).Service.ForceClose(new ForceCloseShiftCommand { ShiftId = pendingShift, CountedCash = 40m, ExpectedCashSeen = 100m, ForceReason = "x", RequestId = "f1" });
        pending.Data.ResultCode.Should().Be("PENDING_CLOSE_BLOCKED");
        _rig.ShiftsWithStatus(1).Should().Be(0);
    }

    private async Task<(int ShiftId, int RequestId)> PendingAsync2()
    {
        _rig.SetSetting(1, threshold: 10m);
        var shiftId = await _rig.OpenAsync(ShiftRig.OtherOwner, 100m);
        await _rig.Request(ShiftRig.OtherOwner).Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 40m, RequestId = "pv" });
        var close = await _rig.Request(ShiftRig.OtherOwner).Service.Close(new CloseShiftCommand { CountedCash = 40m, ExpectedCashSeen = 100m, DifferenceReason = "x", RequestId = "pc" });
        return (shiftId, close.Data.CloseRequestId!.Value);
    }

    [Fact]
    public async Task DongCuongBuc_XemKhongGhiDauDem_DongKhongNguong_LyDo_FirstCountedChiKhiTrong_EV14()
    {
        _rig.SetSetting(1, threshold: 1m);   // KHÔNG áp CF-05 (R-10-04-9)
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 100m);
        var manager = _rig.Request(ShiftRig.Manager);

        var view = await manager.Service.ForceViewDifference(new ShiftViewDifferenceCommand { ShiftId = shiftId, CountedCash = 40m, RequestId = "fv" });
        view.Data.ExpectedCash.Should().Be(100m);
        _rig.Base.Rows($"SELECT FirstCountedCash IS NULL, LastViewedCountedCash IS NULL, RecountCount FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1|1|0");

        var close = await manager.Service.ForceClose(new ForceCloseShiftCommand { ShiftId = shiftId, CountedCash = 40m, ExpectedCashSeen = 100m, ForceReason = "  Quên đóng ca  ", RequestId = "fc" });

        close.Status.Should().BeTrue(close.Message + manager.Errors);
        _rig.Base.Rows($"SELECT Status, CloseKind, ClosedByUserId, ApprovedByUserId IS NULL, ForceReason, DifferenceReason, CAST(FirstCountedCash AS REAL), RecountCount FROM \"Shift\" WHERE Id = {shiftId}")
            .Should().Equal($"1|1|{ShiftRig.Manager}|1|Quên đóng ca|Quên đóng ca|40|0");
        _rig.CloseRequests().Should().Be(0);
        manager.Events.Events.Should().ContainSingle().Which.Event.CloseKind.Should().Be(1);
    }

    [Fact]
    public async Task DongCuongBuc_ExpectedDoi_ErrState_ThieuLyDo_LoiTheoO_KhachSanKhacKhongThay()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 100m);
        _rig.Transaction(shiftId, -1_000m);

        var stale = await _rig.Request(ShiftRig.Manager).Service.ForceClose(new ForceCloseShiftCommand { ShiftId = shiftId, CountedCash = 100m, ExpectedCashSeen = 100m, ForceReason = "x", RequestId = "f1" });
        stale.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Base.Rows("SELECT ReasonCode FROM \"CommandRequest\" WHERE RequestId = 'f1'").Should().Equal("EXPECTED_CASH_DOI");

        var noReason = await _rig.Request(ShiftRig.Manager).Service.ForceClose(new ForceCloseShiftCommand { ShiftId = shiftId, CountedCash = 100m, ExpectedCashSeen = 1_100m, ForceReason = " ", RequestId = "f2" });
        noReason.Field.Should().Be("ForceReason");
        noReason.Message.Should().Be("Vui lòng nhập lý do đóng cưỡng bức.");

        var otherHotel = await _rig.Request(ShiftRig.Manager, ShiftRig.Dept2).Service.ForceClose(new ForceCloseShiftCommand { ShiftId = shiftId, CountedCash = 100m, ExpectedCashSeen = 1_100m, ForceReason = "x", RequestId = "f3" });
        otherHotel.Status.Should().BeFalse();
        otherHotel.Field.Should().Be("ShiftId", "ca của khách sạn khác không thấy (R-10-04-1)");
        _rig.ShiftsWithStatus(0).Should().Be(1);
    }
}
