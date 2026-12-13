using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Hành vi K27 Đóng ca, Xem chênh lệch (đếm mù), K28 Rút (F-10-02; R-10-02-2…35).</summary>
public sealed class ShiftCloseTests : IDisposable
{
    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> OpenWithCashAsync()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        _rig.Transaction(shiftId, -300_000m);                          // thu tiền mặt
        _rig.Transaction(shiftId, 50_000m);                            // chi tiền mặt
        _rig.Transaction(shiftId, -200_000m, isCash: false, serviceId: 2, serviceName: "Thẻ");   // không tiền mặt: KHÔNG vào kỳ vọng
        _rig.Transaction(shiftId, -80_000m, hasRealCash: false);       // sửa sổ: KHÔNG vào kỳ vọng
        return shiftId;
    }

    private const decimal Expected = 1_250_000m;   // 1.000.000 + 300.000 − 50.000

    private ShiftViewDifferenceCommand View(decimal counted, string requestId = "view-1", string? rejected = null) => new() { CountedCash = counted, RequestId = requestId, RejectedCloseRequestId = rejected };

    [Fact]
    public async Task XemChenhLech_TinhKyVong_BoQuaKhongTienMatVaSuaSo_GhiDauDemLanDau()
    {
        var shiftId = await OpenWithCashAsync();
        var request = _rig.Request();

        var response = await request.Service.ViewDifference(View(1_200_000m));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var data = response.Data;
        (data.TotalCashIn, data.TotalCashOut, data.TotalDrop, data.TotalPayout).Should().Be((300_000m, 50_000m, 0m, 0m));
        data.ExpectedCash.Should().Be(Expected);
        data.Difference.Should().Be(-50_000m);
        data.Methods.Should().HaveCount(2).And.Contain(x => x.ServiceName == "Thẻ" && !x.IsCash);
        data.Settles.Should().ContainSingle(x => x.Total == -80_000m);
        _rig.Base.Rows($"SELECT CAST(FirstCountedCash AS REAL), FirstCountedAt IS NOT NULL, RecountCount, CAST(LastViewedCountedCash AS REAL), CountedCash IS NULL FROM \"Shift\" WHERE Id = {shiftId}")
            .Should().Equal("1200000|1|0|1200000|1");
        request.Journal.Should().Contain(x => x.StartsWith($"shift:{shiftId}:") && x.EndsWith("tx=True"));
    }

    [Fact]
    public async Task XemLaiCungRequestId_TraKetQuaCu_KhongTangDemLai()
    {
        var shiftId = await OpenWithCashAsync();
        await _rig.Request().Service.ViewDifference(View(1_200_000m, "v1"));

        var again = await _rig.Request().Service.ViewDifference(View(1_200_000m, "v1"));

        again.Data.IsDuplicate.Should().BeTrue();
        _rig.Base.Rows($"SELECT RecountCount FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("0");
    }

    [Fact]
    public async Task DemLai_TangRecountCount_VaChanKhiHetCF20_KhongGhiGi()
    {
        var shiftId = await OpenWithCashAsync();
        _rig.SetSetting(1, maxRecount: 1);
        await _rig.Request().Service.ViewDifference(View(1_200_000m, "v1"));
        var second = await _rig.Request().Service.ViewDifference(View(1_250_000m, "v2"));
        second.Status.Should().BeTrue();
        _rig.Base.Rows($"SELECT RecountCount, CAST(FirstCountedCash AS REAL) FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1|1200000");

        var third = await _rig.Request().Service.ViewDifference(View(1_250_000m, "v3"));

        third.Status.Should().BeFalse();
        third.Data.ResultCode.Should().Be("RECOUNT_LIMIT");
        third.Message.Should().Be("Bạn đã đếm lại 1 lần, bằng số lần tối đa. Hãy liên hệ quản lý để đóng cưỡng bức ca.");
        _rig.Base.Rows($"SELECT RecountCount, CAST(LastViewedCountedCash AS REAL) FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1|1250000");
        _rig.Requests().Should().Be(3, "lần bị chặn CF-20 không lưu theo RequestId (R-10-02-12)");
    }

    [Fact]
    public async Task KhoanChiChoXacNhan_ChanXemVaDong_KhongGhi()
    {
        var shiftId = await OpenWithCashAsync();
        _rig.PendingPayout(shiftId, 10_000m);

        var view = await _rig.Request().Service.ViewDifference(View(1m));
        var close = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1m, ExpectedCashSeen = 1m, DifferenceReason = "x", RequestId = "c1" });

        view.Data.ResultCode.Should().Be("PENDING_PAYOUT");
        view.Message.Should().StartWith("Còn 1 khoản chi tiền mặt chờ xác nhận");
        close.Data.ResultCode.Should().Be("PENDING_PAYOUT");
        _rig.ShiftsWithStatus(0).Should().Be(1);
    }

    [Fact]
    public async Task DongCa_KhongVuotNguong_Closed_GhiCotDong_EV14TrongGiaoDich()
    {
        var shiftId = await OpenWithCashAsync();
        _rig.SetSetting(1, threshold: 100_000m);
        await _rig.Request().Service.ViewDifference(View(1_200_000m));
        var request = _rig.Request();

        var response = await request.Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = Expected, DifferenceReason = "Thiếu tiền lẻ", CloseNote = "ok", RequestId = "close-1" });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Status.Should().Be(EShiftStatus.Closed);
        (response.Data.ExpectedCash, response.Data.CountedCash, response.Data.Difference).Should().Be((Expected, 1_200_000m, -50_000m));
        _rig.Base.Rows($"SELECT Status, CloseKind, ClosedByUserId, ApprovedByUserId IS NULL, CAST(ExpectedCash AS REAL), CAST(CountedCash AS REAL), CAST(Difference AS REAL), DifferenceReason, CloseNote, CAST(ThresholdAtClose AS REAL), ThresholdAtCloseSet FROM \"Shift\" WHERE Id = {shiftId}")
            .Should().Equal($"1|0|{ShiftRig.Owner}|1|1250000|1200000|-50000|Thiếu tiền lẻ|ok|100000|1");
        _rig.CloseRequests().Should().Be(0);
        request.Events.Events.Should().ContainSingle().Which.Should().Match<(App.Modules.PMS.Application.Events.ShiftClosedEvent Event, bool InTransaction)>(x => x.InTransaction && x.Event.ShiftId == shiftId && x.Event.CloseKind == 0 && x.Event.Difference == -50_000m);
    }

    [Fact]
    public async Task DongCa_BangNguong_DongNgay_LonHonNguong_ChoDuyet_KhongEV14()
    {
        var shiftId = await OpenWithCashAsync();
        _rig.SetSetting(1, threshold: 50_000m);

        await _rig.Request().Service.ViewDifference(View(1_200_000m, "v1"));
        var equal = _rig.Request();
        var closed = await equal.Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = Expected, DifferenceReason = "x", RequestId = "c1" });
        closed.Data.Status.Should().Be(EShiftStatus.Closed, "|chênh lệch| = ngưỡng ⇒ đóng ngay (R-10-02-2)");

        var second = await _rig.OpenAsync(ShiftRig.Manager, 100_000m);
        await _rig.Request(ShiftRig.Manager).Service.ViewDifference(View(40_000m, "v2"));
        var over = _rig.Request(ShiftRig.Manager);
        var response = await over.Service.Close(new CloseShiftCommand { CountedCash = 40_000m, ExpectedCashSeen = 100_000m, DifferenceReason = "Mất tiền", RequestId = "c2" });

        response.Status.Should().BeTrue(response.Message + over.Errors);
        response.Data.NeedsApproval.Should().BeTrue("chênh lệch -60.000 > ngưỡng 50.000 ⇒ cần duyệt (R-10-02-27)");
        response.Data.Status.Should().Be(EShiftStatus.PendingClose);
        _rig.CloseRequests().Should().Be(1);
        _rig.Base.Rows($"SELECT Status, CAST(CountedCash AS REAL), CAST(ExpectedCash AS REAL), CAST(Difference AS REAL), CAST(ThresholdAtRequest AS REAL), DifferenceReason FROM \"ShiftCloseRequest\"")
            .Should().Equal("0|40000|100000|-60000|50000|Mất tiền");
        over.Events.Events.Should().BeEmpty("gửi yêu cầu duyệt KHÔNG phát EV-14 (R-10-02-27)");
        _rig.Base.Rows($"SELECT Status, ClosedAt IS NULL FROM \"Shift\" WHERE Id = {second}").Should().Equal("2|1");
    }

    [Fact]
    public async Task DongCa_ExpectedDoiGiuaChung_ErrState_LuuMaNguyenNhan_VaMienDemLai()
    {
        var shiftId = await OpenWithCashAsync();
        await _rig.Request().Service.ViewDifference(View(1_200_000m, "v1"));
        _rig.Transaction(shiftId, -10_000m);                       // giao dịch tiền mặt xen vào giữa Xem và Đóng

        var response = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = Expected, DifferenceReason = "x", RequestId = "c-stale" });

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.ShiftsWithStatus(0).Should().Be(1, "không ghi gì");
        _rig.Base.Rows("SELECT ResultCode, ReasonCode, IsUsed FROM \"CommandRequest\" WHERE RequestId = 'c-stale'").Should().Equal("ERR-STATE|EXPECTED_CASH_DOI|0");

        _rig.SetSetting(1, maxRecount: 0);   // không cho đếm lại: lượt miễn vẫn cho Xem một lần
        var view = await _rig.Request().Service.ViewDifference(View(1_200_000m, "v2", "c-stale"));
        view.Status.Should().BeTrue(view.Message);
        view.Data.ExpectedCash.Should().Be(Expected + 10_000m);
        _rig.Base.Rows($"SELECT RecountCount FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("0");
        _rig.Base.Rows("SELECT IsUsed FROM \"CommandRequest\" WHERE RequestId = 'c-stale'").Should().Equal("1");
    }

    [Fact]
    public async Task DongCa_SoDemKhacLanXemTruocDay_VanDong_VaThieuLyDoKhiLech_LoiODuoiO()
    {
        var shiftId = await OpenWithCashAsync();
        await _rig.Request().Service.ViewDifference(View(1_200_000m));   // ca đã từng «Xem chênh lệch» ở bản cũ không bị kẹt

        var noReason = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_100_000m, ExpectedCashSeen = Expected, RequestId = "c1" });
        noReason.Status.Should().BeFalse();
        noReason.Field.Should().Be("DifferenceReason");
        noReason.Message.Should().Be("Chênh lệch -150,000 khác 0, vui lòng nhập lý do.");
        _rig.ShiftsWithStatus(0).Should().Be(1);

        var closed = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_100_000m, ExpectedCashSeen = Expected, DifferenceReason = "x", RequestId = "c2" });
        closed.Status.Should().BeTrue(closed.Message);
        _rig.Base.Rows($"SELECT Status, CAST(CountedCash AS REAL), CAST(FirstCountedCash AS REAL) FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1|1100000|1200000");
    }

    [Fact]
    public async Task DongCa_KhongCanXem_VuotNguong_GhiSoDemLanDau_RutRoiDemLaiVanGiu()
    {
        var shiftId = await OpenWithCashAsync();
        _rig.SetSetting(1, threshold: 10_000m);

        var sent = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = Expected, DifferenceReason = "Thiếu", RequestId = "c1" });

        sent.Status.Should().BeTrue(sent.Message);
        sent.Data.NeedsApproval.Should().BeTrue();
        _rig.Base.Rows($"SELECT Status, CAST(FirstCountedCash AS REAL), FirstCountedAt IS NOT NULL FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2|1200000|1");

        await _rig.Request().Service.WithdrawClose(new WithdrawShiftCloseCommand { WithdrawReason = "Đếm nhầm", RequestId = "w1" });
        var again = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = Expected, ExpectedCashSeen = Expected, RequestId = "c2" });

        again.Status.Should().BeTrue(again.Message);
        _rig.Base.Rows($"SELECT Status, CAST(CountedCash AS REAL), CAST(FirstCountedCash AS REAL) FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1|1250000|1200000");
    }

    [Fact]
    public async Task PhieuDongCa_CaDangMoTraDuSo_KhongCoCaHoacChoDuyetThiTuChoi_KhongGhi()
    {
        var none = await _rig.Request().Service.GetCloseSheet();
        none.Status.Should().BeFalse();
        none.Message.Should().Be("Bạn chưa mở ca");

        var shiftId = await OpenWithCashAsync();
        _rig.SetSetting(1, threshold: 10_000m);

        var sheet = await _rig.Request().Service.GetCloseSheet();

        sheet.Status.Should().BeTrue(sheet.Message);
        var data = sheet.Data;
        (data.ShiftId, data.OpeningCash, data.TotalCashIn, data.TotalCashOut, data.TotalDrop, data.TotalPayout).Should().Be((shiftId, 1_000_000m, 300_000m, 50_000m, 0m, 0m));
        (data.ExpectedCash, data.DifferenceThreshold).Should().Be((Expected, 10_000m));
        _rig.Base.Rows($"SELECT FirstCountedCash IS NULL, LastViewedCountedCash IS NULL FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1|1");

        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = Expected, DifferenceReason = "Thiếu", RequestId = "c1" });
        (await _rig.Request().Service.GetCloseSheet()).Status.Should().BeFalse("ca chờ duyệt: không còn phiếu đóng ca");
    }

    [Fact]
    public async Task ChiTietKhoan_CongDongBangSoTrenPhieu_ChiLayKhoanDuocTinh_DungQuyenVaCa()
    {
        (await _rig.Request().Service.GetCashLines(new Lines(0))).Message.Should().Be("Bạn chưa mở ca");

        var shiftId = await OpenWithCashAsync();
        _rig.Transaction(shiftId, -120_000m, dateSystem: "2025-12-01 00:00:00");       // thu thứ hai, ngày hệ thống lệch giờ thật
        _rig.Transaction(shiftId, 30_000m, serviceName: "Hoàn tiền mặt");              // hoàn thứ hai
        _rig.Transaction(shiftId + 99, -999_000m);                                     // ca khác: không vào
        _rig.Movement(shiftId, 0, 500_000m, "Nộp két sáng", businessDate: "2025-12-01");
        _rig.Movement(shiftId, 0, 70_000m, "Nộp nhầm", voided: true);                  // đã huỷ: không vào
        _rig.Movement(shiftId, 1, 40_000m, "Mua nước", approval: 1, recipient: "Anh Nam");
        _rig.Movement(shiftId, 1, 25_000m, "Bị từ chối", approval: 2);                 // bị từ chối: không vào
        var sheet = (await _rig.Request().Service.GetCloseSheet()).Data;

        var receipts = (await _rig.Request().Service.GetCashLines(new Lines(0))).Data.Items;
        var refunds = (await _rig.Request().Service.GetCashLines(new Lines(1))).Data.Items;
        var drops = (await _rig.Request().Service.GetCashLines(new Lines(2))).Data.Items;
        var payouts = (await _rig.Request().Service.GetCashLines(new Lines(3))).Data.Items;

        receipts.Sum(x => x.Amount).Should().Be(sheet.TotalCashIn);
        refunds.Sum(x => x.Amount).Should().Be(sheet.TotalCashOut);
        drops.Sum(x => x.Amount).Should().Be(sheet.TotalDrop);
        payouts.Sum(x => x.Amount).Should().Be(sheet.TotalPayout);
        (receipts.Count, refunds.Count, drops.Count, payouts.Count).Should().Be((2, 2, 1, 1));
        (sheet.CashInCount, sheet.CashOutCount, sheet.DropCount, sheet.PayoutCount).Should().Be((2, 2, 1, 1), "số dòng ở phiếu đếm cùng điều kiện với tổng");
        payouts.Single().Should().Match<App.Modules.PMS.Application.DTO.ShiftCashLineDTO>(x => x.Content == "Mua nước" && x.Note == "Anh Nam" && x.Amount == 40_000m);
        receipts.Select(x => x.Id).Should().BeInDescendingOrder("mới nhất trước");
        receipts.Should().Contain(x => x.DateSystem == new DateTime(2025, 12, 1) && x.CreatedDate.Year == 2026, "dòng thu / hoàn mang ngày hệ thống của giao dịch, tách khỏi giờ thật");
        receipts.Concat(refunds).Should().OnlyContain(x => x.DateSystem != null, "giao dịch luôn có ngày hệ thống");
        drops.Single().DateSystem.Should().Be(new DateTime(2025, 12, 1), "khoản nộp két mang ngày hệ thống lúc ghi (decisions #43)");
        payouts.Single().DateSystem.Should().BeNull("khoản có từ trước khi có cột: trống, màn rơi về giờ thật");

        (await _rig.Request().Service.GetCashLines(new Lines(4))).Status.Should().BeFalse("loại khoản ngoài 0…3");
        (await _rig.Request().Service.GetCashLines(new Lines(-1))).Status.Should().BeFalse();
        (await _rig.Request(ShiftRig.Owner + 1).Service.GetCashLines(new Lines(0))).Message.Should().Be("Bạn chưa mở ca", "người khác không đọc được ca của chủ ca");

        _rig.SetSetting(1, threshold: 10_000m);
        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = sheet.ExpectedCash, DifferenceReason = "Thiếu", RequestId = "c-lines" });
        (await _rig.Request().Service.GetCashLines(new Lines(0))).Status.Should().BeFalse("ca chờ duyệt: số két không hiện");
    }

    [Fact]
    public async Task NgayHeThong_GhiLucMoCa_VaLucDongCa_KhongChanMoCaKhiChuaCoNgay()
    {
        await _rig.OpenAsync(ShiftRig.Owner, 100m);                                      // chưa có TimeSystem: vẫn mở được, cột trống
        _rig.ShiftsWithDate("BusinessDate", null).Should().Be(1, "khách sạn chưa có ngày hệ thống ⇒ không chặn, chỉ để trống");

        _rig.SetSystemDate("2026-12-01");
        (await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 100m, ExpectedCashSeen = 100m, RequestId = "bd-close-0" })).Status.Should().BeTrue();
        _rig.ShiftsWithDate("ClosedBusinessDate", "2026-12-01").Should().Be(1, "đóng ca chép ngày hệ thống lúc đóng");
        _rig.ShiftsWithDate("BusinessDate", null).Should().Be(1, "ca mở trước khi có ngày hệ thống giữ cột trống");

        (await _rig.Request().Service.Open(_rig.OpenCommand(100m, "bd-open-2"))).Status.Should().BeTrue();   // ca mới mở lúc ngày hệ thống 01/12 (RequestId mới: lệnh cũ trả lại kết quả đã lưu)
        _rig.ShiftsWithDate("BusinessDate", "2026-12-01").Should().Be(1, "Mở ca chép ngày hệ thống lúc mở");
        var current = (await _rig.Request().Service.GetCurrent()).Data;
        current.BusinessDate.Should().Be(new DateTime(2026, 12, 1));
    }

    private sealed class Lines : ShiftCashLinesCommand
    {
        public Lines(int kind) { Kind = kind; PageIndex = 1; PageSize = 50; }
    }

    [Fact]
    public async Task NgayHeThong_RutYeuCau_GhiNgayQuyetDinhVaKhongChanKhiChuaCoNgay()
    {
        await _rig.OpenAsync(ShiftRig.Owner, 100m);
        _rig.SetSetting(1, threshold: 10m);
        await _rig.Request().Service.ViewDifference(View(40m));
        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 40m, ExpectedCashSeen = 100m, DifferenceReason = "Mất", RequestId = "c1" });   // chưa có ngày hệ thống: vẫn gửi được, cột trống
        _rig.Base.Rows("SELECT BusinessDate IS NULL FROM \"ShiftCloseRequest\"").Should().Equal("1");
        _rig.Base.Rows("SELECT FirstCountedBusinessDate IS NULL FROM \"Shift\"").Should().Equal("1");

        _rig.SetSystemDate("2026-12-04");
        (await _rig.Request().Service.WithdrawClose(new WithdrawShiftCloseCommand { WithdrawReason = "Đếm nhầm", RequestId = "w1" })).Status.Should().BeTrue();

        _rig.Base.Rows("SELECT BusinessDate IS NULL, substr(DecidedBusinessDate, 1, 10) FROM \"ShiftCloseRequest\"").Should().Equal("1|2026-12-04");
    }

    [Fact]
    public async Task RutYeuCau_VeOpen_YeuCauWithdrawn_NhatKyKemLyDo()
    {
        await _rig.OpenAsync(ShiftRig.Owner, 100m);
        _rig.SetSetting(1, threshold: 10m);
        await _rig.Request().Service.ViewDifference(View(40m));
        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 40m, ExpectedCashSeen = 100m, DifferenceReason = "Mất", RequestId = "c1" });
        var request = _rig.Request();

        var response = await request.Service.WithdrawClose(new WithdrawShiftCloseCommand { WithdrawReason = " Đếm nhầm ", RequestId = "w1" });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Rows("SELECT Status FROM \"Shift\"").Should().Equal("0");
        _rig.Base.Rows("SELECT Status, DecisionNote, UpdatedUser FROM \"ShiftCloseRequest\"").Should().Equal($"3|Đếm nhầm|{ShiftRig.Owner}");
        _rig.Base.Rows("SELECT Action FROM \"Log\"").Should().Contain(x => x.StartsWith("WithdrawClose:") && x.Contains("Đếm nhầm"));
        request.Events.Events.Should().BeEmpty();

        var twice = await _rig.Request().Service.WithdrawClose(new WithdrawShiftCloseCommand { WithdrawReason = "x", RequestId = "w2" });
        twice.Data.ResultCode.Should().Be("ERR-STATE", "ca đã về Open (R-10-02-29)");
    }

    [Fact]
    public async Task GetCurrent_KhongTraSoKet_DanhSachVanAn()
    {
        var shiftId = await OpenWithCashAsync();
        await _rig.Request().Service.ViewDifference(View(1_200_000m));

        var current = await _rig.Request().Service.GetCurrent();
        current.Data.HasViewedDifference.Should().BeTrue();
        typeof(App.Modules.PMS.Application.DTO.ShiftCurrentDTO).GetProperties().Select(x => x.Name).Should().NotContain(["Difference", "ExpectedCash", "TotalCashIn", "DifferenceThreshold", "LastViewedCountedCash"], "số két chỉ đọc qua GetCloseSheet (quyền Close)");

        var mine = await _rig.Request().Service.SearchPagedAsync(new ShiftSearchPagedCommand { Unclosed = true });
        var row = mine.Data.Single(x => x.Id == shiftId);
        (row.ExpectedCash, row.CountedCash, row.Difference, row.FirstCountedCash).Should().Be((null, null, null, null));

        var manager = await _rig.Request(ShiftRig.Manager).Service.SearchPagedAsync(new ShiftSearchPagedCommand { Unclosed = true });
        manager.Data.Single(x => x.Id == shiftId).FirstCountedCash.Should().Be(1_200_000m, "người khác thấy số đếm lần đầu (R-10-05-9)");
    }

    [Fact]
    public async Task GetCurrent_CaChoDuyet_TraNoiDungYeuCau()
    {
        await OpenWithCashAsync();
        _rig.SetSetting(1, threshold: 10_000m);
        await _rig.Request().Service.ViewDifference(View(1_200_000m));
        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_200_000m, ExpectedCashSeen = Expected, DifferenceReason = "Thiếu", RequestId = "c-pending" });

        var current = await _rig.Request().Service.GetCurrent();

        current.Data.Status.Should().Be(EShiftStatus.PendingClose);
        current.Data.RequestCountedCash.Should().Be(1_200_000m);
    }
}
