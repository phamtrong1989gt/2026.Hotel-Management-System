using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using ProductEntity = App.Modules.PMS.Domain.Product;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Công thức THUẦN của Báo cáo vận hành (PRD §3; A-128 mục 5 «đột biến công thức»): mỗi ca chốt MỘT nhánh để đột biến (đổi dấu, bỏ điều kiện, đổi làm tròn) làm test đỏ — lessons #3, #29.
/// </summary>
public sealed class OperationsReportMathTests
{
    private static OperationsReportTxRow Tx(decimal total, string? binding = null, byte nature = 0, int page = 1, byte? referent = null, byte? postMode = 0, decimal? net = null, int user = 0, DateTime? day = null)
        => new() { Total = total, BindingCode = binding, Nature = nature, Page = page, ReferentType = referent, PostMode = postMode, TotalFirstTax = net ?? total, CreatedUser = user, DateSystem = day ?? new DateTime(2026, 10, 10) };

    [Fact]
    public void Percent_Ratio_NuaLen_MauKhongLaNull()
    {
        OperationsReportMath.Percent(1, 3).Should().Be(33.3m);
        OperationsReportMath.Percent(2, 3).Should().Be(66.7m);
        OperationsReportMath.Percent(5, 0).Should().BeNull();
        OperationsReportMath.Percent(-60_000, 1_030_000).Should().Be(-5.8m);
        OperationsReportMath.Ratio(1_000_000, 3).Should().Be(333_333m);
        OperationsReportMath.Ratio(1, 2).Should().Be(1m, "nửa lên (AwayFromZero)");
        OperationsReportMath.Ratio(-1, 2).Should().Be(-1m);
        OperationsReportMath.Ratio(10, 0).Should().BeNull();
    }

    [Fact]
    public void Fold_Matches_GuestNames()
    {
        OperationsReportMath.Fold("Đỗ Thị BÌNH").Should().Be("do thi binh");
        OperationsReportMath.Matches("binh", "Trần Thị Bình").Should().BeTrue();
        OperationsReportMath.Matches("an", "Bk-1", null).Should().BeFalse();
        OperationsReportMath.Matches(null, "x").Should().BeTrue("ô trống ⇒ không lọc");
        OperationsReportMath.GuestNames(["A", "B", "C", "D", "E"]).Should().Be("A, B, C và 2 khách khác");
        OperationsReportMath.GuestNames(["A", "B", "C"]).Should().Be("A, B, C");
        OperationsReportMath.GuestNames([]).Should().Be("-");
    }

    [Fact]
    public void IsGuestAt_GioRiengHoacCuaPhongDon_GoTrongNgayVanTinh()
    {
        var stayIn = new DateTime(2026, 11, 19, 14, 0, 0);
        var stayOut = new DateTime(2026, 11, 22, 12, 0, 0);
        OperationsReportMath.IsGuestAt(null, null, stayIn, stayOut, new DateTime(2026, 11, 22)).Should().BeTrue("ngày rời = X vẫn tính");
        OperationsReportMath.IsGuestAt(null, new DateTime(2026, 11, 20, 9, 0, 0), stayIn, stayOut, new DateTime(2026, 11, 21)).Should().BeFalse("gỡ trước X");
        OperationsReportMath.IsGuestAt(new DateTime(2026, 11, 21, 8, 0, 0), null, stayIn, stayOut, new DateTime(2026, 11, 20)).Should().BeFalse("vào sau X");
    }

    [Fact]
    public void DataState_ThuTuXet()
    {
        var d = new DateTime(2026, 11, 21);
        var states = new Dictionary<DateTime, OperationsReportDayState>
        {
            [d.AddDays(-1)] = new(10, true), [d.AddDays(-2)] = new(9, true), [d.AddDays(-3)] = new(8, false),
        };
        var snapshot = new HashSet<int> { 10 };
        OperationsReportMath.DataState(d, d, states, snapshot).State.Should().Be(EOperationsDataState.Provisional);
        OperationsReportMath.DataState(d.AddDays(-1), d, states, snapshot).State.Should().Be(EOperationsDataState.Closed);
        OperationsReportMath.DataState(d.AddDays(-2), d, states, snapshot).Should().Be((EOperationsDataState.NoSnapshot, OperationsReportRules.MsgNoSnapshotNote));
        OperationsReportMath.DataState(d.AddDays(-3), d, states, snapshot).Should().Be((EOperationsDataState.Provisional, OperationsReportRules.MsgReopenedNote));
        OperationsReportMath.DataState(d.AddDays(-4), d, states, snapshot).Should().Be((EOperationsDataState.NoSnapshot, OperationsReportRules.MsgNoCloseNote));
    }

    [Fact]
    public void DenBu_DieuChinh_HaiTapRoiNhau()
    {
        OperationsReportMath.IsCompensation(Tx(-1, "COMPENSATION")).Should().BeTrue();
        OperationsReportMath.IsCompensation(Tx(-1, "COMPENSATION", page: 100)).Should().BeFalse("cặp huỷ không đếm");
        OperationsReportMath.IsAdjustment(Tx(80, "ROOM_DAY", postMode: 1)).Should().BeTrue("PostMode Adjustment kể cả không có gốc");
        OperationsReportMath.IsAdjustment(Tx(-50, referent: 2, postMode: 0)).Should().BeTrue();
        OperationsReportMath.IsAdjustment(Tx(-50, referent: 2, postMode: null)).Should().BeTrue("PostMode trống đọc là Normal");
        OperationsReportMath.IsAdjustment(Tx(-50, referent: 3, postMode: 0)).Should().BeFalse("Replace không thuộc báo cáo (R-15-12-15)");
        OperationsReportMath.IsAdjustment(Tx(-50, "COMPENSATION", referent: 2)).Should().BeFalse("đền bù chỉ tính ở đền bù");
        OperationsReportMath.IsAdjustment(Tx(-50, referent: 2, nature: 1)).Should().BeFalse("dòng Payment của cặp điều chỉnh không tính");
        OperationsReportMath.IsAdjustment(Tx(-50, referent: 2, page: 100)).Should().BeFalse();
    }

    [Fact]
    public void AdjustmentRows_SoDoi_GiamTru_TyLe_HangTong()
    {
        var rows = new[]
        {
            Tx(1_000_000, "ROOM_DAY"), Tx(-150_000, "COMPENSATION", net: -136_364, user: 7), Tx(80_000, "ROOM_DAY", postMode: 1, user: 8),
            Tx(-50_000, "ROOM_DAY", referent: 2, user: 7), Tx(-20_000, referent: 2, postMode: 1, user: 8), Tx(200_000, "ROOM_HOUR"),
        };
        var (byUser, total) = OperationsReportService.AdjustmentRows(rows, 0);
        byUser.Select(x => (x.UserId, x.Deduction, x.Percent)).Should().Equal((7, 200_000m, 19.4m), (8, -60_000m, -5.8m));
        byUser[0].CompensationNet.Should().Be(136_364m);
        (total.Deduction, total.RoomRevenue, total.Percent, total.AdjustmentCount).Should().Be((140_000m, 1_030_000m, (decimal?)13.6m, 3));
        OperationsReportService.AdjustmentRows([Tx(-5, "COMPENSATION")], 0).Total.Percent.Should().BeNull("doanh thu phòng 0 ⇒ «-»");
    }

    [Fact]
    public void FillRevenue_BaPhanTrongDo_LechPhu_ChuaCauHinh()
    {
        var revenue = new[] { Tx(900, "ROOM_DAY"), Tx(100, "EAL_OUT"), Tx(200, "ROOM_HOUR"), Tx(50, net: 45), Tx(70, "CANCEL_FEE") };
        var dto = new OperationsReportDailyFlashDTO { Sold = 3, Available = 4 };
        OperationsReportService.FillRevenue(dto, revenue, hotelHasRoomDay: true);
        (dto.TotalRevenue, dto.RoomPart, dto.HourPart, dto.OtherPart).Should().Be((1_320m, 1_000m, 200m, 120m));
        (dto.Adr, dto.Revpar, dto.Mismatch).Should().Be(((decimal?)333m, (decimal?)250m, 5m));
        dto.Warnings.Should().ContainSingle();

        var notConfigured = new OperationsReportDailyFlashDTO { Sold = 1, Available = 1 };
        OperationsReportService.FillRevenue(notConfigured, [Tx(100, "EAL_IN")], hotelHasRoomDay: false);
        (notConfigured.RoomDayNotConfigured, notConfigured.RoomRevenue, notConfigured.Adr).Should().Be((true, (decimal?)null, (decimal?)null));
        var configuredByData = new OperationsReportDailyFlashDTO { Sold = 1, Available = 1 };
        OperationsReportService.FillRevenue(configuredByData, [Tx(100, "ROOM_DAY")], hotelHasRoomDay: false);
        configuredByData.RoomDayNotConfigured.Should().BeFalse("ngày có giao dịch ROOM_DAY ⇒ tính bình thường (đủ hai vế)");
    }

    [Fact]
    public void DashboardMetrics_ChuaGhiTienPhong_ChiKhiTamTinh()
    {
        var d1 = new DateTime(2026, 11, 1);
        var nights = new[] { d1, d1.AddDays(1) };
        var available = new Dictionary<DateTime, int> { [d1] = 10, [d1.AddDays(1)] = 10 };
        var sold = new Dictionary<DateTime, int> { [d1] = 4, [d1.AddDays(1)] = 5 };
        var revenue = new Dictionary<DateTime, decimal> { [d1] = 400, [d1.AddDays(1)] = 0 };

        var open = new OperationsReportDashboardDTO { Date = d1.AddDays(1), DataState = EOperationsDataState.Provisional };
        OperationsReportService.FillDashboardMetrics(open, nights, available, sold, revenue, notConfigured: false);
        (open.RoomRevenueMissing, open.Adr, open.MonthAdr, open.MonthRevpar, open.MonthOccupancyPercent).Should().Be((true, (decimal?)null, (decimal?)100m, (decimal?)40m, (decimal?)45.0m));

        var closed = new OperationsReportDashboardDTO { Date = d1.AddDays(1), DataState = EOperationsDataState.Closed };
        OperationsReportService.FillDashboardMetrics(closed, nights, available, sold, revenue, notConfigured: false);
        (closed.RoomRevenueMissing, closed.Adr, closed.Revpar, closed.MonthAdr).Should().Be((false, (decimal?)0m, (decimal?)0m, (decimal?)44m));
    }

    [Fact]
    public void StockRow_CongThucTon_SaiThiLoi_VaTinhTrang()
    {
        var product = new ProductEntity { Id = 1, Code = "BIA", Name = "Bia", UseWarehouse = true, MinimumInventory = 10m };
        var row = OperationsReportService.StockRow(product, null, "Chai", 100m, 85m, 20m, 30m, -5m, true);
        (row.Closing, row.LevelLabel).Should().Be((85m, (string?)null));
        OperationsReportService.StockRow(product, null, "Chai", 0m, 5m, 0m, 0m, 5m, true).LevelLabel.Should().Be("Dưới tối thiểu");
        var act = () => OperationsReportService.StockRow(product, null, "Chai", 100m, 86m, 20m, 30m, -5m, true);
        act.Should().Throw<OperationsReportException>().Which.Field.Should().Be("StockClosing");
    }

    [Fact]
    public void Summary_KhachDen_KhachDi_VaTuan()
    {
        var stays = new[] { EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin, EReservationRoomStatus.Checkout, EReservationRoomStatus.NoShow, EReservationRoomStatus.Cancel }
            .Select(s => new OperationsReportStayRow { Status = s }).ToList();
        var arrival = OperationsReportService.Summary(stays, departures: false);
        (arrival.Expected, arrival.Done, arrival.Pending, arrival.NoShow).Should().Be((4, 2, 1, 1));
        var departure = OperationsReportService.Summary(stays, departures: true);
        (departure.Expected, departure.Done, departure.Pending).Should().Be((2, 1, 1));
        OperationsReportMath.WeekStart(new DateTime(2026, 11, 22)).Should().Be(new DateTime(2026, 11, 16), "Chủ nhật thuộc tuần bắt đầu thứ Hai");
        OperationsReportMath.WeekStart(new DateTime(2026, 11, 16)).Should().Be(new DateTime(2026, 11, 16));
    }
}
