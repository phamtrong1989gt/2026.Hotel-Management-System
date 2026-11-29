using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Luật thuần của Ca làm việc: số tiền, ngưỡng (BẰNG ngưỡng thì đóng ngay), kỳ vọng, quá giờ, ca chứa giờ, nhật ký tham số.</summary>
public sealed class ShiftRulesTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1_000, true)]
    [InlineData(9_999_999_999_999, true)]
    [InlineData(10_000_000_000_000, false)]
    [InlineData(-1, false)]
    public void SoTien_NguyenTu0_Toi13ChuSo(double value, bool valid) => ShiftRules.IsWholeMoney((decimal)value).Should().Be(valid);

    [Fact]
    public void SoTien_ThapPhanHoacThieu_KhongHopLe()
    {
        ShiftRules.IsWholeMoney(1.5m).Should().BeFalse();
        ShiftRules.IsWholeMoney(null).Should().BeFalse();
    }

    [Theory]
    [InlineData(-60, 50, true)]
    [InlineData(60, 50, true)]
    [InlineData(-50, 50, false)]
    [InlineData(50, 50, false)]
    [InlineData(0, 0, false)]
    [InlineData(1, 0, true)]
    public void CanDuyet_ChiKhiTuyetDoiLonHonNguong(double difference, double threshold, bool expected)
        => ShiftRules.NeedsApproval((decimal)difference, (decimal)threshold).Should().Be(expected);

    [Fact]
    public void CanDuyet_NguongTrong_KhongBaoGio() => ShiftRules.NeedsApproval(-9_999_999m, null).Should().BeFalse();

    [Fact]
    public void KyVong_CoTheAm_CongThuTruChiNopKetChi() => ShiftRules.Expected(100m, 10m, 20m, 50m, 60m).Should().Be(-20m);

    [Fact]
    public void QuaGio_LonHonSoGioToiDa_KhongPhaiBangNhau()
    {
        var opened = new DateTime(2026, 11, 29, 8, 0, 0);
        ShiftRules.IsOverdue(opened, opened.AddHours(24), 24).Should().BeFalse();
        ShiftRules.IsOverdue(opened, opened.AddHours(24).AddMinutes(1), 24).Should().BeTrue();
        ShiftRules.MaxHours(null).Should().Be(24);
        ShiftRules.MaxHours(new ShiftSetting { MaxShiftHours = 12 }).Should().Be(12);
    }

    [Theory]
    [InlineData("06:00", "14:00", "06:00", true)]
    [InlineData("06:00", "14:00", "14:00", false)]
    [InlineData("22:00", "06:00", "23:30", true)]
    [InlineData("22:00", "06:00", "05:59", true)]
    [InlineData("22:00", "06:00", "06:00", false)]
    [InlineData("22:00", "06:00", "12:00", false)]
    public void CaChuaGio_CaThuongVaCaQuaNuaDem(string start, string end, string hour, bool contains)
        => ShiftService.Contains(TimeOnly.Parse(start), TimeOnly.Parse(end), TimeOnly.Parse(hour)).Should().Be(contains);

    [Fact]
    public void LyDo_CatKhoangTrang_ToanKhoangTrangLaTrong()
    {
        ShiftRules.Clean("  abc ").Should().Be("abc");
        ShiftRules.Clean("   ").Should().BeNull();
        ShiftRules.Clean(null).Should().BeNull();
    }

    [Fact]
    public void NhatKyThamSo_ChiTruongDoi_TatCongTacGhiTrong()
    {
        var before = new ShiftSetting { DifferenceThreshold = 100m, MaxShiftHours = 12 };
        var after = new ShiftSetting { DifferenceThreshold = null, MaxShiftHours = 12, SharedCashDrawer = true };

        ShiftChangeLog.Changed(before, after).Should().Equal("DifferenceThreshold: 100 → (trống)", "SharedCashDrawer: Tắt → Bật");
        ShiftChangeLog.Changed(before, before).Should().BeEmpty();
    }
}
