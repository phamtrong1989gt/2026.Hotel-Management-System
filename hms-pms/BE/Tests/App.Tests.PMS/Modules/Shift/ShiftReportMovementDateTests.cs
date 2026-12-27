namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// Báo cáo bàn giao, phần 5a / 5b: mỗi khoản Nộp két / Chi mang NGÀY HỆ THỐNG lúc ghi (<c>ShiftCashMovement.BusinessDate</c>) tách khỏi giờ đồng hồ (<c>CreatedDate</c>) —
/// giao diện ghép «ngày hệ thống + giờ». Trước đây máy chủ không gửi trường này nên báo cáo hiện ngày đồng hồ (review kiến trúc K3-7).
/// </summary>
public sealed class ShiftReportMovementDateTests : IDisposable
{
    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task KhoanNopVaChi_GuiNgayHeThong_KhiNgayHeThongTreHonDongHo()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        _rig.Movement(shiftId, 0, 200_000m, "Nộp két", recipient: "Kế toán", businessDate: "2026-01-01 00:00:00", createdDate: "2026-01-03 01:30:00");
        _rig.Movement(shiftId, 1, 40_000m, "Mua nước", businessDate: "2026-01-02 00:00:00", createdDate: "2026-01-03 02:00:00");

        var report = (await _rig.Request(ShiftRig.Manager).Service.GetById(shiftId)).Data;

        var drop = report.Drops.Should().ContainSingle().Subject;
        (drop.BusinessDate, drop.CreatedDate).Should().Be((new DateTime(2026, 1, 1), new DateTime(2026, 1, 3, 1, 30, 0)));
        var payout = report.Payouts.Should().ContainSingle().Subject;
        (payout.BusinessDate, payout.CreatedDate).Should().Be((new DateTime(2026, 1, 2), new DateTime(2026, 1, 3, 2, 0, 0)));
    }

    [Fact]
    public async Task KhoanCuKhongCoNgayHeThong_DeTrong()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        _rig.Movement(shiftId, 0, 100_000m, "Khoản cũ", recipient: "Kế toán");

        var report = (await _rig.Request(ShiftRig.Manager).Service.GetById(shiftId)).Data;

        report.Drops.Should().ContainSingle().Which.BusinessDate.Should().BeNull();
    }
}
