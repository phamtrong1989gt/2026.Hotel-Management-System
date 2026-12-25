using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>Công thức THUẦN của Báo cáo khách (PRD §3, <see cref="GuestReportMath"/>): làm tròn nửa lên, mẫu 0, khách trong kỳ, số đêm, nhóm giao dịch, quy ước dấu (OQ-M15-052), bảng ca «Sửa sổ không có tiền thật».</summary>
public sealed class GuestReportMathTests
{
    [Theory]
    [InlineData(1, 7, 14.3)]
    [InlineData(2, 7, 28.6)]
    [InlineData(1, 8, 12.5)]
    [InlineData(1, 3, 33.3)]
    public void Percent_NuaLen_MotChuSo(int numerator, int denominator, double expected) => GuestReportMath.Percent(numerator, denominator).Should().Be((decimal)expected);

    [Fact]
    public void Percent_Average_MauKhong_LaNull()
    {
        GuestReportMath.Percent(5, 0).Should().BeNull();
        GuestReportMath.Average(5, 0).Should().BeNull();
        GuestReportMath.Average(2, 3).Should().Be(0.67m);
        GuestReportMath.Average(1, 8).Should().Be(0.13m);   // 0.125 ⇒ 0.13 (nửa lên, không làm tròn chẵn)
    }

    [Fact]
    public void KhachTrongKy_GioRoiRieng_TrongThiLayGioTraPhongDon_DaGoTruocTuKhongTinh()
    {
        var from = new DateTime(2026, 11, 18);
        var to = new DateTime(2026, 11, 21);
        GuestReportMath.GuestInRange(new DateTime(2026, 11, 16, 14, 0, 0), null, new DateTime(2026, 11, 18, 12, 0, 0), from, to).Should().BeTrue();          // trả ĐÚNG Từ
        GuestReportMath.GuestInRange(new DateTime(2026, 11, 16, 14, 0, 0), new DateTime(2026, 11, 17, 10, 0, 0), new DateTime(2026, 11, 18, 12, 0, 0), from, to).Should().BeFalse();   // đã gỡ trước Từ
        GuestReportMath.GuestInRange(new DateTime(2026, 11, 22, 8, 0, 0), null, new DateTime(2026, 11, 23, 12, 0, 0), from, to).Should().BeFalse();
        GuestReportMath.IsStayInRange(EReservationRoomStatus.Booked, from, to, from, to).Should().BeFalse();
        GuestReportMath.IsStayInRange(EReservationRoomStatus.Checkout, new DateTime(2026, 11, 16), from, from, to).Should().BeTrue();
    }

    [Fact]
    public void SoDem_ThueGio0_CungNgay0_KhongAm()
    {
        GuestReportMath.Nights(ERentalType.Day, new DateTime(2026, 11, 16, 14, 0, 0), new DateTime(2026, 11, 18, 12, 0, 0)).Should().Be(2);
        GuestReportMath.Nights(ERentalType.Day, new DateTime(2026, 11, 20, 8, 0, 0), new DateTime(2026, 11, 20, 18, 0, 0)).Should().Be(0);
        GuestReportMath.Nights(ERentalType.Hour, new DateTime(2026, 11, 19, 22, 0, 0), new DateTime(2026, 11, 21, 2, 0, 0)).Should().Be(0);
        GuestReportMath.Nights(ERentalType.Day, new DateTime(2026, 11, 20), new DateTime(2026, 11, 19)).Should().Be(0);
    }

    [Fact]
    public void DemPhongDon_NamTrangThai_TamGiuLaBooked()
    {
        var row = new GuestReportCancelRowDTO();
        foreach (var s in new[] { EReservationRoomStatus.NoShow, EReservationRoomStatus.Booked, EReservationRoomStatus.Cancel, EReservationRoomStatus.Checkin, EReservationRoomStatus.Checkout, (EReservationRoomStatus)9 })
            GuestReportMath.CountStay(row, s);
        (row.Booked, row.Cancelled, row.NoShow).Should().Be((5, 1, 1));   // giá trị mới (CR-11) không đếm
        GuestReportMath.CancelRates(row);
        (row.CancelPercent, row.NoShowPercent, row.CancelNoShowPercent).Should().Be(((decimal?)20.0m, (decimal?)20.0m, (decimal?)40.0m));
    }

    [Fact]
    public void TienDon_NhomVaDau_ConLaiBangTongTruDaThanhToan()
    {
        var row = new GuestReportOrderRowDTO();
        GuestReportMath.OrderMoney(row,
        [
            Tx(0, "ROOM_HOUR", false, null, 200_000m), Tx(0, "EAL_IN", false, null, 50_000m), Tx(0, null, true, null, -30_000m), Tx(0, "CANCEL_FEE", false, null, 100_000m),
            Tx(1, null, false, 0, -150_000m), Tx(1, null, false, 1, -100_000m), Tx(1, null, false, 2, 20_000m), Tx(1, null, false, 3, -60_000m),
        ]);
        (row.RoomCharge, row.OtherServices, row.Discount, row.Total, row.Paid, row.Receivable, row.Remaining).Should().Be((250_000m, 100_000m, -30_000m, 320_000m, 230_000m, 60_000m, 90_000m));
        row.ServiceAmount.Should().Be(350_000m, "D12: Tiền DV = Tiền phòng + Dịch vụ khác (250.000 + 100.000)");
        GuestReportMath.OrderGroup(1, null, false, 2).Should().Be("Hoàn tiền");
    }

    [Fact]
    public void BangCa_ThuChiTheoDauCuaTungGiaoDich_SuaSoKhongTienThatDongRieng()
    {
        var (rows, total) = GuestReportMath.ShiftRows(
        [
            Pay(7, 0, -2_000_000m, cash: true), Pay(8, 0, 2_000_000m, cash: true), Pay(9, 0, 300_000m, cash: true, realCash: false), Pay(null, 0, -100_000m, cash: true), Pay(5, 0, -999m, cash: false),
        ]);
        rows.Select(x => (x.ShiftId ?? 0, x.NoRealCash, x.CashIn, x.CashOut)).Should().Equal((7, false, 2_000_000m, 0m), (8, false, 0m, 2_000_000m), (9, true, 0m, 300_000m), (0, false, 100_000m, 0m));
        rows[^1].Label.Should().Be(GuestReportRules.LabelNoShift);
        total.NetCash.Should().Be(-200_000m);
    }

    [Fact]
    public void BangHinhThuc_SoDoi_ThucThuKhongGomGhiCongNo()
    {
        var (rows, total) = GuestReportMath.MethodRows([Pay(1, 0, -1_000m, true, service: 1), Pay(1, 2, 300m, true, service: 1), Pay(null, 3, -500m, false, service: 2)],
            new Dictionary<int, string> { [1] = "TM", [2] = "CN" });
        rows.Single(x => x.ServiceId == 1).Should().Match<GuestReportPaymentMethodRowDTO>(x => x.Payment == 1_000m && x.Refund == -300m && x.NetReceived == 700m);
        (total.Receivable, total.NetReceived).Should().Be((500m, 700m));
    }

    [Fact]
    public void NhanLoaiGiaoDich_GapDau()
    {
        GuestReportRules.TransactionKind(100, 1).Should().Be("Giao dịch đảo dấu");
        GuestReportRules.TransactionKind(100, 3).Should().Be("Đã huỷ");
        GuestReportRules.TransactionKind(1, 3).Should().Be("Phần chia");
        GuestReportMath.Fold(" Phòng đơn ").Should().Be(GuestReportMath.Fold("PHONG DON"));
    }

    private static GuestReportTxRow Tx(byte nature, string? binding, bool discount, byte? kind, decimal total)
        => new() { Nature = nature, BindingCode = binding, IsDiscountTrans = discount, PaymentKind = kind, Total = total };

    private static GuestReportTxRow Pay(int? shift, byte kind, decimal total, bool cash, bool realCash = true, int service = 1)
        => new() { Nature = 1, PaymentKind = kind, ShiftId = shift, Total = total, IsCash = cash, HasRealCash = realCash, ServiceId = service };
}
