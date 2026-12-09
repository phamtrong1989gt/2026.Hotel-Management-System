using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Công thức chỉ số (PRD §3; OQ-M15-033) ở <see cref="RevenueReportMath"/> — hàm THUẦN, ví dụ lấy từ đặc tả (R-15-02-17, R-15-03-23, R-15-03-26). Mỗi ca chặn một đột biến cụ thể (lessons #3): ghi ở tên ca.
/// </summary>
public sealed class RevenueReportMathTests
{
    [Fact]
    public void Percent_MauKhong_LaNull_KhongCat100_MotChuSo()
    {
        RevenueReportMath.Percent(1, 3).Should().Be(33.3m);
        RevenueReportMath.Percent(5, 0).Should().BeNull("mẫu 0 ⇒ «-», không phải 0 (đột biến: trả 0)");
        RevenueReportMath.Percent(5, 4).Should().Be(125.0m, "đặt vượt KHÔNG cắt về 100");
        RevenueReportMath.Percent(1273, 2000).Should().Be(63.7m, "63,65 làm tròn NỬA LÊN (đột biến: ToEven ⇒ 63,6)");
    }

    [Fact]
    public void Ratio_ViDuDacTa_Adr_Revpar()
    {
        RevenueReportMath.Ratio(4 * 577_500m, 4).Should().Be(577_500m, "R-15-02-17: Total đã gồm thuế phí");
        RevenueReportMath.Ratio(2_887_500m, 8).Should().Be(360_938m, "R-15-03-23: 360.937,5 làm tròn nửa lên");
        RevenueReportMath.Ratio(-50_000m, 0).Should().BeNull();
        RevenueReportMath.Ratio(-1_000m, 3).Should().Be(-333m, "âm giữ dấu (R-15-02-26)");
    }

    [Fact]
    public void Covers_NgayTra_KhongTinhDem_NhanBangTra_KhongDem()
    {
        var stay = Stay(EReservationRoomStatus.Checkin, new DateTime(2026, 11, 19, 14, 0, 0), new DateTime(2026, 11, 21, 12, 0, 0));
        RevenueReportMath.Covers(stay, new DateTime(2026, 11, 19)).Should().BeTrue();
        RevenueReportMath.Covers(stay, new DateTime(2026, 11, 20)).Should().BeTrue();
        RevenueReportMath.Covers(stay, new DateTime(2026, 11, 21)).Should().BeFalse("đêm ngày trả KHÔNG tính (đột biến: ≤ ngày trả)");
        RevenueReportMath.Covers(Stay(EReservationRoomStatus.Checkin, new DateTime(2026, 11, 21, 8, 0, 0), new DateTime(2026, 11, 21, 18, 0, 0)), new DateTime(2026, 11, 21))
            .Should().BeFalse("nhận = trả ⇒ 0 đêm (R-15-01-29)");
    }

    [Fact]
    public void IsSold_ChiThueNgay_CheckinCheckout()
    {
        RevenueReportMath.IsSold(Stay(EReservationRoomStatus.Checkout, DateTime.Today, DateTime.Today.AddDays(1))).Should().BeTrue();
        RevenueReportMath.IsSold(Stay(EReservationRoomStatus.Booked, DateTime.Today, DateTime.Today.AddDays(1))).Should().BeFalse();
        RevenueReportMath.IsSold(Stay(EReservationRoomStatus.Cancel, DateTime.Today, DateTime.Today.AddDays(1))).Should().BeFalse();
        RevenueReportMath.IsSold(Stay(EReservationRoomStatus.Checkin, DateTime.Today, DateTime.Today.AddDays(1), ERentalType.Hour)).Should().BeFalse("thuê giờ không có phòng-đêm");
    }

    [Fact]
    public void DayStates_DongMoiNhatQuyetDinh_BoSetDate()
    {
        var day = new DateTime(2026, 11, 19);
        var states = RevenueReportMath.DayStates([Log(1, day, ENightAuditAction.Close), Log(2, day, ENightAuditAction.Reopen), Log(3, day, ENightAuditAction.SetDate)]);
        states[day].Reopened.Should().BeTrue("SetDate KHÔNG phải ngày đã đóng");
        RevenueReportMath.IsProvisional(day, new DateTime(2026, 11, 21), states).Should().BeTrue();

        var reclosed = RevenueReportMath.DayStates([Log(1, day, ENightAuditAction.Close), Log(2, day, ENightAuditAction.Reopen), Log(4, day, ENightAuditAction.Close)]);
        reclosed[day].Closed.Should().BeTrue();
        reclosed[day].LatestId.Should().Be(4);
        RevenueReportMath.IsProvisional(day, new DateTime(2026, 11, 21), reclosed).Should().BeFalse();
        RevenueReportMath.IsProvisional(new DateTime(2026, 11, 21), new DateTime(2026, 11, 21), reclosed).Should().BeTrue("ngày D luôn Tạm tính");
    }

    [Fact]
    public void Available_NhomA_ChiKhiDongMoiNhatCoSoChot_ConLaiVw02()
    {
        var d = new DateTime(2026, 11, 21);
        var closed = new DateTime(2026, 11, 18);
        var reopened = new DateTime(2026, 11, 19);
        var states = new Dictionary<DateTime, RevenueReportDayState> { [closed] = new(10, true), [reopened] = new(11, false) };
        var snapshots = new Dictionary<int, Dictionary<int, int>> { [10] = new() { [1] = 7 }, [9] = new() { [1] = 99 } };
        var totals = new Dictionary<(DateTime, int), int> { [(closed, 1)] = 2, [(closed, 2)] = 2, [(reopened, 1)] = 2, [(reopened, 2)] = 1 };

        var result = RevenueReportMath.Available([closed, reopened], [1, 2], d, states, snapshots, totals);

        result[(closed, 1)].Should().Be(7, "nhóm (a): số chốt của dòng Close mới nhất");
        result[(closed, 2)].Should().Be(0, "loại thiếu dòng lưu của ngày đã có dòng lưu ⇒ 0 (đột biến: lấy VW-02)");
        result[(reopened, 1)].Should().Be(2, "ngày mở lại chưa đóng lại ⇒ nhóm (b) dù dòng Close cũ còn số chốt");
        result[(reopened, 2)].Should().Be(1);
    }

    [Fact]
    public void DoanhThuPhong_BoGiamGia_VaDieuKienChuaCauHinh_DuHaiVe()
    {
        var room = Tx("ROOM_DAY", 100m);
        var discountOnRoom = Tx("ROOM_DAY", -10m, discount: true);
        RevenueReportMath.IsRoomRevenue(room).Should().BeTrue();
        RevenueReportMath.IsRoomRevenue(discountOnRoom).Should().BeFalse("giảm giá toàn đơn KHÔNG vào Doanh thu phòng (đột biến: bỏ điều kiện IsDiscountTrans)");
        RevenueReportMath.IsRoomRevenue(Tx("ROOM_HOUR", 50m)).Should().BeFalse();
        RevenueReportMath.IsRoomRevenue(Tx("ROOM_DAY", 50m, nature: 1)).Should().BeFalse();
        RevenueReportMath.SumDiscount([room, discountOnRoom]).Should().Be(-10m);
        RevenueReportMath.RoomDayNotConfigured(false, [Tx("EAL_IN", 1m)]).Should().BeTrue();
        RevenueReportMath.RoomDayNotConfigured(false, [room]).Should().BeFalse();
        RevenueReportMath.RoomDayNotConfigured(true, []).Should().BeFalse();
    }

    [Fact]
    public void CountNights_CatTheoKhoang_TheoLoaiHienTai()
    {
        var stays = new[]
        {
            Stay(EReservationRoomStatus.Checkout, new DateTime(2026, 11, 10, 14, 0, 0), new DateTime(2026, 11, 20, 12, 0, 0), typeId: 1),
            Stay(EReservationRoomStatus.Checkin, new DateTime(2026, 11, 19, 14, 0, 0), new DateTime(2026, 11, 30, 12, 0, 0), typeId: 2),
        };
        var counts = RevenueReportMath.CountNights(stays, new DateTime(2026, 11, 18), new DateTime(2026, 11, 21), RevenueReportMath.IsSold);
        counts.Where(x => x.Key.RoomTypeId == 1).Sum(x => x.Value).Should().Be(2, "đêm 18, 19");
        counts.Where(x => x.Key.RoomTypeId == 2).Sum(x => x.Value).Should().Be(3, "đêm 19, 20, 21");
    }

    [Fact]
    public void EnsureSum_Lech_NemLoiTinhBaoCao()
    {
        var act = () => RevenueReportMath.EnsureSum("x", 1m, 2m);
        act.Should().Throw<RevenueReportException>().Which.Message.Should().Be(RevenueReportRules.MsgReportFailed);
        RevenueReportRules.TransactionKind(100, 1).Should().Be("Giao dịch đảo dấu");
        RevenueReportRules.TransactionKind(100, 3).Should().Be("Đã huỷ");
        RevenueReportRules.TransactionKind(1, 2).Should().Be("Điều chỉnh");
        RevenueReportRules.MsgLimit(50_000).Should().Be("Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc");
    }

    private static RevenueReportStayRow Stay(EReservationRoomStatus status, DateTime checkIn, DateTime checkOut, ERentalType rental = ERentalType.Day, int typeId = 1)
        => new() { Id = 1, ReservationId = 1, RoomTypeId = typeId, Status = status, RentalType = rental, CheckInTime = checkIn, CheckOutTime = checkOut };

    private static NightAuditLog Log(int id, DateTime day, ENightAuditAction action) => new() { Id = id, Date = day, Action = action };

    private static RevenueReportTxRow Tx(string? binding, decimal total, bool discount = false, byte nature = 0)
        => new() { BindingCode = binding, Total = total, TotalFirstTax = total, IsDiscountTrans = discount, Nature = nature, DateSystem = new DateTime(2026, 11, 20) };
}
