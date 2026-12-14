using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// F-10-07 (A-126 mục 2, 4): kiểm ca MOD-10 cho cổng Đóng ngày (GATE-05: NA-11, NA-12, NA-13, NA-14 — NA-08 của #24) và Mở lại ngày (GATE-06). Ngày D = 02/01/2026, khoảng (02/01 00:00, 03/01 00:00].
/// Mỗi nhánh mức / phạm vi có ca biên và đột biến (bài học #3, #29). Tên người dùng = mã.
/// </summary>
public sealed class ShiftGateCheckTests : IDisposable
{
    private readonly ShiftDayCutRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task NA11_TienMatNgayDKhongGanCa_Chan_MoiGiaoDichMotVuong_BoKhongTienMatNgayKhacVaCoCa()
    {
        var shiftId = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Open, "2026-01-02 08:00:00");
        var a = _rig.SeedTransaction(null, -500000m, "2026-01-02 00:00:00", "2026-01-02 09:00:00", 7, reservationId: 2);
        var b = _rig.SeedTransaction(null, 100m, "2026-01-02 00:00:00", "2026-01-02 08:00:00", 8, reservationId: 1);
        _rig.SeedTransaction(null, -1m, "2026-01-02 00:00:00", "2026-01-02 09:00:00", 7, isCash: false);   // không tiền mặt
        _rig.SeedTransaction(null, -1m, "2026-01-01 00:00:00", "2026-01-01 09:00:00", 7);                  // ngày khác
        _rig.SeedTransaction(shiftId, -1m, "2026-01-02 00:00:00", "2026-01-02 09:00:00", 7);               // có ca
        _rig.SeedTransaction(null, -1m, "2026-01-02 00:00:00", "2026-01-02 09:00:00", 7, hotelId: 2);      // khách sạn khác

        var result = await _rig.GateChecks().Na11.RunAsync(ShiftDayCutRig.Context(), default);

        result.Issues.Select(x => (x.IssueCode, x.Level, x.ActorUser, x.FixLink)).Should().Equal(   // sắp mã đơn rồi CreatedDate (R-10-07-13)
            (ShiftDayCutRules.CashNoShift, NightAuditIssueLevel.Block, (int?)8, "/main/folio?reservationId=1"),   // màn Folio mở theo đơn
            (ShiftDayCutRules.CashNoShift, NightAuditIssueLevel.Block, (int?)7, "/main/folio?reservationId=2"));
        result.Issues[1].Message.Should().Be($"Giao dịch tiền mặt {a} ngày 02/01/2026, -500.000, của 7 ghi lúc 02/01/2026 09:00 không gắn ca. Ngày 02/01/2026 có 2 giao dịch như vậy, 1 giao dịch của 7. Cần hỗ trợ kỹ thuật: gắn ca ngoài ứng dụng.");
        _rig.GateChecks().Na11.Descriptor.Should().Be(new NightAuditCheckDescriptor("NA-11", "MOD-10", NightAuditGate.Close));
    }

    [Fact]
    public async Task NA12_GanCaSai_CanLyDo_KhacChuCa_CanhBao_CaKhachSanKhacKhongDocCheo()
    {
        var closed = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 12:00:00", expected: 0m, counted: 0m, difference: 0m);
        var open = _rig.SeedShift(ShiftDayCutRig.OtherOwner, EShiftStatus.Open, "2026-01-02 06:00:00");
        var foreign = _rig.SeedShift(9, EShiftStatus.Open, "2026-01-02 06:00:00", hotelId: 2);
        var late = _rig.SeedTransaction(closed, -1m, "2026-01-02 00:00:00", "2026-01-02 13:00:00", ShiftDayCutRig.Owner, reservationId: 1);   // (a) ghi sau ClosedAt
        _rig.SeedTransaction(closed, -1m, "2026-01-02 00:00:00", "2026-01-02 11:00:00", ShiftDayCutRig.Owner, reservationId: 2);              // khớp — không vướng
        var other = _rig.SeedTransaction(open, -1m, "2026-01-02 00:00:00", "2026-01-02 11:00:00", ShiftDayCutRig.Owner, reservationId: 3);    // (b) khác chủ ca
        var cross = _rig.SeedTransaction(foreign, -1m, "2026-01-02 00:00:00", "2026-01-02 11:00:00", ShiftDayCutRig.Owner, reservationId: 4); // (a) ca khách sạn khác
        _rig.SeedTransaction(open, -1m, "2026-01-01 00:00:00", "2026-01-01 11:00:00", ShiftDayCutRig.Owner);                                  // ngày khác
        _rig.SeedTransaction(foreign, -1m, "2026-01-02 00:00:00", "2026-01-02 11:00:00", 9, reservationId: 5, hotelId: 2);                     // giao dịch khách sạn khác — không xét

        var result = await _rig.GateChecks().Na12.RunAsync(ShiftDayCutRig.Context(), default);

        result.Issues.Select(x => (x.IssueCode, x.Level, x.GroupKey, x.FixLink)).Should().Equal(
            (ShiftDayCutRules.WrongShift, NightAuditIssueLevel.ReasonWarning, $"Giao dịch {late}", $"/main/shift?shiftId={closed}"),
            (ShiftDayCutRules.OtherOwner, NightAuditIssueLevel.Warning, $"Giao dịch {other}", $"/main/shift?shiftId={open}"),
            (ShiftDayCutRules.WrongShift, NightAuditIssueLevel.ReasonWarning, $"Giao dịch {cross}", "/main/folio?reservationId=4"));
        result.Issues[0].Message.Should().Contain("ca đã đóng lúc 02/01/2026 12:00").And.Contain("có 2 giao dịch gắn ca sai, 2 giao dịch của 501");
        result.Issues[1].Message.Should().Be($"Giao dịch {other} ngày 02/01/2026 do 501 ghi nhưng gắn ca {open} của 503. Ngày 02/01/2026 có 1 giao dịch như vậy, 1 giao dịch của 501.");
    }

    [Fact]
    public async Task NA13_TinhLaiKyVongCungLuatNopKetChi_LechLaVuongCanLyDo_KhopKhongVuong_CaDongDungDauKhoangKhongTinh()
    {
        // ca khớp: 1.000 + thu 500 − chi 100 − nộp két 200 − chi 50 (Chi Bị từ chối 70 và Nộp két đã huỷ 30 KHÔNG tính) = 1.150
        var ok = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 12:00:00", opening: 1000m, expected: 1150m, counted: 1150m, difference: 0m);
        _rig.SeedTransaction(ok, -500m, "2026-01-02 00:00:00", "2026-01-02 07:00:00", ShiftDayCutRig.Owner);
        _rig.SeedTransaction(ok, 100m, "2026-01-02 00:00:00", "2026-01-02 07:10:00", ShiftDayCutRig.Owner);
        _rig.SeedTransaction(ok, -999m, "2026-01-02 00:00:00", "2026-01-02 07:20:00", ShiftDayCutRig.Owner, isCash: false);
        _rig.SeedTransaction(ok, -999m, "2026-01-02 00:00:00", "2026-01-02 07:30:00", ShiftDayCutRig.Owner, hasRealCash: false);
        _rig.SeedMovement(ok, 0, 200m, "2026-01-02 08:00:00");
        _rig.SeedMovement(ok, 0, 30m, "2026-01-02 08:00:00", voided: true);
        _rig.SeedMovement(ok, 1, 50m, "2026-01-02 08:00:00", approval: 1);
        _rig.SeedMovement(ok, 1, 70m, "2026-01-02 08:00:00", approval: 2);
        // ca lệch: lưu 999 nhưng tính lại 0
        var bad = _rig.SeedShift(ShiftDayCutRig.OtherOwner, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 13:00:00", expected: 999m, counted: 999m, difference: 0m);
        _rig.SeedShift(9, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 14:00:00", expected: 777m, counted: 777m, difference: 0m, hotelId: 2);   // khách sạn khác — không xét
        _rig.SeedTransaction(ok, -1m, "2026-01-02 00:00:00", "2026-01-02 07:40:00", ShiftDayCutRig.Owner, hotelId: 2);   // giao dịch khách sạn khác mang mã ca này — không cộng
        // ca đóng ĐÚNG DayStartAt (thuộc ngày trước — khoảng nửa mở) và lệch: KHÔNG xét
        _rig.SeedShift(9, EShiftStatus.Closed, "2026-01-01 06:00:00", "2026-01-02 00:00:00", expected: 5m, counted: 5m, difference: 0m);

        var result = await _rig.GateChecks().Na13.RunAsync(ShiftDayCutRig.Context(), default);

        result.Issues.Select(x => (x.IssueCode, x.Level, x.GroupKey)).Should().Equal((ShiftDayCutRules.ClosedMismatch, NightAuditIssueLevel.ReasonWarning, $"Ca {bad}"));
        result.Issues[0].Message.Should().Be($"Ca {bad} của 503, đóng lúc 02/01/2026 13:00 bởi 503, lưu tiền kỳ vọng 999 nhưng tính lại từ giao dịch được 0. Ngày 02/01/2026 có 1 ca lệch số liệu, 1 ca của 503. Cần hỗ trợ kỹ thuật.");
    }

    [Fact]
    public async Task NA13_ThieuGiaiTrinh_ChiCaDongThuong_NguongDaLuuThang_BangNguongKhongVuong()
    {
        _rig.Shift.SetSetting(1, threshold: 10m);   // CF-05 hiện hành (chỉ cho ca cũ)
        var noReason = _rig.SeedShift(501, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 10:00:00", expected: 0m, counted: 5m, difference: 5m);
        var overSaved = _rig.SeedShift(502, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 11:00:00", expected: 0m, counted: 20m, difference: 20m, reason: "thừa", threshold: 15m, thresholdSet: true);
        _rig.SeedShift(503, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 12:00:00", expected: 0m, counted: 15m, difference: 15m, reason: "thừa", threshold: 15m, thresholdSet: true);   // bằng ngưỡng
        _rig.SeedShift(504, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 13:00:00", expected: 0m, counted: 20m, difference: 20m, reason: "thừa", threshold: 30m, thresholdSet: true);   // ngưỡng đã lưu thắng CF-05 hiện hành
        var oldShift = _rig.SeedShift(505, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 14:00:00", expected: 0m, counted: 11m, difference: 11m, reason: "thừa");   // ca cũ ⇒ CF-05 hiện hành
        _rig.SeedShift(506, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 15:00:00", expected: 0m, counted: 99m, difference: 99m, kind: EShiftCloseKind.Forced);   // cưỡng bức: không (b)

        var result = await _rig.GateChecks().Na13.RunAsync(ShiftDayCutRig.Context(), default);

        result.Issues.Where(x => x.IssueCode == ShiftDayCutRules.MissingExplanation).Select(x => (x.GroupKey, x.Level)).Should().Equal(
            ($"Ca {noReason}", NightAuditIssueLevel.Warning), ($"Ca {overSaved}", NightAuditIssueLevel.Warning), ($"Ca {oldShift}", NightAuditIssueLevel.Warning));
        result.Issues.Single(x => x.GroupKey == $"Ca {overSaved}" && x.IssueCode == ShiftDayCutRules.MissingExplanation).Message.Should().Contain("vượt ngưỡng 15 mà thiếu người duyệt").And.Contain("có 3 ca thiếu giải trình, 1 ca của 502");
    }

    [Fact]
    public async Task NA13_GhiSauLanDemDau_KhoanVaLanSuaVaHuySauMoc_HoacDemLaiKhacSo_CaCuKhongVuong()
    {
        var late = _rig.SeedShift(501, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 10:00:00", expected: 0m, counted: 0m, difference: 0m, firstCounted: 0m, firstCountedAt: "2026-01-02 09:00:00");
        _rig.SeedMovement(late, 0, 0m, "2026-01-02 09:30:00");                                          // ghi sau mốc
        _rig.SeedMovement(late, 0, 0m, "2026-01-02 08:00:00", voided: true, updatedDate: "2026-01-02 09:40:00");   // huỷ sau mốc
        _rig.SeedMovement(late, 0, 0m, "2026-01-02 08:00:00");                                          // trước mốc — không tính
        _rig.SeedOpeningEdit(late, "2026-01-02 09:50:00");
        var recount = _rig.SeedShift(502, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 11:00:00", expected: 0m, counted: 0m, difference: 0m, firstCounted: 5m, firstCountedAt: "2026-01-02 09:00:00", kind: EShiftCloseKind.Forced);
        var old = _rig.SeedShift(503, EShiftStatus.Closed, "2026-01-02 06:00:00", "2026-01-02 12:00:00", expected: 0m, counted: 0m, difference: 0m, firstCounted: 5m);   // FirstCountedAt trống
        _rig.SeedMovement(old, 0, 0m, "2026-01-02 11:30:00");

        var result = await _rig.GateChecks().Na13.RunAsync(ShiftDayCutRig.Context(), default);

        var marks = result.Issues.Where(x => x.IssueCode == ShiftDayCutRules.AfterFirstCount).ToList();
        marks.Select(x => (x.GroupKey, x.Level)).Should().Equal(($"Ca {late}", NightAuditIssueLevel.Warning), ($"Ca {recount}", NightAuditIssueLevel.Warning));
        marks[0].Message.Should().Be("Ca của 501 có 3 khoản ghi sau lần đếm đầu lúc 02/01/2026 09:00 hoặc số đếm cuối khác số đếm lần đầu (0 và 0).");
        marks[1].Message.Should().Contain("có 0 khoản").And.Contain("(5 và 0)");
    }

    [Fact]
    public async Task NA14_CaCuaChinhNguoiDongNgayConMo_LuonChan_KhongCanQuaGio_CaNguoiKhacVaKhachSanKhacKhongXet()
    {
        _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Open, "2025-12-30 00:00:00");                  // người khác — thuộc NA-08
        _rig.SeedShift(ShiftDayCutRig.Manager, EShiftStatus.Open, "2025-12-25 00:00:00", hotelId: 2);   // chính người đóng ngày nhưng ở khách sạn khác — không xét
        var none = await _rig.GateChecks().Na14.RunAsync(ShiftDayCutRig.Context(), default);

        var mine = _rig.SeedShift(ShiftDayCutRig.Manager, EShiftStatus.Open, "2026-01-02 23:59:00");     // mới mở 1 phút — vẫn chặn (#47: không còn ngưỡng giờ)
        var result = await _rig.GateChecks().Na14.RunAsync(ShiftDayCutRig.Context(), default);

        none.Issues.Should().BeEmpty();
        result.Issues.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            IssueCode = "CA_CUA_MINH_CON_MO", Level = NightAuditIssueLevel.Block, ActorUser = (int?)ShiftDayCutRig.Manager, GroupKey = $"Ca {mine}",   // mã đổi ở #48 (cũ CA_NGUOI_DONG_QUA_24H)
            Message = "Bạn còn ca đang mở. Hãy đóng ca trước khi đóng ngày.",
        });
    }

    [Fact]
    public async Task NA14_CaCuaChinhNguoiDongNgayChoDuyetDong_Chan_NoiRoNhoQuanLyDuyetHoacRutYeuCau()
    {
        _rig.SeedShift(ShiftDayCutRig.Manager, EShiftStatus.PendingClose, "2026-01-02 08:00:00");

        var result = await _rig.GateChecks().Na14.RunAsync(ShiftDayCutRig.Context(), default);

        result.Issues.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            IssueCode = ShiftDayCutRules.OwnOpen, Level = NightAuditIssueLevel.Block,
            Message = "Ca của bạn đang chờ duyệt đóng. Hãy nhờ quản lý duyệt hoặc rút yêu cầu đóng ca trước khi đóng ngày.",
        });
    }

    [Fact]
    public async Task GATE06_ChuaCoMocNao_CanhBaoA126_KhongChan()
    {
        _rig.SeedCut(99, ENightAuditAction.Close, "2026-01-02 23:00:00", hotelId: 2);   // mốc của khách sạn khác — vẫn là «chưa có mốc»
        var result = await _rig.GateChecks().Gate06.RunAsync(ShiftDayCutRig.Context(NightAuditGate.Reopen), default);

        result.Issues.Should().ContainSingle().Which.Should().BeEquivalentTo(new { IssueCode = ShiftDayCutRules.EventNotReceived, Level = NightAuditIssueLevel.Warning, Message = ShiftDayCutRules.NoCutMessage });
        result.CountOf(NightAuditIssueLevel.Block).Should().Be(0);
    }

    [Fact]
    public async Task GATE06_MocMoiNhatTheoMaDongLaReopen_Chan()
    {
        _rig.SeedCut(20, ENightAuditAction.Reopen, "2026-01-02 22:00:00");
        _rig.SeedCut(19, ENightAuditAction.Close, "2026-01-02 23:00:00");   // đến lệch thứ tự: sắp theo NightAuditLogId, không theo CutAt (R-10-07-4)
        _rig.SeedCut(99, ENightAuditAction.Close, "2026-01-02 23:30:00", hotelId: 2);   // khách sạn khác có NightAuditLogId lớn hơn — không tính

        var result = await _rig.GateChecks().Gate06.RunAsync(ShiftDayCutRig.Context(NightAuditGate.Reopen), default);

        result.Issues.Should().ContainSingle().Which.Should().BeEquivalentTo(new { IssueCode = ShiftDayCutRules.EventNotReceived, Level = NightAuditIssueLevel.Block, Message = ShiftDayCutRules.LatestReopenMessage });
    }

    [Fact]
    public async Task GATE06_CaMoSauMocClose_Chan_CaMoTruocKeCaConMoKhongTinh()
    {
        _rig.SeedCut(19, ENightAuditAction.Close, "2026-01-02 23:00:00", "2026-01-02 00:00:00");
        var after = _rig.SeedShift(ShiftDayCutRig.Owner, EShiftStatus.Open, "2026-01-02 23:30:00");
        _rig.SeedShift(ShiftDayCutRig.OtherOwner, EShiftStatus.Open, "2026-01-02 22:00:00");                          // mở trước T, còn mở
        _rig.SeedShift(9, EShiftStatus.Closed, "2026-01-02 23:00:00", "2026-01-03 01:00:00", expected: 0m, counted: 0m, difference: 0m);   // mở ĐÚNG T, đóng sau T
        _rig.SeedShift(9, EShiftStatus.Open, "2026-01-02 23:45:00", hotelId: 2);   // ca khách sạn khác mở sau T — không tính
        _rig.SeedCut(99, ENightAuditAction.Reopen, "2026-01-02 23:50:00", hotelId: 2);   // mốc Reopen khách sạn khác — không đổi «mốc mới nhất»

        var result = await _rig.GateChecks().Gate06.RunAsync(ShiftDayCutRig.Context(NightAuditGate.Reopen), default);

        result.Issues.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            IssueCode = ShiftDayCutRules.AfterDayCut, Level = NightAuditIssueLevel.Block, GroupKey = $"Ca {after}",
            Message = "Ca của 501 mở lúc 02/01/2026 23:30 đã mở sau khi đóng ngày 02/01/2026.",
        });
    }

    [Fact]
    public async Task GATE06_SuaNgayHeThong_CaMoHoacDongTuFromDate_Chan_CaMoTruocChuaDongKhongVuong()
    {
        var opened = _rig.SeedShift(501, EShiftStatus.Open, "2026-01-02 00:00:00");
        var closedLate = _rig.SeedShift(502, EShiftStatus.Closed, "2026-01-01 20:00:00", "2026-01-02 01:00:00", expected: 0m, counted: 0m, difference: 0m);
        _rig.SeedShift(503, EShiftStatus.Open, "2026-01-01 23:59:00");

        var result = await _rig.GateChecks().Gate06.RunAsync(ShiftDayCutRig.Context(NightAuditGate.Reopen, operation: ENightAuditAction.SetDate), default);

        result.Issues.Select(x => (x.IssueCode, x.GroupKey)).Should().Equal((ShiftDayCutRules.FromEditedDate, $"Ca {closedLate}"), (ShiftDayCutRules.FromEditedDate, $"Ca {opened}"));
        result.Issues[1].Message.Should().Be("Ca của 501 mở lúc 02/01/2026 00:00 đã có từ ngày 02/01/2026, chưa sửa được ngày hệ thống.");
    }

    [Fact]
    public async Task GATE06_SuaNgayHeThong_XetNgayHeThongCuaCa_NgayHeThongChaySauDongHo_KhongChanOan()
    {
        // Đồng hồ đã 05/01 nhưng ngày hệ thống còn chạy sau: chỉ ca thuộc ngày hệ thống từ FromDate (02/01) mới vướng.
        _rig.SeedShift(501, EShiftStatus.Open, "2026-01-05 08:00:00", businessDate: "2026-01-01 00:00:00");
        _rig.SeedShift(502, EShiftStatus.Closed, "2026-01-05 09:00:00", "2026-01-05 17:00:00", expected: 0m, counted: 0m, difference: 0m, businessDate: "2026-01-01 00:00:00", closedBusinessDate: "2026-01-01 00:00:00");
        var openedFrom = _rig.SeedShift(503, EShiftStatus.Open, "2026-01-05 10:00:00", businessDate: "2026-01-02 00:00:00");
        var closedFrom = _rig.SeedShift(504, EShiftStatus.Closed, "2026-01-05 11:00:00", "2026-01-05 18:00:00", expected: 0m, counted: 0m, difference: 0m, businessDate: "2026-01-01 00:00:00", closedBusinessDate: "2026-01-02 00:00:00");

        var result = await _rig.GateChecks().Gate06.RunAsync(ShiftDayCutRig.Context(NightAuditGate.Reopen, operation: ENightAuditAction.SetDate), default);

        result.Issues.Select(x => x.GroupKey).Should().Equal($"Ca {openedFrom}", $"Ca {closedFrom}");
    }

    [Fact]
    public void DangKyThat_MOD10_DuNamCapBatBuocCuaGate05_VaMotKiemGate06()
    {
        var types = new ServiceCollection().AddPmsModule().Where(d => d.ServiceType == typeof(INightAuditCheck)).Select(d => d.ImplementationType!).ToList();
        var descriptors = new[]
        {
            typeof(ShiftOpenNightAuditCheck), typeof(ShiftCashNoShiftNightAuditCheck), typeof(ShiftTransactionLinkNightAuditCheck), typeof(ShiftClosedAuditNightAuditCheck),
            typeof(ShiftOwnOpenNightAuditCheck), typeof(ShiftDayCutReopenCheck),
        };
        types.Should().Contain(descriptors);

        using var rig = new ShiftDayCutRig();
        var checks = rig.GateChecks();
        INightAuditCheck[] mine = [checks.Na11, checks.Na12, checks.Na13, checks.Na14, checks.Gate06];
        var pairs = mine.Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)).Append(("NA-08", "MOD-10")).ToHashSet();
        NightAuditRules.RequiredClosePairs.Where(x => x.Module == "MOD-10").Should().OnlyContain(x => pairs.Contains(x));   // NA-32 không còn thiếu cặp MOD-10
        mine.Count(x => x.Descriptor.Gate == NightAuditGate.Reopen).Should().Be(1);
    }
}
