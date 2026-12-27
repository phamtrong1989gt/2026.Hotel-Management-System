using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Tests.PMS.Modules.Complaint;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// HÀNH VI của K24 Mở lại ngày (F-11-03, TX-08; A-114 mục 4 + 7): CF-30 = 0 ⇒ không cho mở lại; trống ⇒ không giới hạn; quá hạn ⇒ chặn; lùi đúng MỘT ngày + dòng Reopen (Date = ngày được mở lại) + EV-11;
/// <c>ExpectedLogId</c> lệch ⇒ ERR-STATE (lưu); dòng mới nhất không phải Close ⇒ chặn; GATE-06 của MOD-08 (giao dịch ngày mới) chặn; lỗi ⇒ KHÔNG EV-23.
/// </summary>
public sealed class NightAuditReopenDayTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<NightAuditReopenPreviewDTO> CloseThenPreviewAsync(DateTime? now = null)
    {
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-for-reopen"));
        closed.Status.Should().BeTrue(closed.Message);
        var preview = await _rig.Request(now: now).Service.PreviewReopen(new NightAuditIssueQuery());
        preview.Status.Should().BeTrue(preview.Message);
        return preview.Data;
    }

    private ReopenDayCommand Reopen(NightAuditReopenPreviewDTO preview, string requestId = "reopen-1", string? note = "nhập nhầm tiền phòng") => new()
    {
        ExpectedDate = preview.BusinessDate, ExpectedLogId = preview.ExpectedLogId, RequestId = requestId, Note = note,
    };

    [Fact]
    public async Task CF30BangKhong_KhongChoMoLai_KhongGhi()
    {
        _rig.ReopenHours(0);
        var preview = await CloseThenPreviewAsync();

        preview.DeadlineState.Should().Be(NightAuditReopenPreviewDTO.DeadlineNotAllowed);
        preview.CanReopen.Should().BeFalse();
        preview.Message.Should().Be(NightAuditRules.MsgReopenNotAllowed);
        var result = await _rig.Request().Service.ReopenDay(Reopen(preview));

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 1").Should().Be(0);
    }

    [Fact]
    public async Task BeTac1205_ErrBusy_NgayGiuNguyen_BamLaiMoDuoc()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        var busy = _rig.Request();
        busy.Lock.DateFailure = new FakeDeadlockException();

        var result = await busy.Service.ReopenDay(Reopen(preview));

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeErrBusy);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        var retry = await _rig.Request().Service.ReopenDay(Reopen(preview));
        retry.Status.Should().BeTrue(retry.Message);
    }

    [Fact]
    public async Task CF30Trong_KhongGioiHan_LuiDungMotNgay_DongReopen_EV11()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        preview.DeadlineState.Should().Be(NightAuditReopenPreviewDTO.DeadlineUnlimited);
        preview.ReopenDate.Should().Be(NightAuditCloseRig.Today);
        var request = _rig.Request();

        var result = await request.Service.ReopenDay(Reopen(preview, note: "  nhập nhầm tiền phòng  "));

        result.Status.Should().BeTrue(result.Message);
        result.Message.Should().Be("Đã mở lại ngày 21/11/2026. Ngày hệ thống hiện tại là 21/11/2026.");
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 1 AND Date = '2026-11-21 00:00:00' AND Note = 'nhập nhầm tiền phòng' AND CheckCount IS NULL AND SealCash IS NULL").Should().Be(1);
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditReopenedEvent && !x.InTransaction);   // A-123(1): phát SAU commit

        var twice = await _rig.Request().Service.PreviewReopen(new NightAuditIssueQuery());
        twice.Data.LatestIsClose.Should().BeFalse();
        twice.Data.Message.Should().Be(NightAuditRules.MsgLatestNotClose);   // R-11-03-4: cấm mở lại hai lần liên tiếp
    }

    [Fact]
    public async Task XemTruoc_ChiCanhBao_VanChoMoLai_KhopLenhThat()   // A-134 / A-126: cảnh báo không khoá nút
    {
        _rig.ReopenHours(null);
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-for-reopen"));
        closed.Status.Should().BeTrue(closed.Message);
        INightAuditCheck[] warn = [new StubNightAuditCheck("TEST_CANH_BAO", "Shift", NightAuditGate.Reopen, StubNightAuditCheck.One("CA_CHUA_NHAN_SU_KIEN", NightAuditIssueLevel.Warning))];

        var preview = (await _rig.Request(extra: warn).Service.PreviewReopen(new NightAuditIssueQuery())).Data;

        preview.TotalIssueCount.Should().Be(1);
        preview.Issues.Should().ContainSingle(x => x.IssueCode == "CA_CHUA_NHAN_SU_KIEN");   // cảnh báo vẫn hiển thị
        preview.CanReopen.Should().BeTrue();
        preview.Message.Should().StartWith("Có 1 cảnh báo, vẫn mở lại được ngày 21/11/2026");
        var result = await _rig.Request(extra: warn).Service.ReopenDay(Reopen(preview));
        result.Status.Should().BeTrue(result.Message);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);
    }

    [Fact]
    public async Task XemTruoc_CoMucChan_KhongChoMoLai_KhopLenhThat()   // A-134: chỉ mức Chặn khoá nút
    {
        _rig.ReopenHours(null);
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-for-reopen"));
        closed.Status.Should().BeTrue(closed.Message);
        INightAuditCheck[] block = [new StubNightAuditCheck("TEST_CHAN", "Shift", NightAuditGate.Reopen, StubNightAuditCheck.One("VUONG_CHAN", NightAuditIssueLevel.Block)),
            new StubNightAuditCheck("TEST_CANH_BAO", "Shift", NightAuditGate.Reopen, StubNightAuditCheck.One("CA_CHUA_NHAN_SU_KIEN", NightAuditIssueLevel.Warning))];

        var preview = (await _rig.Request(extra: block).Service.PreviewReopen(new NightAuditIssueQuery())).Data;

        preview.TotalIssueCount.Should().Be(2);
        preview.CanReopen.Should().BeFalse();
        preview.Message.Should().Be(NightAuditRules.ReopenBlockedMessage(NightAuditCloseRig.Today, 1));
        var result = await _rig.Request(extra: block).Service.ReopenDay(Reopen(preview));
        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
    }

    [Fact]
    public async Task QuaHan_Chan_DungBangHanVanCon()
    {
        _rig.ReopenHours(1);
        var closedAt = NightAuditCloseRig.Today.AddDays(1).AddHours(2);   // giờ đóng của giàn
        var onTime = await CloseThenPreviewAsync(now: closedAt.AddHours(1));
        onTime.DeadlineState.Should().Be(NightAuditReopenPreviewDTO.DeadlineOpen);   // đúng bằng hạn = còn hạn (R-11-03-7)

        var late = await _rig.Request(now: closedAt.AddHours(1).AddSeconds(1)).Service.ReopenDay(Reopen(onTime));

        late.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        late.Message.Should().StartWith("Đã quá thời hạn mở lại ngày: ngày 21/11/2026 đóng lúc 22/11/2026 02:00, chỉ mở lại được trong 1 giờ");
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
    }

    [Fact]
    public async Task ExpectedLogIdLech_ERRSTATE_LuuTheoRequestId()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        var command = Reopen(preview);
        command.ExpectedLogId = preview.ExpectedLogId + 100;

        var result = await _rig.Request().Service.ReopenDay(command);

        result.Data.ResultCode.Should().Be("ERR-STATE");
        result.Message.Should().Be(NightAuditRules.MsgDataChanged);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'reopen-1' AND ResultCode = 'ERR-STATE'").Should().Be(1);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
    }

    [Fact]
    public async Task GATE06_GiaoDichHieuLucNgayMoi_Chan_HuyCapThiHetVuong()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        var tx = _rig.Folio.Shift.Transaction(0, 50_000m, isCash: false);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET DateSystem = '2026-11-22 00:00:00', Nature = 0 WHERE Id = {tx}");

        var blocked = await _rig.Request().Service.ReopenDay(Reopen(preview));

        blocked.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        blocked.Data.ReopenPreview!.Issues.Should().ContainSingle(x => x.IssueCode == "GIAO_DICH_NGAY_MOI" && x.Message.StartsWith("Từ ngày 22/11/2026 đã có 1 giao dịch còn hiệu lực"));

        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {tx}");   // cặp huỷ ở trang 100 không tính (R-08-09-65)
        var ok = await _rig.Request().Service.ReopenDay(Reopen(preview, "reopen-2"));
        ok.Status.Should().BeTrue(ok.Message);
    }

    [Fact]
    public async Task GATE06_PhieuThuGocNgayMoi_Chan_DaBiDaoThiKhongTinh()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        const string stamp = "2026-11-22 08:00:00";
        var receipt = _rig.Base.SeedRaw("PartnerReceipt", ("HotelId", 1), ("PartnerId", _rig.Folio.Partner), ("ServiceId", _rig.Folio.CardService), ("Kind", 0), ("Amount", "100000.0"),
            ("DateSystem", "2026-11-22 00:00:00"), ("CreatedDate", stamp), ("CreatedUser", 0));

        var blocked = await _rig.Request().Service.ReopenDay(Reopen(preview));
        blocked.Data.ReopenPreview!.Issues.Should().ContainSingle(x => x.IssueCode == "GIAO_DICH_NGAY_MOI" && x.Message.Contains("đã có 1 giao dịch"));

        // Phiếu đảo mang ngày KHÁC (trước FromDate) vẫn gỡ phiếu gốc (R-08-09-64) — chỉ đọc phiếu đảo TRỎ VỀ phiếu gốc từ FromDate (A-123(3)).
        _rig.Base.SeedRaw("PartnerReceipt", ("HotelId", 1), ("PartnerId", _rig.Folio.Partner), ("ServiceId", _rig.Folio.CardService), ("Kind", 1), ("Amount", "100000.0"), ("ReversesReceiptId", receipt),
            ("DateSystem", "2026-11-20 00:00:00"), ("CreatedDate", stamp), ("CreatedUser", 0));
        var ok = await _rig.Request().Service.ReopenDay(Reopen(preview, "reopen-r2"));
        ok.Status.Should().BeTrue(ok.Message);
    }

    [Fact]
    public async Task KiemDauVao_ReopenDay()
    {
        var service = _rig.Request().Service;

        (await service.ReopenDay(new() { RequestId = "x-1", ExpectedLogId = 1, Note = "lý do" })).Data.ResultCode.Should().Be("ERR-INPUT");
        (await service.ReopenDay(new() { RequestId = "x-2", ExpectedDate = NightAuditCloseRig.Today, Note = "lý do" })).Data.ResultCode.Should().Be("EXPECTED_LOG_INVALID");
        var noReason = await service.ReopenDay(new() { RequestId = "x-3", ExpectedDate = NightAuditCloseRig.Today, ExpectedLogId = 1, Note = "   " });
        noReason.Message.Should().Be("Vui lòng nhập lý do mở lại ngày.");
        (await service.ReopenDay(new() { RequestId = "x-4", ExpectedDate = NightAuditCloseRig.Today, ExpectedLogId = 1, Note = new string('a', 501) })).Data.ResultCode.Should().Be("NOTE_TOO_LONG");
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
    }

    [Fact]
    public async Task BenNhanEV11Loi_KhongRollback_VanMoLai_KhongEV23()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        var request = _rig.Request();
        request.Events.Fail = true;

        var result = await request.Service.ReopenDay(Reopen(preview));

        result.Status.Should().BeTrue(result.Message);   // A-123(1)
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 1").Should().Be(1);
        request.Events.Events.Should().NotContain(x => x.Event is NightAuditCloseFailedEvent);
    }

    [Fact]
    public async Task NgayDongCloseLechNgayHeThongTru1_ERRSTATE_KhongLuiNgay()
    {
        _rig.ReopenHours(null);
        var preview = await CloseThenPreviewAsync();
        _rig.Base.Execute("UPDATE \"NightAuditLog\" SET Date = '2026-11-18 00:00:00' WHERE Action = 0");   // nhật ký lệch ngày hệ thống (dữ liệu hỏng)

        var again = (await _rig.Request().Service.PreviewReopen(new NightAuditIssueQuery())).Data;
        again.CanReopen.Should().BeFalse("xem trước phải khoá nút như lệnh thật");
        again.Message.Should().Contain("không khớp ngày hệ thống 22/11/2026");

        var result = await _rig.Request().Service.ReopenDay(Reopen(preview));

        result.Data.ResultCode.Should().Be("ERR-STATE");
        result.Message.Should().Contain("không khớp ngày hệ thống 22/11/2026");
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 1").Should().Be(0);
    }
}
