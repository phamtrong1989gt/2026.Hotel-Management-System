using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Shift;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>
/// Hành vi K33 «Huỷ khoản», K34 «Xác nhận», K35 «Từ chối» (R-10-08-12…18, 28, 31): tiền kỳ vọng do Shift tính đổi đúng sau huỷ / xác nhận / từ chối (DEV CHỐT 2), khoản Bị từ chối / đã huỷ / đã quyết ⇒ ERR-STATE,
/// người xác nhận trùng người chi ⇒ SAME_USER, chỉ chủ ca huỷ, IDOR khoản của khách sạn khác ⇒ 403 (vi phạm ghi vào ngữ cảnh) và không đổi gì.
/// </summary>
public sealed class ShiftCashMovementVoidDecideTests : IDisposable
{
    private readonly CashRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Ca của Owner mở 1.000.000, hạn mức 500.000, một khoản Chi 600.000 Chờ xác nhận.</summary>
    private async Task<(int ShiftId, int MovementId)> PendingAsync()
    {
        _rig.SetLimit(1, 500_000m);
        var shiftId = await _rig.OpenAsync(opening: 1_000_000m);
        var id = await _rig.AddAsync(CashRig.Payout(600_000m, "seed-pending"));
        return (shiftId, id);
    }

    [Fact]
    public async Task NgayHeThong_QuyetDinhVaHuy_GhiNgayHeThongTungLan()
    {
        _rig.Shift.SetSystemDate("2026-12-01");
        var (_, pendingId) = await PendingAsync();
        _rig.Shift.SetSystemDate("2026-12-02");
        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(pendingId))).Status.Should().BeTrue();
        _rig.Row(pendingId, "substr(BusinessDate, 1, 10), substr(DecidedBusinessDate, 1, 10), VoidedBusinessDate IS NULL").Should().Equal("2026-12-01|2026-12-02|1");

        _rig.Shift.SetSystemDate("2026-12-05");
        (await _rig.Request().Service.Void(CashRig.Void(pendingId, "Ghi nhầm"))).Status.Should().BeTrue();
        _rig.Row(pendingId, "substr(VoidedBusinessDate, 1, 10)").Should().Equal("2026-12-05");

        var dto = (await _rig.Request().Service.GetById(pendingId)).Data;
        (dto.BusinessDate, dto.DecidedBusinessDate, dto.VoidedBusinessDate).Should().Be((new DateTime(2026, 12, 1), new DateTime(2026, 12, 2), new DateTime(2026, 12, 5)));
    }

    // ── K33 Huỷ ──

    [Fact]
    public async Task Huy_NopKet_TienKyVongTraLai_DongVanCon_GhiLyDo_NguoiHuy()
    {
        var shiftId = await _rig.OpenAsync(opening: 1_000_000m);
        var id = await _rig.AddAsync(CashRig.Drop(200_000m, "d1"));
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(800_000m);

        var response = await _rig.Request().Service.Void(CashRig.Void(id, "  Ghi nhầm  "));

        response.Status.Should().BeTrue(response.Message);
        response.Data.IsVoided.Should().BeTrue();
        _rig.Row(id, "IsVoided, VoidReason, UpdatedUser, UpdatedDate IS NOT NULL").Should().Equal($"1|Ghi nhầm|{ShiftRig.Owner}|1");
        _rig.Movements().Should().Be(1, "huỷ KHÔNG xoá dòng (R-10-08-13)");
        var numbers = await _rig.ShiftNumbersAsync(shiftId);
        numbers.Expected.Should().Be(1_000_000m);
        numbers.Drop.Should().Be(0m);
        numbers.Report.Drops.Should().ContainSingle().Which.IsVoided.Should().BeTrue("khoản đã huỷ vẫn hiện ở báo cáo bàn giao");
        (await _rig.ForceExpectedAsync(shiftId, "fv")).Should().Be(1_000_000m);
        _rig.Shift.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id").Should().Contain("Đã huỷ: không → có");
    }

    [Fact]
    public async Task Huy_KhoanChoXacNhan_DuocPhep_CaHetKhoanCho_TienKyVongTraLai()
    {
        var (shiftId, id) = await PendingAsync();
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(400_000m);

        var response = await _rig.Request().Service.Void(CashRig.Void(id));

        response.Status.Should().BeTrue();
        (await _rig.Shift.Request().Service.GetCurrent()).Data.PendingPayoutCount.Should().Be(0);
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(1_000_000m);
    }

    [Fact]
    public async Task Huy_LanHai_ErrState_LuuTheoRequestId()
    {
        await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Drop(10m, "d1"));
        (await _rig.Request().Service.Void(CashRig.Void(id, requestId: "v1"))).Status.Should().BeTrue();

        var again = await _rig.Request().Service.Void(CashRig.Void(id, requestId: "v2"));

        again.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Shift.Base.Rows("SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 'v2'").Should().Equal("ERR-STATE");
    }

    [Fact]
    public async Task Huy_KhoanBiTuChoi_ErrState_KhongDoiGi()
    {
        var (_, id) = await PendingAsync();
        (await _rig.Request(ShiftRig.Manager).Service.Reject(CashRig.Decide(id))).Status.Should().BeTrue();

        var response = await _rig.Request().Service.Void(CashRig.Void(id));

        response.Data.ResultCode.Should().Be("ERR-STATE", "Bị từ chối là trạng thái cuối (R-10-08-18)");
        _rig.Row(id, "IsVoided, ApprovalStatus").Should().Equal("0|2");
    }

    [Fact]
    public async Task Huy_KhoanDaXacNhan_DuocPhep()
    {
        var (shiftId, id) = await PendingAsync();
        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id))).Status.Should().BeTrue();

        (await _rig.Request().Service.Void(CashRig.Void(id))).Status.Should().BeTrue("KT.DaXacNhan → KT.DaHuy được phép (R-10-08-12)");
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(1_000_000m);
    }

    [Fact]
    public async Task Huy_KhongPhaiChuCa_NotShiftOwner_KhongLuuRequestId()
    {
        await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Drop(10m, "d1"));

        var response = await _rig.Request(ShiftRig.Manager).Service.Void(CashRig.Void(id, requestId: "x"));

        response.Data.ResultCode.Should().Be("NOT_SHIFT_OWNER");
        _rig.Requests("x").Should().Be(0);
        _rig.Row(id, "IsVoided").Should().Equal("0");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Huy_ThieuLyDo_LoiTheoO(string? reason)
    {
        await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Drop(10m, "d1"));
        var response = await _rig.Request().Service.Void(CashRig.Void(id, reason));
        response.Field.Should().Be("VoidReason");
        response.Data.ResultCode.Should().Be("VOID_REASON_REQUIRED");
        response.Message.Should().Be("Vui lòng nhập lý do huỷ.");
        _rig.Row(id, "IsVoided").Should().Equal("0");
    }

    [Fact]
    public async Task Huy_CaChoDuyetDong_CaChoDuyet()
    {
        var shiftId = await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Drop(10m, "d1"));
        _rig.Shift.Base.Execute($"UPDATE \"Shift\" SET Status = 2 WHERE Id = {shiftId}");

        (await _rig.Request().Service.Void(CashRig.Void(id))).Data.ResultCode.Should().Be("CA_CHO_DUYET");
        _rig.Row(id, "IsVoided").Should().Equal("0");
    }

    [Fact]
    public async Task Huy_CaDongTrongLucChoKhoa_ErrState()
    {
        var shiftId = await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Drop(10m, "d1"));

        var response = await _rig.Request(beforeShiftLock: $"UPDATE \"Shift\" SET Status = 1 WHERE Id = {shiftId}").Service.Void(CashRig.Void(id));

        response.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Row(id, "IsVoided").Should().Equal("0");
    }

    [Fact]
    public async Task Huy_KhoanKhachSanKhac_403_HotelMismatch_KhongDoi()
    {
        await _rig.OpenAsync(ShiftRig.OtherOwner, departmentId: ShiftRig.Dept2);
        var foreign = await _rig.AddAsync(CashRig.Drop(10m, "h2"), ShiftRig.OtherOwner, ShiftRig.Dept2);
        await _rig.OpenAsync();
        var request = _rig.Request();

        var response = await request.Service.Void(CashRig.Void(foreign, requestId: "idor"));

        response.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Id khoản khách sạn khác ⇒ 403 qua HotelScopeViolationFilter");
        _rig.Row(foreign, "IsVoided").Should().Equal("0");
        _rig.Requests("idor").Should().Be(0);
    }

    [Fact]
    public async Task Huy_KhoanKhongCon_NotFound()
    {
        await _rig.OpenAsync();
        (await _rig.Request().Service.Void(CashRig.Void(9999))).Data.ResultCode.Should().Be("NOT_FOUND");
    }

    // ── K34 / K35 ──

    [Fact]
    public async Task XacNhan_NguoiThuHai_DaXacNhan_VanTruKyVong()
    {
        var (shiftId, id) = await PendingAsync();

        var response = await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id, " Có hoá đơn "));

        response.Status.Should().BeTrue();
        response.Data.ApprovalStatus.Should().Be(EShiftCashApprovalStatus.Confirmed);
        _rig.Row(id, "ApprovalStatus, DecidedByUserId, DecisionNote, DecidedAt IS NOT NULL, UpdatedDate IS NULL").Should().Equal($"1|{ShiftRig.Manager}|Có hoá đơn|1|1");
        (await _rig.ShiftNumbersAsync(shiftId)).Expected.Should().Be(400_000m, "Đã xác nhận vẫn trừ");
        (await _rig.ForceExpectedAsync(shiftId, "fv")).Should().Be(400_000m);
        _rig.Shift.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id").Should().Contain("Xác nhận: Chờ xác nhận → Đã xác nhận");
    }

    [Fact]
    public async Task TuChoi_KhongConTruKyVong_HaiDuongCuaShiftCungDoi_VaMoKhoaDongCa()
    {
        var (shiftId, id) = await PendingAsync();

        var response = await _rig.Request(ShiftRig.Manager).Service.Reject(CashRig.Decide(id, "Không có chứng từ"));

        response.Status.Should().BeTrue();
        _rig.Row(id, "ApprovalStatus, DecidedByUserId").Should().Equal($"2|{ShiftRig.Manager}");
        var numbers = await _rig.ShiftNumbersAsync(shiftId);
        numbers.Payout.Should().Be(0m, "Bị từ chối KHÔNG trừ (DEV CHỐT 2, OQ-M10-021)");
        numbers.Expected.Should().Be(1_000_000m);
        numbers.Report.Payouts.Should().ContainSingle().Which.ApprovalStatus.Should().Be(EShiftCashApprovalStatus.Rejected);
        var view = await _rig.Shift.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 400_000m, RequestId = "view" });
        view.Status.Should().BeTrue(view.Message);
        view.Data.ExpectedCash.Should().Be(1_000_000m, "ComputeCashAsync của Shift bỏ khoản Bị từ chối");
        view.Data.Difference.Should().Be(-600_000m, "tiền đã ra mà không được công nhận ⇒ chênh lệch thiếu");
    }

    [Fact]
    public async Task XacNhan_ChinhNguoiChi_SameUser_KhongLuu_KhongDoi()
    {
        var (_, id) = await PendingAsync();

        var response = await _rig.Request(ShiftRig.Owner).Service.Confirm(CashRig.Decide(id, requestId: "self"));

        response.Data.ResultCode.Should().Be("SAME_USER");
        response.Message.Should().Be("Người xác nhận phải khác người chi.");
        _rig.Requests("self").Should().Be(0);
        _rig.Row(id, "ApprovalStatus, DecidedByUserId IS NULL").Should().Equal("0|1");
        (await _rig.Request(ShiftRig.Owner).Service.Reject(CashRig.Decide(id, requestId: "self2"))).Data.ResultCode.Should().Be("SAME_USER");
    }

    [Fact]
    public async Task XacNhan_KhoanDaQuyet_ErrState_TuChoiSauXacNhan_ErrState()
    {
        var (_, id) = await PendingAsync();
        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id, requestId: "c1"))).Status.Should().BeTrue();

        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id, requestId: "c2"))).Data.ResultCode.Should().Be("ERR-STATE");
        (await _rig.Request(ShiftRig.OtherOwner).Service.Reject(CashRig.Decide(id, requestId: "r1"))).Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Row(id, "ApprovalStatus").Should().Equal("1");
    }

    [Fact]
    public async Task XacNhan_KhoanDaHuy_ErrState()
    {
        var (_, id) = await PendingAsync();
        (await _rig.Request().Service.Void(CashRig.Void(id))).Status.Should().BeTrue();

        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id))).Data.ResultCode.Should().Be("ERR-STATE");
    }

    [Fact]
    public async Task XacNhan_KhoanGhiThang_KhongCho_ErrState()
    {
        await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Payout(10m, "p"));
        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id))).Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Row(id, "ApprovalStatus IS NULL").Should().Equal("1");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task XacNhan_ThieuGhiChu_LoiTheoO(string? note)
    {
        var (_, id) = await PendingAsync();
        var response = await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id, note));
        response.Field.Should().Be("DecisionNote");
        response.Data.ResultCode.Should().Be("DECISION_NOTE_REQUIRED");
        response.Message.Should().Be("Vui lòng nhập ghi chú.");
    }

    [Fact]
    public async Task XacNhan_KhoanKhachSanKhac_403_KhongDoi()
    {
        _rig.SetLimit(2, 1m);
        await _rig.OpenAsync(ShiftRig.OtherOwner, departmentId: ShiftRig.Dept2);
        var foreign = await _rig.AddAsync(CashRig.Payout(10m, "h2"), ShiftRig.OtherOwner, ShiftRig.Dept2);
        var request = _rig.Request(ShiftRig.Manager);

        var response = await request.Service.Reject(CashRig.Decide(foreign, requestId: "idor"));

        response.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.Row(foreign, "ApprovalStatus").Should().Equal("0");
    }

    [Fact]
    public async Task XacNhan_GuiLaiCungRequestId_ErrDup_KhongGhiLanHai()
    {
        var (_, id) = await PendingAsync();
        (await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id, requestId: "same"))).Status.Should().BeTrue();

        var again = await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(id, requestId: "same"));

        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.IsDuplicate.Should().BeTrue();
        _rig.Shift.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{id}' AND Action LIKE 'ConfirmCashMovement%'").Should().Be(1);
    }
}
