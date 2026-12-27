using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Tests.PMS.Modules.Complaint;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// HÀNH VI của K23 Đóng ngày (F-11-02, TX-08; A-114 mục 5 + 7): bị NA-32 chặn khi thiếu kiểm của module chưa sinh, đóng đúng MỘT ngày + một dòng Close + số phòng khả dụng + nhật ký lõi + EV-10 trong giao dịch,
/// gửi lại cùng <c>RequestId</c> ⇒ ERR-DUP (không đóng thêm), ERR-DAY, thiếu lý do ⇒ ERR-STATE (lưu), vướng Chặn ⇒ GATE_BLOCKED (không ghi, không EV-23), quá hạn khoá ⇒ ERR-BUSY + EV-23, kiểm đầu vào.
/// </summary>
public sealed class NightAuditCloseDayTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task NA32_ModuleDaDangKyMaThieuCap_Chan_ModuleChuaSinh_ChiCanhBao_KhongGhiGi()
    {
        var request = _rig.Request(fullCoverage: false);

        var result = await request.Service.CloseDay(_rig.Close());

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Data.Preview!.Checks.Should().Contain(x => x.CheckCode == "NA-32" && x.Status == "BLOCK" && x.IssueCount == 11);   // 30 cặp − 19 kiểm đã cài
        var na32 = result.Data.Preview.Issues.Where(x => x.CheckCode == "NA-32").ToList();
        na32.Count(x => x.Level == "BLOCK").Should().Be(4);    // A-123(2): MOD-10 ×4 — module ĐÃ đăng ký kiểm; MOD-06 / MOD-08 đã đủ
        na32.Count(x => x.Level == "WARN").Should().Be(7);     // A-122: MOD-07 ×2, MOD-12 ×4, MOD-05 — module chưa sinh
        na32.Should().NotContain(x => x.GroupKey != null && x.GroupKey.Contains("Hoá đơn điện tử"), "hoá đơn điện tử không liên quan đóng ngày");
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
        request.Events.Events.Should().BeEmpty();   // R-11-02-47: bị chặn ⇒ KHÔNG EV-23
    }

    [Fact]
    public async Task NA32_ChiThieuKiemCuaModuleChuaSinh_CanhBao_DongDuoc()
    {
        var owners = new[] { "MOD-06", "MOD-08", "MOD-10" };
        var real = _rig.Request(fullCoverage: false).Checks.Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)).ToHashSet();
        var stubs = NightAuditRules.RequiredClosePairs.Where(x => owners.Contains(x.Module) && !real.Contains(x)).Select(x => (INightAuditCheck)new StubNightAuditCheck(x.CheckCode, x.Module)).ToList();
        var request = _rig.Request(fullCoverage: false, extra: stubs);

        var result = await request.Service.CloseDay(_rig.Close());

        result.Status.Should().BeTrue(result.Message);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE WarningCount = 7 AND CheckSummary = 'NA-32:W:7::'").Should().Be(1);
    }

    [Fact]
    public async Task DuDieuKien_TangDungMotNgay_GhiDongClose_SoPhongKhaDung_NhatKy_EV10TrongGiaoDich()
    {
        const string stamp = "2026-01-01 00:00:00";
        var zone = _rig.Base.SeedRaw("Zone", ("HotelId", 1), ("Code", "KPNA"), ("Name", "Khu phòng NA"), ("Type", 0), ("Status", 1), ("CreatedDate", stamp), ("CreatedUser", 0));
        var free = _rig.Base.SeedRaw("Room", ("HotelId", 1), ("ZoneId", zone), ("FloorId", 0), ("RoomTypeId", 9001), ("Code", "NA-101"), ("HousekeepingStatus", 0), ("Order", 1), ("Status", 1), ("CreatedDate", stamp), ("CreatedUser", 0));
        var blockedRoom = _rig.Base.SeedRaw("Room", ("HotelId", 1), ("ZoneId", zone), ("FloorId", 0), ("RoomTypeId", 9001), ("Code", "NA-102"), ("HousekeepingStatus", 0), ("Order", 2), ("Status", 1), ("CreatedDate", stamp), ("CreatedUser", 0));
        _rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", blockedRoom), ("Type", 0), ("Reason", "sửa"), ("StartDate", "2026-11-20 00:00:00"), ("PlannedEndDate", "2026-11-25 00:00:00"), ("ActualEndDate", null), ("CreatedDate", stamp), ("CreatedUser", 0));
        var request = _rig.Request(extra: [new StubNightAuditCheck("NA-99", "MOD-99", result: StubNightAuditCheck.One("NHAC", NightAuditIssueLevel.Warning, 501))]);

        var result = await request.Service.CloseDay(_rig.Close(note: "  ca đêm  "));

        result.Status.Should().BeTrue(result.Message);
        result.Data.ResultCode.Should().Be("OK");
        result.Message.Should().Be("Đã đóng ngày 21/11/2026. Ngày hệ thống hiện tại là 22/11/2026.");
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 0 AND Date = '2026-11-21 00:00:00' AND UserId = 501 AND Note = 'ca đêm' AND CheckCount = 35 AND WarningCount = 1").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE CheckSummary = 'NA-99:W:1:u501=1:'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE SealTransactionCount = 0").Should().Be(1);   // NA-34 thật: chưa có giao dịch ngày D
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE ResultCode = 'OK'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'TimeSystem.Date: 21/11/2026 → 22/11/2026%'").Should().Be(1);
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditClosedEvent && !x.InTransaction);   // A-123(1): phát SAU commit
        request.Lock.Journal.Should().Equal("time-x:tx=True", "rooms-s:tx=True");
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditAvailability\" WHERE RoomTypeId = 9001 AND AvailableRooms = 1").Should().Be(1);   // R-11-02-41: phòng bị khoá hiệu lực tại D không tính
        _ = free;
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ERRDUP_NgayChiTangMotLan()
    {
        var first = await _rig.Request().Service.CloseDay(_rig.Close("dup-1"));
        first.Status.Should().BeTrue(first.Message);

        var again = await _rig.Request().Service.CloseDay(_rig.Close("dup-1", expected: NightAuditCloseRig.Today));

        again.Status.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.IsDuplicate.Should().BeTrue();
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\"").Should().Be(1);
    }

    [Fact]
    public async Task NgayMongDoiCu_ERRDAY_KhongGhi_KhongLuuRequestId()
    {
        var result = await _rig.Request().Service.CloseDay(_rig.Close(expected: NightAuditCloseRig.Today.AddDays(-1)));

        result.Data.ResultCode.Should().Be("ERR-DAY");
        result.Message.Should().Be("Ngày hệ thống đã đổi từ 20/11/2026 sang 21/11/2026. Tải lại màn hình rồi làm lại.");
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
    }

    [Fact]
    public async Task CanhBaoCanLyDo_ThieuHoacNgan_ERRSTATE_LuuTheoRequestId_DuLyDoThiDong()
    {
        var reasonCheck = new StubNightAuditCheck("NA-20", "MOD-08", result: StubNightAuditCheck.One("SO_DU_DON_KHAC_0", NightAuditIssueLevel.ReasonWarning));
        IEnumerable<INightAuditCheck> Extra() => [reasonCheck];
        var request = _rig.Request(extra: Extra());

        var missing = await request.Service.CloseDay(_rig.Close("r-1"));
        var shortReason = await _rig.Request(extra: Extra()).Service.CloseDay(_rig.Close("r-2", reasons: new() { ["NA-20"] = "ngắn" }));

        missing.Data.ResultCode.Should().Be("ERR-STATE");
        missing.Message.Should().Be("Còn mã kiểm cần lý do từ 10 đến 500 ký tự: NA-20. Tải lại màn hình rồi nhập lý do.");
        missing.Data.MissingReasonCodes.Should().Equal("NA-20");
        shortReason.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE ResultCode = 'ERR-STATE'").Should().Be(2);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);

        var replay = await _rig.Request(extra: Extra()).Service.CloseDay(_rig.Close("r-1", reasons: new() { ["NA-20"] = "đã gọi khách, hẹn mai trả" }));
        replay.Data.ResultCode.Should().Be("ERR-STATE");   // cùng RequestId đã ERR-STATE ⇒ trả đúng câu cũ, KHÔNG đóng

        var ok = await _rig.Request(extra: Extra()).Service.CloseDay(_rig.Close("r-3", reasons: new() { ["NA-20"] = "đã gọi khách; hẹn\nmai trả", ["NA-37"] = "mã không vướng bị bỏ qua" }));
        ok.Status.Should().BeTrue(ok.Message);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE CheckSummary = 'NA-20:R:1::đã gọi khách, hẹn mai trả'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Lý do NA-37%'").Should().Be(0);
    }

    [Fact]
    public async Task VuongChan_GATEBLOCKED_KhongGhi_KhongEV23_TraDanhSachXemTruoc()
    {
        var blocker = new StubNightAuditCheck("NA-98", "MOD-98", result: StubNightAuditCheck.One("CHAN", NightAuditIssueLevel.Block));
        var request = _rig.Request(extra: [blocker]);

        var result = await request.Service.CloseDay(_rig.Close());

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Message.Should().Be("Không thể đóng ngày 21/11/2026: còn 1 vướng mức Chặn.");
        result.Data.Preview!.Issues.Should().Contain(x => x.IssueCode == "CHAN" && x.Level == "BLOCK");
        blocker.Seen.Select(x => x.Mode).Should().Equal(NightAuditCheckMode.Commit, NightAuditCheckMode.Preview);   // dưới khoá rồi xem trước không khoá
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\"").Should().Be(0);
        request.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task VuongThatCuaModuleChu_PhongDenHanTra_NA02Chan()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, CheckOutTime = '2026-11-21 12:00:00' WHERE Id = {_rig.Folio.Room}");

        var result = await _rig.Request().Service.CloseDay(_rig.Close());

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Data.Preview!.Issues.Should().Contain(x => x.IssueCode == "PHONG_DEN_HAN_TRA" && x.Module == "MOD-06");
    }

    [Fact]
    public async Task VuongThatCuaModuleChu_ThieuTienPhong_NA06Chan()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, CheckOutTime = '2026-11-23 12:00:00' WHERE Id = {_rig.Folio.Room}");

        var result = await _rig.Request().Service.CloseDay(_rig.Close());

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Data.Preview!.Issues.Should().Contain(x => x.IssueCode == "THIEU_TIEN_PHONG" && x.Module == "MOD-08" && x.Message.StartsWith("Phòng ") && x.Message.EndsWith(" chưa ghi tiền phòng ngày 21/11/2026") && x.GroupKey!.StartsWith("Đơn "));   // đêm 21/11 chưa ghi tiền phòng (VW-06)
        result.Data.Preview.Issues.Should().NotContain(x => x.IssueCode == "PHONG_DEN_HAN_TRA");   // chưa tới hạn trả: NA-02 không chặn
    }

    [Fact]
    public async Task QuaHanKhoa_ERRBUSY_PhatEV23_HetHanChoKhoa_KhongGhi()
    {
        var request = _rig.Request();
        request.Lock.Timeout = true;

        var result = await request.Service.CloseDay(_rig.Close());

        result.Data.ResultCode.Should().Be("ERR-BUSY");
        result.Message.Should().Be("Hệ thống đang bận, thử lại sau ít phút");
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditCloseFailedEvent && ((NightAuditCloseFailedEvent)x.Event).ReasonCode == "HET_HAN_CHO_KHOA" && !x.InTransaction);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
    }

    [Fact]
    public async Task BeTac1205KhiKhoaPhong_ERRBUSY_PhatEV23_KhongGhi_BamLaiDongDuoc()
    {
        var request = _rig.Request();
        request.Lock.RoomsFailure = new FakeDeadlockException();

        var result = await request.Service.CloseDay(_rig.Close());

        result.Data.ResultCode.Should().Be("ERR-BUSY", "bế tắc đã hoàn tác hết ⇒ báo đang bận để bấm lại, không báo «Đóng ngày không thành công» (A-238)");
        result.Message.Should().Be("Hệ thống đang bận, thử lại sau ít phút");
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditCloseFailedEvent && ((NightAuditCloseFailedEvent)x.Event).ReasonCode == "HET_HAN_CHO_KHOA" && !x.InTransaction);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\"").Should().Be(0);

        var retry = await _rig.Request().Service.CloseDay(_rig.Close());
        retry.Status.Should().BeTrue(retry.Message);
    }

    [Fact]
    public async Task BenNhanEV10Loi_KhongRollback_NgayVanDong_KhongEV23()
    {
        var request = _rig.Request();
        request.Events.Fail = true;

        var result = await request.Service.CloseDay(_rig.Close());

        result.Status.Should().BeTrue(result.Message);   // A-123(1): bên nhận lỗi SAU commit chỉ ghi log
        result.Data.ResultCode.Should().Be("OK");
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 0").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE ResultCode = 'OK'").Should().Be(1);
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditClosedEvent && !x.InTransaction);
        request.Events.Events.Should().NotContain(x => x.Event is NightAuditCloseFailedEvent);
    }

    [Fact]
    public async Task NA06_DaGhiTienPhongDemD_HoacGiaChot0_KhongVuong()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, CheckOutTime = '2026-11-23 12:00:00' WHERE Id = {_rig.Folio.Room}");
        var tx = _rig.Folio.Shift.Transaction(0, 500_000m, isCash: false);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET DateSystem = '2026-11-21 00:00:00', Nature = 0, BindingCode = 'ROOM_DAY', UseReservationRoomId = {_rig.Folio.Room}, ReservationId = {_rig.Folio.Reservation} WHERE Id = {tx}");

        var paid = (await _rig.Request().Service.PreviewClose(new() { PageSize = 100 })).Data.Issues;
        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {tx}");   // giao dịch đã huỷ không tính
        var cancelled = (await _rig.Request().Service.PreviewClose(new() { PageSize = 100 })).Data.Issues;

        paid.Should().NotContain(x => x.IssueCode == "THIEU_TIEN_PHONG");
        cancelled.Should().ContainSingle(x => x.IssueCode == "THIEU_TIEN_PHONG").Which.NeedsSupport.Should().BeFalse();   // dev 2026-12-12: lối sửa sang Folio của đơn ⇒ không còn «Cần hỗ trợ kỹ thuật»
        cancelled.Single(x => x.IssueCode == "THIEU_TIEN_PHONG").FixLink.Should().Be("/main/folio?reservationId=" + _rig.Folio.Reservation);
    }

    [Fact]
    public async Task KiemDauVao_TuChoiCaLenh_KhongLuu()
    {
        var service = _rig.Request().Service;

        var noDate = await service.CloseDay(new() { RequestId = "in-1" });
        var noRequest = await service.CloseDay(new() { ExpectedDate = NightAuditCloseRig.Today, RequestId = "  " });
        var longNote = await service.CloseDay(_rig.Close("in-2", note: new string('a', 501)));
        var dupReason = await service.CloseDay(new() { ExpectedDate = NightAuditCloseRig.Today, RequestId = "in-3", CheckReasons = [new() { CheckCode = "NA-20", Reason = "x" }, new() { CheckCode = "NA-20", Reason = "y" }] });
        var longReason = await service.CloseDay(_rig.Close("in-4", reasons: new() { ["NA-20"] = new string('b', 501) }));

        noDate.Data.ResultCode.Should().Be("ERR-INPUT");
        noRequest.Data.ResultCode.Should().Be("REQUEST_ID_INVALID");
        longNote.Data.ResultCode.Should().Be("NOTE_TOO_LONG");
        dupReason.Message.Should().Be("Mã kiểm NA-20 xuất hiện hai lần trong danh sách lý do");
        longReason.Message.Should().Be("Lý do của mã kiểm NA-20 tối đa 500 ký tự.");
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0);
    }

    [Fact]
    public async Task NA01_NgayHeThongVuotDongHo_Chan()
    {
        var result = await _rig.Request(now: NightAuditCloseRig.Today.AddDays(-1).AddHours(23)).Service.CloseDay(_rig.Close());

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Data.Preview!.Issues.Should().Contain(x => x.IssueCode == "NGAY_SAU_DONG_VUOT_DONG_HO");
    }

    [Fact]
    public async Task ChuaCoNgayHeThong_NOSYSTEMDATE()
    {
        var result = await _rig.Request(departmentId: Room.RoomServiceRig.Dept2).Service.CloseDay(_rig.Close(expected: NightAuditCloseRig.Today));

        result.Data.ResultCode.Should().Be("NO_SYSTEM_DATE");
    }
}
