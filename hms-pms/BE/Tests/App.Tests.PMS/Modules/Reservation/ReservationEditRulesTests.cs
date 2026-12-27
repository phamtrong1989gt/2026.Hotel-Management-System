using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Hàm THUẦN của đợt 2 (<see cref="ReservationEditRules"/>): lý do, dấu phiên bản, kế hoạch ngày trả khi Check-out, đêm đã có tiền phòng, bill đích / phí gợi ý của phí huỷ.</summary>
public sealed class ReservationEditRulesTests
{
    private static readonly DateTime Day = new(2026, 11, 21);

    [Theory]
    [InlineData(null, true, "Lý do không được để trống")]
    [InlineData("   \n ", true, "Lý do không được để trống")]
    [InlineData(null, false, null)]
    [InlineData("  ok  ", true, null)]
    public void LyDo_CatKhoangTrang_TrongLaTrong(string? raw, bool required, string? error)
    {
        ReservationEditRules.CheckReason(raw, required, out var cleaned).Should().Be(error);
        if (raw == "  ok  ")
            cleaned.Should().Be("ok");
    }

    [Fact]
    public void LyDo_Qua500KyTuSauKhiCat_BiChan_DungBien500()
    {
        ReservationEditRules.CheckReason("  " + new string('a', 500) + "  ", true, out _).Should().BeNull("500 ký tự sau khi cắt là hợp lệ");
        ReservationEditRules.CheckReason(new string('a', 501), true, out _).Should().Be(ReservationEditRules.MsgReasonTooLong);
    }

    [Fact]
    public void DauPhienBan_KhopToiMiliGiay_TrongChiKhopTrong()
    {
        var stamp = new DateTime(2026, 11, 21, 10, 0, 0, 123);
        ReservationEditRules.SameStamp(null, null).Should().BeTrue();
        ReservationEditRules.SameStamp(stamp, stamp.AddTicks(5)).Should().BeTrue("độ chính xác JSON / CSDL không làm lệch");
        ReservationEditRules.SameStamp(stamp, stamp.AddMilliseconds(2)).Should().BeFalse();
        ReservationEditRules.SameStamp(null, stamp).Should().BeFalse("bản ghi đã được sửa sau lúc mở hộp");
        ReservationEditRules.SameStamp(stamp, null).Should().BeFalse();
    }

    [Fact]
    public void KeHoachCheckout_RoiSom_CatVeNgayHeThongCong1_KhongBaoGioVe0Dem()
    {
        var plan = ReservationEditRules.PlanCheckout(ERentalType.Day, Day.AddDays(-1).AddHours(14), Day.AddDays(4).AddHours(12), Day, false)!;
        plan.IsEarly.Should().BeTrue();
        plan.CheckoutDate.Should().Be(Day.AddDays(1));
        plan.CutNights.Should().Equal(Day.AddDays(1), Day.AddDays(2), Day.AddDays(3));

        var sameDayIn = ReservationEditRules.PlanCheckout(ERentalType.Day, Day.AddHours(14), Day.AddDays(3).AddHours(12), Day, false)!;
        sameDayIn.CheckoutDate.Should().Be(Day.AddDays(1), "vào và ra cùng ngày mà không bật công tắc vẫn giữ đêm của ngày hệ thống (R-06-07-20)");
    }

    [Fact]
    public void KeHoachCheckout_DungHanHoacHomSau_KhongCat()
    {
        ReservationEditRules.PlanCheckout(ERentalType.Day, Day.AddDays(-2), Day.AddDays(1).AddHours(12), Day, false)!.Should().Match<ReservationEditRules.CheckoutPlan>(p => !p.IsEarly && p.CutNights.Count == 0 && p.CheckoutDate == Day.AddDays(1));
        ReservationEditRules.PlanCheckout(ERentalType.Day, Day.AddDays(-2), Day.AddHours(12), Day, false)!.CheckoutDate.Should().Be(Day);
    }

    [Fact]
    public void KeHoachCheckout_RaTrongNgayNhan_ChiKhiNgayHeThongBangNgayNhan_VaChiThueNgay()
    {
        var plan = ReservationEditRules.PlanCheckout(ERentalType.Day, Day.AddHours(14), Day.AddDays(2).AddHours(12), Day, true)!;
        plan.SameDay.Should().BeTrue();
        plan.CheckoutDate.Should().Be(Day);
        plan.CutNights.Should().Equal(Day, Day.AddDays(1));
        ReservationEditRules.PlanCheckout(ERentalType.Day, Day.AddDays(-1).AddHours(14), Day.AddDays(2), Day, true).Should().BeNull("ngày hệ thống khác ngày nhận");
        ReservationEditRules.PlanCheckout(ERentalType.Hour, Day.AddHours(9), Day.AddHours(12), Day, true).Should().BeNull("công tắc chỉ cho thuê ngày");
    }

    [Fact]
    public void KeHoachCheckout_ThueGio_KhongRoiSom()
    {
        var plan = ReservationEditRules.PlanCheckout(ERentalType.Hour, Day.AddHours(9), Day.AddDays(3).AddHours(12), Day, false)!;
        plan.IsEarly.Should().BeFalse("rời sớm chỉ áp cho thuê ngày (R-06-07-24)");
        plan.CutNights.Should().BeEmpty();
    }

    [Fact]
    public void BillDichPhiHuy_BillCocSoDuNhoNhat_RoiFolioPhongTruocSoQuyChung_KhongCoCocThiTrang1()
    {
        const int room = 7;
        FolioBillBalance Bill(int? folio, int page, decimal balance, bool deposit) => new(1, folio, page, 0, 0, balance, 1, deposit);
        ReservationEditRules.DefaultFeeTarget([Bill(room, 1, 0, false), Bill(null, 2, -3_000_000, true), Bill(room, 3, -1_000_000, true)], room).Should().Be(((int?)null, 2));
        ReservationEditRules.DefaultFeeTarget([Bill(null, 2, -1_000_000, true), Bill(room, 3, -1_000_000, true)], room).Should().Be(((int?)room, 3), "bằng nhau ⇒ Folio phòng của đơn trước sổ quỹ chung");
        ReservationEditRules.DefaultFeeTarget([Bill(99, 1, -5_000_000, true)], room).Should().Be(((int?)room, 1), "bill cọc của phòng của đơn KHÁC không tính");
        ReservationEditRules.SuggestedFee(-1_845_000).Should().Be(1_845_000);
        ReservationEditRules.SuggestedFee(1_000_000).Should().Be(0);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("9999999999999", true)]
    [InlineData("0", false)]
    [InlineData("10000000000000", false)]
    [InlineData("1.5", false)]
    public void PhiHuy_SoNguyenDong1Den9999999999999(string value, bool valid)
        => ReservationEditRules.FeeValid(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(valid);
}
