using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Shift;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>
/// Hành vi K32 «Ghi khoản» (F-10-08 R-10-08-2…11, 20, 22) — MỖI nhánh tiền một test (lessons #29): tiền mặt kỳ vọng do SHIFT tính đổi đúng (báo cáo bàn giao + ComputeCashAsync qua ForceViewDifference),
/// hạn mức CF-19 bằng / vượt / trống, Nộp két không áp hạn mức, số tiền nguyên đồng, lý do / người nhận, ca không Open, ERR-STATE / ERR-BUSY / ERR-DUP và thứ tự khoá TX-14.
/// </summary>
public sealed class ShiftCashMovementAddTests : IDisposable
{
    private readonly CashRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task NgayHeThong_GhiLucGhiKhoan_ChepVaoBusinessDate_KhongChanKhiChuaCoNgay()
    {
        await _rig.OpenAsync(opening: 1_000_000m);
        (await _rig.Request().Service.Add(CashRig.Drop(100_000m, "bd-1"))).Status.Should().BeTrue("chưa có ngày hệ thống vẫn ghi được");
        _rig.Shift.Base.Count("SELECT COUNT(*) FROM \"ShiftCashMovement\" WHERE BusinessDate IS NULL").Should().Be(1);

        _rig.Shift.SetSystemDate("2026-12-01");
        (await _rig.Request().Service.Add(CashRig.Payout(50_000m, "bd-2"))).Status.Should().BeTrue();
        _rig.Shift.Base.Count("SELECT COUNT(*) FROM \"ShiftCashMovement\" WHERE BusinessDate LIKE '2026-12-01%'").Should().Be(1, "khoản ghi sau khi có ngày hệ thống mang ngày đó");
        _rig.Shift.Base.Count("SELECT COUNT(*) FROM \"ShiftCashMovement\" WHERE BusinessDate IS NULL").Should().Be(1, "khoản cũ giữ cột trống");
    }

    [Fact]
    public async Task NopKet_GhiThang_TienKyVongGiamDungSoTien_QuaHaiDuongCuaShift()
    {
        var shiftId = await _rig.OpenAsync(opening: 1_000_000m);
        var request = _rig.Request();

        var response = await request.Service.Add(CashRig.Drop(200_000m, "d1"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.ApprovalStatus.Should().BeNull();
        response.Data.OverLimit.Should().BeFalse();
        _rig.Row(response.Data.MovementId, "HotelId, ShiftId, Type, CAST(Amount AS REAL), IsVoided, ApprovalStatus IS NULL, Recipient IS NULL, CreatedUser").Should().Equal($"1|{shiftId}|0|200000|0|1|1|{ShiftRig.Owner}");
        var numbers = await _rig.ShiftNumbersAsync(shiftId);
        numbers.Expected.Should().Be(800_000m);
        numbers.Drop.Should().Be(200_000m);
        numbers.Payout.Should().Be(0m);
        (await _rig.ForceExpectedAsync(shiftId, "fv1")).Should().Be(800_000m);
        request.Journal.Should().HaveCount(2);   // TX-14: chia sẻ TimeSystem TRƯỚC, độc quyền Shift SAU, cả hai trong giao dịch
        request.Journal[0].Should().StartWith("time:").And.EndWith("tx=True");
        request.Journal[1].Should().Be($"shift:{shiftId}:tx=True");
        _rig.Shift.Base.Rows($"SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 'd1'").Should().Equal("OK");
        _rig.Shift.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{response.Data.MovementId}' ORDER BY Id").Should().Contain(x => x.StartsWith("AddCashMovement")).And.Contain("Số tiền: → 200.000");
    }

    [Fact]
    public async Task Chi_BangHanMuc_GhiThang_KhongCho_VaTruKyVong()
    {
        _rig.SetLimit(1, 500_000m);
        var shiftId = await _rig.OpenAsync(opening: 1_000_000m);

        var response = await _rig.Request().Service.Add(CashRig.Payout(500_000m, "p1"));

        response.Status.Should().BeTrue();
        response.Data.ApprovalStatus.Should().BeNull("bằng hạn mức thì KHÔNG vượt (R-10-08-10)");
        response.Data.OverLimit.Should().BeFalse();
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(500_000m);
    }

    [Fact]
    public async Task Chi_VuotHanMuc_ChoXacNhan_KhongChan_VanTruKyVong_VaChanDongCa()
    {
        _rig.SetLimit(1, 500_000m);
        var shiftId = await _rig.OpenAsync(opening: 1_000_000m);

        var response = await _rig.Request().Service.Add(CashRig.Payout(500_001m, "p1"));

        response.Status.Should().BeTrue();
        response.Data.ApprovalStatus.Should().Be(EShiftCashApprovalStatus.Pending);
        response.Data.OverLimit.Should().BeTrue();
        response.Data.PayoutApprovalLimit.Should().Be(500_000m);
        response.Message.Should().Be("Khoản chi vượt hạn mức 500.000, chờ người thứ hai xác nhận.");
        var numbers = await _rig.ShiftNumbersAsync(shiftId);
        numbers.Payout.Should().Be(500_001m, "Chờ xác nhận VẪN trừ — tiền đã ra khỏi két (DEV CHỐT 2)");
        numbers.Expected.Should().Be(499_999m);
        (await _rig.Shift.Request().Service.GetCurrent()).Data.PendingPayoutCount.Should().Be(1);
        var view = await _rig.Shift.Request().Service.ViewDifference(new() { CountedCash = 0m, RequestId = "v1" });
        view.Data.ResultCode.Should().Be("PENDING_PAYOUT", "còn khoản chờ ⇒ chưa đóng được ca (R-10-08-34)");
    }

    [Fact]
    public async Task Chi_HanMucTrong_GhiThang_DuSoLon()
    {
        _rig.SetLimit(1, null);
        await _rig.OpenAsync();

        var response = await _rig.Request().Service.Add(CashRig.Payout(9_000_000m, "p1"));

        response.Data.ApprovalStatus.Should().BeNull("CF-19 trống ⇒ mọi khoản ghi thẳng");
    }

    [Fact]
    public async Task Chi_ChuaCoDongShiftSetting_GhiThang()
    {
        await _rig.OpenAsync();
        (await _rig.Request().Service.Add(CashRig.Payout(9_000_000m, "p1"))).Data.ApprovalStatus.Should().BeNull();
    }

    [Fact]
    public async Task NopKet_KhongApHanMuc_DuVuot()
    {
        _rig.SetLimit(1, 500_000m);
        await _rig.OpenAsync();

        var response = await _rig.Request().Service.Add(CashRig.Drop(9_000_000m, "d1"));

        response.Data.ApprovalStatus.Should().BeNull("Nộp két không áp hạn mức (R-10-08-7)");
    }

    public static TheoryData<decimal?> BadAmounts => new() { null, 0m, -1m, 1.5m, 0.4m, 10_000_000_000_000m };

    [Theory]
    [MemberData(nameof(BadAmounts))]
    public async Task SoTien_KhongNguyenDong_HoacNgoaiMien_LoiTheoO_KhongGhi_KhongLuuRequestId(decimal? amount)
    {
        await _rig.OpenAsync();

        var response = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, amount, requestId: "bad"));

        response.Status.Should().BeFalse();
        response.Field.Should().Be("Amount");
        response.Data.ResultCode.Should().Be("AMOUNT_INVALID");
        response.Message.Should().Be("Số tiền phải là số nguyên lớn hơn 0.");
        _rig.Movements().Should().Be(0);
        _rig.Requests("bad").Should().Be(0);
    }

    [Fact]
    public async Task SoTien_Bien_1Dong_Va_13ChuSo_HopLe()
    {
        await _rig.OpenAsync(opening: 0m);
        (await _rig.Request().Service.Add(CashRig.Drop(1m, "d1"))).Status.Should().BeTrue();
        (await _rig.Request().Service.Add(CashRig.Drop(9_999_999_999_999m, "d2"))).Status.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LyDo_Trong_LoiTheoO(string? reason)
    {
        await _rig.OpenAsync();
        var response = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, reason, requestId: "r"));
        response.Field.Should().Be("Reason");
        response.Data.ResultCode.Should().Be("REQUIRED");
        response.Message.Should().Be("Vui lòng nhập lý do.");
        _rig.Movements().Should().Be(0);
    }

    [Fact]
    public async Task LyDo_Qua500_SauKhiCat_LoiTheoO_500ConKhoangTrangThiHopLe()
    {
        await _rig.OpenAsync();
        var tooLong = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, new string('a', 501), requestId: "r1"));
        tooLong.Field.Should().Be("Reason");
        tooLong.Data.ResultCode.Should().Be("LENGTH");
        var trimmed = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, "  " + new string('a', 498) + "  ", requestId: "r2"));
        trimmed.Status.Should().BeTrue();
        _rig.Row(trimmed.Data.MovementId, "LENGTH(Reason)").Should().Equal("498");
    }

    [Fact]
    public async Task NguoiNhan_GuiKemKhoanChi_TuChoi_KhongGhi()
    {
        await _rig.OpenAsync();
        var response = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.ChiTienMat, 10m, "Chi", "Kế toán", "r"));
        response.Field.Should().Be("Recipient");
        response.Data.ResultCode.Should().Be("RECIPIENT_INVALID");
        response.Message.Should().Be("Người nhận tối đa 200 ký tự.");
        _rig.Movements().Should().Be(0);
    }

    [Fact]
    public async Task NguoiNhan_NopKet_Qua200_TuChoi_ToanKhoangTrang_LuuNull_200_HopLe()
    {
        await _rig.OpenAsync();
        (await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, "Nộp", new string('b', 201), "r1"))).Field.Should().Be("Recipient");
        var blank = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, "Nộp", "    ", "r2"));
        _rig.Row(blank.Data.MovementId, "Recipient IS NULL").Should().Equal("1");
        var ok = await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, "Nộp", " " + new string('b', 200) + " ", "r3"));
        ok.Status.Should().BeTrue();
        _rig.Row(ok.Data.MovementId, "LENGTH(Recipient)").Should().Equal("200");
    }

    [Theory]
    [InlineData(null)]
    [InlineData((byte)5)]
    public async Task Loai_NgoaiHaiGiaTri_TypeInvalid(byte? type)
    {
        await _rig.OpenAsync();
        var response = await _rig.Request().Service.Add(CashRig.Add((EShiftCashMovementType?)type, 10m, requestId: "t"));
        response.Data.ResultCode.Should().Be("TYPE_INVALID");
        _rig.Movements().Should().Be(0);
        _rig.Requests("t").Should().Be(0);
    }

    [Fact]
    public async Task ChuaMoCa_CaChuaMo_KhongGhi_KhongLuuRequestId()
    {
        var response = await _rig.Request().Service.Add(CashRig.Drop(10m, "x"));
        response.Data.ResultCode.Should().Be("CA_CHUA_MO");
        response.Message.Should().Be("Bạn chưa mở ca");
        _rig.Requests("x").Should().Be(0);
    }

    [Fact]
    public async Task CaCuaNguoiKhac_KhongTinh_ChiCaCuaChinhMinh()
    {
        await _rig.OpenAsync(ShiftRig.OtherOwner);
        (await _rig.Request(ShiftRig.Owner).Service.Add(CashRig.Drop(10m, "x"))).Data.ResultCode.Should().Be("CA_CHUA_MO", "chỉ chủ ca ghi vào ca của chính mình (R-10-08-2)");
    }

    [Fact]
    public async Task CaChoDuyetDong_CaChoDuyet_KhongGhi_KhongLuuRequestId()
    {
        var shiftId = await _rig.OpenAsync();
        _rig.Shift.Base.Execute($"UPDATE \"Shift\" SET Status = 2 WHERE Id = {shiftId}");

        var response = await _rig.Request().Service.Add(CashRig.Drop(10m, "x"));

        response.Data.ResultCode.Should().Be("CA_CHO_DUYET");
        response.Message.Should().Be("Ca đang chờ duyệt đóng, chưa ghi được khoản này.");
        _rig.Movements().Should().Be(0);
        _rig.Requests("x").Should().Be(0);
    }

    [Fact]
    public async Task CaDoiTrongLucChoKhoa_ErrState_LuuTheoRequestId_KhongGhi_GuiLaiCungCau()
    {
        var shiftId = await _rig.OpenAsync();
        var request = _rig.Request(beforeShiftLock: $"UPDATE \"Shift\" SET Status = 1 WHERE Id = {shiftId}");

        var response = await request.Service.Add(CashRig.Drop(10m, "s1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        response.Message.Should().Be("Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.");
        _rig.Movements().Should().Be(0);
        _rig.Shift.Base.Rows("SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 's1'").Should().Equal("ERR-STATE");
        _rig.Shift.Base.Rows($"SELECT Status FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1");   // «người khác» đã đóng ca lúc lệnh chờ khoá; lệnh này không ghi gì
        var again = await _rig.Request().Service.Add(CashRig.Drop(10m, "s1"));
        again.Data.ResultCode.Should().Be("ERR-STATE", "gửi lại cùng RequestId trả kết quả ĐÃ LƯU");
        _rig.Movements().Should().Be(0);
    }

    [Fact]
    public async Task ChoKhoaTimeSystemQuaHan_ErrBusy_KhongLuu_KhongGhi()
    {
        await _rig.OpenAsync();
        var request = _rig.Request();
        request.Locks.TimeoutOnSystemTime = true;

        var response = await request.Service.Add(CashRig.Drop(10m, "b1"));

        response.Data.ResultCode.Should().Be("ERR-BUSY");
        response.Message.Should().Be("Hệ thống đang đóng ngày, thử lại sau ít phút");
        _rig.Requests("b1").Should().Be(0);
        _rig.Movements().Should().Be(0);
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ErrDup_KhongGhiLanHai_GiuCoVuotHanMuc()
    {
        _rig.SetLimit(1, 100m);
        var shiftId = await _rig.OpenAsync(opening: 1_000m);
        var first = await _rig.Request().Service.Add(CashRig.Payout(300m, "same"));

        var second = await _rig.Request().Service.Add(CashRig.Payout(300m, "same"));

        second.Status.Should().BeTrue();
        second.Data.IsDuplicate.Should().BeTrue();
        second.Data.ResultCode.Should().Be("ERR-DUP");
        second.Data.MovementId.Should().Be(first.Data.MovementId);
        second.Data.OverLimit.Should().BeTrue();
        second.Data.PayoutApprovalLimit.Should().Be(100m);
        _rig.Movements().Should().Be(1);
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(700m, "không trừ hai lần");
    }

    [Fact]
    public async Task RequestId_Trong_HoacQua64_LoiTheoO_KhongGhi()
    {
        await _rig.OpenAsync();
        (await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, requestId: " "))).Field.Should().Be("RequestId");
        (await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 10m, requestId: new string('x', 65)))).Field.Should().Be("RequestId");
        _rig.Movements().Should().Be(0);
    }

    [Fact]
    public async Task SauLanDemDau_DongMoi_MangDauGhiSauLanDemDau()
    {
        var shiftId = await _rig.OpenAsync();
        var before = await _rig.AddAsync(CashRig.Drop(10m, "a"));
        _rig.Shift.Base.Execute($"UPDATE \"Shift\" SET FirstCountedAt = '2000-01-01 00:00:00' WHERE Id = {shiftId}");
        var page = await _rig.Request().Service.SearchPagedAsync(new());
        page.Data.Single(x => x.Id == before).WrittenAfterFirstCount.Should().BeTrue("ghi sau mốc FirstCountedAt (R-10-08-27)");
        _rig.Shift.Base.Execute($"UPDATE \"Shift\" SET FirstCountedAt = '2999-01-01 00:00:00' WHERE Id = {shiftId}");
        (await _rig.Request().Service.SearchPagedAsync(new())).Data.Single(x => x.Id == before).WrittenAfterFirstCount.Should().BeFalse();
    }
}
