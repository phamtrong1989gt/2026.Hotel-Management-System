using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Shift;
using PTCore.Common;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>
/// Đọc (R-10-08-9, 24…28): ngữ cảnh + hai bảng + một khoản; ĐẾM MÙ (không DTO nào của module mang tổng / tiền kỳ vọng — A-108); IDOR khách sạn khác;
/// điểm nối báo cáo bàn giao #26: khối 5a / 5b cắt trần 200 khoản MỚI NHẤT + DropCount / PayoutCount, tổng tính trên MỌI khoản (R88).
/// </summary>
public sealed class ShiftCashMovementReadTests : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly CashRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData(typeof(ShiftCashMovementContextDTO))]
    [InlineData(typeof(ShiftCashMovementItemDTO))]
    [InlineData(typeof(ShiftCashMovementSaveResultDTO))]
    public void DemMu_KhongDtoNaoMangTongHayTienKyVong(Type dto)
    {
        string[] forbidden = ["ExpectedCash", "TotalDrop", "TotalPayout", "TotalCashIn", "TotalCashOut", "OpeningCash", "Difference", "CountedCash"];
        dto.GetProperties().Select(p => p.Name).Should().NotIntersectWith(forbidden, "đếm mù A-108 / R-10-08-9: chỉ từng khoản");
    }

    [Fact]
    public async Task NguCanh_ChuaCoCa_HasShiftFalse_CoCa_TraCa_DemKhoanChoCuaKhachSan()
    {
        var none = await _rig.Request().Service.GetContext();
        none.Data.HasShift.Should().BeFalse();
        none.Data.PendingCount.Should().Be(0);

        _rig.SetLimit(1, 100m);
        var mine = await _rig.OpenAsync();
        var other = await _rig.OpenAsync(ShiftRig.OtherOwner);
        await _rig.AddAsync(CashRig.Payout(500m, "p1"));
        await _rig.AddAsync(CashRig.Payout(500m, "p2"), ShiftRig.OtherOwner);
        await _rig.AddAsync(CashRig.Payout(50m, "p3"));   // không vượt ⇒ không chờ
        await _rig.OpenAsync(ShiftRig.Manager, departmentId: ShiftRig.Dept2);
        _rig.SetLimit(2, 1m);
        await _rig.AddAsync(CashRig.Payout(500m, "h2"), ShiftRig.Manager, ShiftRig.Dept2);   // khách sạn khác ⇒ không đếm

        var context = await _rig.Request().Service.GetContext();

        context.Data.HasShift.Should().BeTrue();
        context.Data.ShiftId.Should().Be(mine);
        context.Data.ShiftStatus.Should().Be(EShiftStatus.Open);
        context.Data.OpenedAt.Should().NotBeNull();
        context.Data.PendingCount.Should().Be(2);
        other.Should().NotBe(mine);
    }

    [Fact]
    public async Task NguCanh_TraHanMucChiCuaKhachSan_ChuaDatThiTrong()
    {
        // A-181: hộp ghi khoản cảnh báo vượt hạn mức TRƯỚC khi ghi nên GetContext phải mang hạn mức CF-19 của đúng khách sạn.
        _rig.SetLimit(1, null);
        _rig.SetLimit(2, 7m);
        await _rig.OpenAsync();

        (await _rig.Request().Service.GetContext()).Data.PayoutApprovalLimit.Should().BeNull();

        _rig.SetLimit(1, 500_000m);
        (await _rig.Request().Service.GetContext()).Data.PayoutApprovalLimit.Should().Be(500_000m);
    }

    [Fact]
    public async Task KhoanCuaCa_ChiCaChuaDongCuaChinhMinh_MoiNhatTruoc_LocLoaiXacNhanNgay()
    {
        _rig.SetLimit(1, 100m);
        await _rig.OpenAsync();
        await _rig.OpenAsync(ShiftRig.OtherOwner);
        var a = await _rig.AddAsync(CashRig.Drop(10m, "a"));
        var b = await _rig.AddAsync(CashRig.Payout(500m, "b"));
        var c = await _rig.AddAsync(CashRig.Payout(20m, "c"));
        await _rig.AddAsync(CashRig.Drop(10m, "x"), ShiftRig.OtherOwner);
        var service = _rig.Request().Service;

        var all = await service.SearchPagedAsync(new ShiftCashMovementSearchPagedCommand());
        all.Data.Select(x => x.Id).Should().Equal(c, b, a);
        all.Total.Should().Be(3);
        (await service.SearchPagedAsync(new() { Type = 0 })).Data.Select(x => x.Id).Should().Equal(a);
        (await service.SearchPagedAsync(new() { ApprovalStatus = 0 })).Data.Select(x => x.Id).Should().Equal(b);
        var today = DateOnly.FromDateTime(AppClock.Now);
        (await service.SearchPagedAsync(new() { CreatedDateFrom = today, CreatedDateTo = today })).Data.Should().HaveCount(3);
        (await service.SearchPagedAsync(new() { CreatedDateFrom = today.AddDays(1) })).Data.Should().BeEmpty();
        var bad = await service.SearchPagedAsync(new() { CreatedDateFrom = today, CreatedDateTo = today.AddDays(-1) });
        bad.Status.Should().BeFalse();
        bad.Field.Should().Be("CreatedDateTo");
        (await service.SearchPagedAsync(new() { Type = 7 })).Status.Should().BeFalse();
    }

    [Fact]
    public async Task KhoanCuaCa_LocKhoangNgay_TheoNgayHeThongLucGhi_KhoanCuChuaCoThiTheoNgayThat()
    {
        var shiftId = await _rig.OpenAsync();
        var seededOnSystemDay = _rig.Shift.Movement(shiftId, 0, 10m, "a", businessDate: "2026-12-01 00:00:00");   // giờ thật seed = 2026-01-01; ngày hệ thống 01/12
        var legacy = _rig.Shift.Movement(shiftId, 0, 20m, "b");                                          // chưa có ngày hệ thống ⇒ theo ngày thật 01/01
        var service = _rig.Request().Service;

        (await service.SearchPagedAsync(new() { CreatedDateFrom = new DateOnly(2026, 12, 1), CreatedDateTo = new DateOnly(2026, 12, 1) })).Data.Select(x => x.Id).Should().Contain(seededOnSystemDay).And.NotContain(legacy);
        (await service.SearchPagedAsync(new() { CreatedDateFrom = new DateOnly(2026, 1, 1), CreatedDateTo = new DateOnly(2026, 1, 1) })).Data.Select(x => x.Id).Should().Contain(legacy).And.NotContain(seededOnSystemDay, "ngày thật 01/01 không còn là ngày của khoản có ngày hệ thống 01/12");
    }

    [Fact]
    public async Task KhoanCuaCa_ChuaCoCa_DanhSachRong()
    {
        var page = await _rig.Request().Service.SearchPagedAsync(new());
        page.Status.Should().BeTrue();
        page.Data.Should().BeEmpty();
    }

    [Fact]
    public async Task ChiChoXacNhan_MoiCaChuaDong_CuNhatTruoc_IsMine_BoKhoanHuyQuyetNopKet_KhachSanKhac()
    {
        _rig.SetLimit(1, 100m);
        await _rig.OpenAsync();
        await _rig.OpenAsync(ShiftRig.OtherOwner);
        var first = await _rig.AddAsync(CashRig.Payout(500m, "p1"));
        var second = await _rig.AddAsync(CashRig.Payout(600m, "p2"), ShiftRig.OtherOwner);
        var voided = await _rig.AddAsync(CashRig.Payout(700m, "p3"));
        await _rig.Request().Service.Void(CashRig.Void(voided));
        var decided = await _rig.AddAsync(CashRig.Payout(800m, "p4"), ShiftRig.OtherOwner);
        await _rig.Request(ShiftRig.Manager).Service.Confirm(CashRig.Decide(decided));
        await _rig.AddAsync(CashRig.Drop(900m, "d"));
        await _rig.OpenAsync(ShiftRig.Manager, departmentId: ShiftRig.Dept2);
        _rig.SetLimit(2, 1m);
        await _rig.AddAsync(CashRig.Payout(500m, "h2"), ShiftRig.Manager, ShiftRig.Dept2);

        var page = await _rig.Request(ShiftRig.Owner).Service.SearchPendingAsync(new());

        page.Data.Select(x => x.Id).Should().Equal(first, second);
        page.Data.Select(x => x.IsMine).Should().Equal(true, false);
        page.Data.Select(x => x.CreatedUser).Should().Equal(ShiftRig.Owner, ShiftRig.OtherOwner);
    }

    [Fact]
    public async Task ChiChoXacNhan_CaDaDong_KhongHien()
    {
        var shiftId = await _rig.OpenAsync();
        _rig.Shift.PendingPayout(shiftId, 500m);
        _rig.Shift.Base.Execute($"UPDATE \"Shift\" SET Status = 1 WHERE Id = {shiftId}");

        (await _rig.Request(ShiftRig.Manager).Service.SearchPendingAsync(new())).Data.Should().BeEmpty();
        (await _rig.Request(ShiftRig.Manager).Service.GetContext()).Data.PendingCount.Should().Be(0);
    }

    [Fact]
    public async Task XemKhoan_TraDuTruong_TenNguoiQuyetDinh_NguoiHuy()
    {
        _rig.SetLimit(1, 100m);
        await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Payout(500m, "p1"));
        await _rig.Request(ShiftRig.Manager).Service.Reject(CashRig.Decide(id, "Không hợp lệ"));

        var response = await _rig.Request(ShiftRig.Manager, namedUsers: true).Service.GetById(id);

        response.Status.Should().BeTrue();
        response.Data.Amount.Should().Be(500m);
        response.Data.ApprovalStatus.Should().Be(EShiftCashApprovalStatus.Rejected);
        response.Data.DecidedByUserId.Should().Be(ShiftRig.Manager);
        response.Data.DecidedByName.Should().NotBeNullOrEmpty();
        response.Data.DecisionNote.Should().Be("Không hợp lệ");
        response.Data.IsMine.Should().BeFalse();
    }

    [Fact]
    public async Task XemKhoan_KhachSanKhac_403_KhongCon_KhongTonTai()
    {
        await _rig.OpenAsync(ShiftRig.OtherOwner, departmentId: ShiftRig.Dept2);
        var foreign = await _rig.AddAsync(CashRig.Drop(10m, "h2"), ShiftRig.OtherOwner, ShiftRig.Dept2);
        var request = _rig.Request();

        var response = await request.Service.GetById(foreign);

        response.Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        (await _rig.Request().Service.GetById(9999)).Message.Should().Be("Dữ liệu không tồn tại");
    }

    [Fact]
    public async Task BaoCaoBanGiao_Khoi5a5b_TranMoiKhoi_DemTongThat_TongTienTrenMoiKhoan()
    {
        var shiftId = await _rig.OpenAsync(opening: 1_000_000m);
        var max = ShiftService.MaxMovementsPerBlock;
        _rig.Shift.Base.SeedRaw("ShiftCashMovement", ("HotelId", 1), ("ShiftId", shiftId), ("Type", 0), ("Amount", "7777.0"), ("Reason", "nộp đã huỷ"), ("IsVoided", 1), ("VoidReason", "nhầm"), ("ApprovalStatus", null), ("CreatedDate", "2025-12-31 00:00:00"), ("CreatedUser", ShiftRig.Owner), ("UpdatedDate", Stamp), ("UpdatedUser", ShiftRig.Owner));   // cũ nhất, đã huỷ: đếm nhưng không cộng
        for (var i = 0; i < max + 5; i++)
            _rig.Shift.Base.SeedRaw("ShiftCashMovement", ("HotelId", 1), ("ShiftId", shiftId), ("Type", 0), ("Amount", "100.0"), ("Reason", "nộp " + i), ("IsVoided", 0), ("ApprovalStatus", null), ("CreatedDate", Stamp), ("CreatedUser", ShiftRig.Owner));
        for (var i = 0; i < 3; i++)
            _rig.Shift.Base.SeedRaw("ShiftCashMovement", ("HotelId", 1), ("ShiftId", shiftId), ("Type", 1), ("Amount", "1000.0"), ("Reason", "chi " + i), ("IsVoided", 0), ("ApprovalStatus", i == 0 ? 2 : null), ("CreatedDate", Stamp), ("CreatedUser", ShiftRig.Owner));

        var (expected, drop, payout, report) = await _rig.ShiftNumbersAsync(shiftId);

        report.Drops.Should().HaveCount(max);
        report.DropCount.Should().Be(max + 6, "đếm cả khoản đã huỷ (danh sách hiện cả khoản huỷ)");
        report.Drops[0].Reason.Should().Be("nộp 5", "giữ 200 khoản MỚI NHẤT, sắp tăng dần");
        report.Payouts.Should().HaveCount(3);
        report.PayoutCount.Should().Be(3);
        drop.Should().Be((max + 5) * 100m, "tổng tính trên MỌI khoản chưa huỷ, không trên danh sách đã cắt");
        report.Drops.Should().NotContain(x => x.IsVoided, "khoản huỷ cũ nhất nằm ngoài 200 khoản mới nhất");
        (await _rig.ForceExpectedAsync(shiftId, "fv-cap")).Should().Be(expected!.Value, "báo cáo và ComputeCashAsync dùng CÙNG hàm tổng");
        payout.Should().Be(2_000m, "khoản Bị từ chối không trừ");
        expected.Should().Be(1_000_000m - (max + 5) * 100m - 2_000m);
    }

    [Fact]
    public async Task BaoCaoBanGiao_ChuCaCuaCaChuaDong_KhongNhanKhoi5a5b_VaKhongSoTien()
    {
        var shiftId = await _rig.OpenAsync();
        await _rig.AddAsync(CashRig.Drop(10m, "d"));

        var report = await _rig.Shift.Request(ShiftRig.Owner).Service.GetById(shiftId);

        report.Data.NumbersHidden.Should().BeTrue();
        report.Data.Drops.Should().BeEmpty();
        report.Data.DropCount.Should().Be(0);
        report.Data.ExpectedCash.Should().BeNull();
        report.Data.TotalDrop.Should().BeNull();
    }
}
