using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// HÀNH VI Dashboard quản lý khách sạn — Gói A (F-15-10 R-15-10-7…14, 24…30; dữ liệu gieo ở <see cref="OperationsReportRig"/>: D = 21/11/2026, 3 phòng, 20/11 đã chốt khả dụng 4, 19/11 đóng không số chốt).
/// </summary>
public sealed class OperationsReportDashboardTests : IDisposable
{
    private static readonly DateTime Today = OperationsReportRig.Today;
    private static readonly DateTime Yesterday = OperationsReportRig.Yesterday;
    private readonly OperationsReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task NgayDaChot_DoanhThu_NgayLienTruoc_7Ngay_14Dem_DichVuCao()
    {
        var d = await Get(Yesterday);

        (d.RevenueAllowed, d.DataState, d.ExcludedRooms).Should().Be((true, EOperationsDataState.Closed, (int?)null));
        (d.Revenue!.Day, d.Revenue.MonthToDate).Should().Be((1_440_000m, 2_040_000m), "Σ Total Revenue (không lấy thu tiền, công nợ, khách sạn khác)");
        var p = d.Previous;
        (p.Date, p.DataState, p.OccupancyPercent, p.Adr, p.Revpar, p.Revenue).Should().Be(
            (Yesterday.AddDays(-1), EOperationsDataState.NoSnapshot, (decimal?)66.7m, (decimal?)250_000m, (decimal?)166_667m, (decimal?)500_000m));
        d.Trend.Select(x => x.Date).Should().Equal(Enumerable.Range(14, 7).Select(n => new DateTime(2026, 11, n)));
        d.Trend.Select(x => x.OccupancyPercent).Should().Equal(0m, 0m, 0m, 0m, 33.3m, 66.7m, 75.0m);
        d.Trend.Select(x => x.Revenue).Should().Equal(0m, 100_000m, 0m, 0m, 0m, 500_000m, 1_440_000m);
        d.Trend.Select(x => x.DataState).Should().Equal(Enumerable.Repeat(EOperationsDataState.NoSnapshot, 6).Append(EOperationsDataState.Closed));
        d.Forward.Select(x => x.Date).Should().Equal(Enumerable.Range(0, 14).Select(n => Today.AddDays(1 + n)), "14 đêm từ D+1, không theo Ngày xem");
        d.Forward.Should().OnlyContain(x => x.TotalRooms == 3);
        d.Forward.Select(x => x.HeldRooms).Should().Equal([3, 1, .. Enumerable.Repeat(0, 12)]);
        // Đêm mai: loại A 2 phòng bị giữ 3, loại B 1 phòng giữ 0 ⇒ còn 1 (loại B) VÀ vượt 1 (loại A) — không bù loại khác (R-15-10-12, 27).
        d.Forward.Select(x => x.FreeRooms).Should().Equal([1, 2, .. Enumerable.Repeat(3, 12)]);
        d.Forward.Select(x => x.Overbooked).Should().Equal([1, .. Enumerable.Repeat(0, 13)]);
        (d.Forward[0].FreeRooms, d.Forward[0].Overbooked).Should().Be((d.TomorrowRows.Sum(x => x.FreeRooms), d.TomorrowRows.Sum(x => x.Overbooked)), "biểu đồ và bảng đêm mai là cùng một số");
        (d.Forward[0].Date, d.Forward[0].TotalRooms, d.Forward[0].HeldRooms).Should().Be(
            (d.Tomorrow, d.TomorrowRows.Sum(x => x.TotalRooms), d.TomorrowRows.Sum(x => x.HeldRooms)), "đêm đầu của biểu đồ và bảng đêm mai là cùng một số");
        d.TopServices!.Select(x => (x.Code, x.Total)).Should().Equal(("GIATLA", 120_000m), ("NUOC", 50_000m));
    }

    [Fact]
    public async Task NgayMoLai_TamTinh_KhongDungSoChot()
    {
        _rig.Base.SeedRaw("NightAuditLog", ("HotelId", 1), ("Date", OperationsReportRig.Text(Yesterday)), ("Action", (int)ENightAuditAction.Reopen), ("UserId", 3),
            ("CreatedDate", OperationsReportRig.Text(Today)));

        var d = await Get(Yesterday);

        (d.DataState, d.StateNote).Should().Be((EOperationsDataState.Provisional, OperationsReportRules.MsgReopenedNote));
        (d.Available, d.Sold, d.OccupancyPercent, d.ExcludedRooms).Should().Be((3, 3, (decimal?)100.0m, (int?)0));
        (d.Adr, d.Revpar).Should().Be(((decimal?)333_333m, (decimal?)333_333m), "mẫu số theo cấu hình hiện có, không theo số chốt cũ (4)");
        d.Trend[^1].DataState.Should().Be(EOperationsDataState.Provisional);
    }

    [Fact]
    public async Task NgayKhongCoDongDong_ChuaCoSoChot_VanCoSo()
    {
        var d = await Get(new DateTime(2026, 11, 18));

        (d.DataState, d.StateNote).Should().Be((EOperationsDataState.NoSnapshot, OperationsReportRules.MsgNoCloseNote));
        (d.Available, d.Sold, d.OccupancyPercent, d.ExcludedRooms).Should().Be((3, 1, (decimal?)33.3m, (int?)0));
        (d.Revenue!.Day, d.RoomRevenueMissing).Should().Be((0m, false));
        (d.Previous.Date, d.Previous.DataState, d.Previous.OccupancyPercent).Should().Be((new DateTime(2026, 11, 17), EOperationsDataState.NoSnapshot, (decimal?)0.0m));
        d.TopServices.Should().BeEmpty("có quyền mà không có dịch vụ thì là danh sách rỗng, không phải null");
    }

    [Fact]
    public async Task NgayHeThong_TamTinh_NgayLienTruocDaChot()
    {
        var d = await Get(null);

        (d.Date, d.DataState, d.RoomRevenueMissing, d.MonthUntilPrevious).Should().Be((Today, EOperationsDataState.Provisional, true, true));
        (d.Adr, d.Revpar, d.MonthAdr, d.OccupancyPercent, d.ExcludedRooms).Should().Be(((decimal?)null, (decimal?)null, (decimal?)250_000m, (decimal?)66.7m, (int?)0));
        (d.Revenue!.Day, d.Revenue.MonthToDate).Should().Be((0m, 2_040_000m));
        var p = d.Previous;
        (p.Date, p.DataState, p.OccupancyPercent, p.Adr, p.Revenue).Should().Be((Yesterday, EOperationsDataState.Closed, (decimal?)75.0m, (decimal?)333_333m, (decimal?)1_440_000m));
        (d.Trend[0].Date, d.Trend[^1].Date, d.Trend[^1].DataState, d.Trend[^1].OccupancyPercent).Should().Be((new DateTime(2026, 11, 15), Today, EOperationsDataState.Provisional, (decimal?)66.7m));
    }

    [Fact]
    public async Task NgayMotCuaThang_LuyKeMotNgay_7NgayVatThang_NgayLienTruocThuocThangTruoc()
    {
        var first = new DateTime(2026, 11, 1);
        _rig.SeedTx(1, _rig.R7, _rig.SvcRoom, 300_000m, first.AddDays(-1), "ROOM_DAY");
        _rig.SeedTx(1, _rig.R7, _rig.SvcRoom, 700_000m, first, "ROOM_DAY");

        var d = await Get(first);

        (d.Revenue!.Day, d.Revenue.MonthToDate).Should().Be((700_000m, 700_000m), "lũy kế chỉ từ đầu tháng dù đọc cả tháng trước");
        (d.Revpar, d.MonthRevpar, d.Adr, d.MonthOccupancyPercent).Should().Be(((decimal?)233_333m, (decimal?)233_333m, (decimal?)null, (decimal?)0.0m));
        (d.Previous.Date, d.Previous.Revenue, d.Previous.Revpar).Should().Be((new DateTime(2026, 10, 31), (decimal?)300_000m, (decimal?)100_000m));
        d.Trend.Select(x => x.Date).Should().Equal(Enumerable.Range(0, 7).Select(n => new DateTime(2026, 10, 26).AddDays(n)));
        d.Trend.Select(x => x.Revenue).Should().Equal(0m, 0m, 0m, 0m, 0m, 300_000m, 700_000m);
    }

    /// <summary>R-15-10-48: ba số tỷ lệ chia trên kỳ từ ngày đóng đầu tiên; tổng tiền của tháng không bỏ đồng nào.</summary>
    [Fact]
    public async Task KhachSanMoGiuaThang_LuyKeTuNgayDongDauTien()
    {
        var full = await Get(Yesterday);
        full.MonthFrom.Should().Be(new DateTime(2026, 11, 1), "đã hoạt động từ tháng trước ⇒ từ ngày 1");
        ForgetFirstClose();
        _rig.SeedLog(2, new DateTime(2026, 10, 5), (int)ENightAuditAction.Close);
        _rig.Base.SeedRaw("NightAuditLog", ("HotelId", 1), ("Date", OperationsReportRig.Text(new DateTime(2026, 11, 3))), ("Action", (int)ENightAuditAction.SetDate), ("UserId", 3),
            ("Note", "lùi ngày"), ("PreviousDate", OperationsReportRig.Text(new DateTime(2026, 11, 2))), ("CreatedDate", OperationsReportRig.Text(new DateTime(2026, 11, 3))));

        var d = await Get(Yesterday);

        d.MonthFrom.Should().Be(new DateTime(2026, 11, 19), "Close sớm nhất của chính khách sạn; Close của khách sạn khác và dòng Sửa ngày không tính");
        (d.MonthOccupancyPercent, d.MonthAdr, d.MonthRevpar).Should().Be(((decimal?)71.4m, (decimal?)300_000m, (decimal?)214_286m), "đêm 19 và 20: 5 phòng bán ÷ 7 khả dụng; 1.500.000 ÷ 5; 1.500.000 ÷ 7");
        d.Revenue!.MonthToDate.Should().Be(2_040_000m, "tổng tiền vẫn của cả tháng");
        (d.OccupancyPercent, d.Adr, d.Revpar).Should().Be((full.OccupancyPercent, full.Adr, full.Revpar), "số của ngày không đổi");
        d.Trend.Should().BeEquivalentTo(full.Trend, options => options.WithStrictOrdering());
        d.Previous.Should().BeEquivalentTo(full.Previous);
    }

    [Fact]
    public async Task KhachSanMoGiuaThang_NgaySomNhatTheoNgay_KhongTheoThuTuGhi_VaKhongTheoQuyenTien()
    {
        ForgetFirstClose();
        _rig.SeedLog(1, new DateTime(2026, 11, 18), (int)ENightAuditAction.Close);

        var d = await Get(Yesterday, revenue: false);

        (d.MonthFrom, d.MonthOccupancyPercent).Should().Be((new DateTime(2026, 11, 18), (decimal?)60.0m), "đêm 18–20: 6 ÷ 10");
    }

    [Fact]
    public async Task ChuaDongNgayNao_LuyKeTuNgayHeThong_NgayXemTruocDoKhongCoLuyKe()
    {
        _rig.Base.Execute("DELETE FROM \"NightAuditAvailability\"");
        _rig.Base.Execute("DELETE FROM \"NightAuditLog\"");

        var today = await Get(null);
        var before = await Get(Yesterday);

        (today.MonthFrom, today.MonthOccupancyPercent, today.OccupancyPercent).Should().Be((Today, (decimal?)66.7m, (decimal?)66.7m), "ngày đầu tiên: lũy kế là chính ngày đó");
        (today.RoomRevenueMissing, today.MonthAdr, today.MonthRevpar).Should().Be((true, (decimal?)null, (decimal?)null), "ngày đầu của kỳ chưa ghi tiền phòng ⇒ chưa có lũy kế, không mượn ngày trước kỳ");
        (before.MonthFrom, before.MonthOccupancyPercent, before.MonthAdr, before.MonthRevpar).Should().Be((Today, (decimal?)null, (decimal?)null, (decimal?)null));
        (before.Sold, before.OccupancyPercent).Should().Be((3, (decimal?)100.0m), "số của ngày vẫn có");
    }

    [Fact]
    public async Task NgayDongDauTienBiMoLai_VanLaNgayBatDau()
    {
        ForgetFirstClose();
        _rig.SeedLog(1, new DateTime(2026, 11, 18), (int)ENightAuditAction.Close);
        _rig.SeedLog(1, new DateTime(2026, 11, 18), (int)ENightAuditAction.Reopen);

        (await Get(Yesterday)).MonthFrom.Should().Be(new DateTime(2026, 11, 18), "mở lại để sửa số không làm khách sạn mở cửa muộn đi");
    }

    [Fact]
    public async Task NgayXemTruocNgayDongDauTien_KhongCoLuyKe_CaCungThangLanThangTruoc()
    {
        ForgetFirstClose();

        foreach (var day in new[] { new DateTime(2026, 11, 18), new DateTime(2026, 10, 20) })
        {
            var d = await Get(day);

            (d.MonthFrom, d.MonthOccupancyPercent, d.MonthAdr, d.MonthRevpar).Should().Be((new DateTime(2026, 11, 19), (decimal?)null, (decimal?)null, (decimal?)null));
            d.Available.Should().Be(3, "số của ngày vẫn tính như cũ");
        }
    }

    [Fact]
    public async Task ThangSauThangMoCua_LuyKeTuNgay1()
    {
        ForgetFirstClose();
        _rig.SeedLog(1, new DateTime(2026, 10, 31), (int)ENightAuditAction.Close);

        (await Get(Yesterday)).MonthFrom.Should().Be(new DateTime(2026, 11, 1));
        (await Get(new DateTime(2026, 11, 1))).MonthFrom.Should().Be(new DateTime(2026, 11, 1));
        (await Get(new DateTime(2026, 10, 31))).MonthFrom.Should().Be(new DateTime(2026, 10, 31), "xem lại tháng mở cửa thì vẫn từ ngày mở cửa");
    }

    [Fact]
    public async Task KhongPhongKhaDung_KhongTinhDuoc_KhongChiaCho0()
    {
        Block(_rig.Room101);
        Block(_rig.Room102);
        Block(_rig.Room103);

        var d = await Get(new DateTime(2026, 11, 18));

        (d.Available, d.Sold, d.ExcludedRooms).Should().Be((0, 1, (int?)3));
        (d.OccupancyPercent, d.MonthOccupancyPercent, d.Revpar, d.MonthRevpar, d.Previous.OccupancyPercent).Should().Be(((decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null));
        d.Trend.Should().OnlyContain(x => x.OccupancyPercent == null);
        d.Forward.Should().OnlyContain(x => x.TotalRooms == 0);
        d.TomorrowFree.Should().Be(0);
    }

    [Fact]
    public async Task NhieuPhongKhoa_GiamMauSo_DemSoPhongBiLoai()
    {
        Block(_rig.Room101);
        Block(_rig.Room102);

        var d = await Get(new DateTime(2026, 11, 18));

        (d.Available, d.Sold, d.OccupancyPercent, d.ExcludedRooms).Should().Be((1, 1, (decimal?)100.0m, (int?)2));
    }

    [Fact]
    public async Task DoanhThuAm_GiuDau_DichVuAmKhongVaoDanhSach()
    {
        _rig.SeedTx(1, _rig.R7, _rig.SvcRoom, -5_000_000m, Yesterday, "ROOM_DAY");
        _rig.SeedTx(1, _rig.R7, _rig.SvcLaundry, -200_000m, Yesterday, null);

        var d = await Get(Yesterday);

        (d.Revenue!.Day, d.Revenue.MonthToDate).Should().Be((-3_760_000m, -3_160_000m));
        (d.Adr, d.Revpar, d.Trend[^1].Revenue).Should().Be(((decimal?)(-1_333_333m), (decimal?)(-1_000_000m), (decimal?)(-3_760_000m)));
        d.TopServices!.Select(x => x.Code).Should().Equal("NUOC");
    }

    [Fact]
    public async Task DocLapNgayHeThong_RaCungSo()
    {
        var first = await Get(null);
        var second = await Get(null);
        second.DataAt = first.DataAt;

        JsonConvert.SerializeObject(second).Should().Be(JsonConvert.SerializeObject(first));
    }

    [Fact]
    public async Task Vw02_NgayHeThong_GopMotLanDoc()
    {
        var request = _rig.Request();

        (await request.Service.GetDashboard(new OperationsReportDayQuery(), revenueAllowed: true)).Status.Should().BeTrue();

        _rig.NightlyCalls.Should().Equal((new DateTime(2026, 11, 1), Today.AddDays(15)));
    }

    [Fact]
    public async Task Vw02_NgayXemLui_HaiLuotRieng_MoiLuotCoTran()
    {
        var d = await Get(Yesterday);

        d.Forward.Should().HaveCount(14);
        _rig.NightlyCalls.Should().Equal((new DateTime(2026, 11, 1), Yesterday), (Today.AddDays(1), Today.AddDays(15)));
    }

    [Theory]
    [InlineData("2020-03-15", "2020-03-01")]
    [InlineData("0001-01-08", "0001-01-01")]
    [InlineData("0001-01-07", "0001-01-01")]
    public async Task Vw02_NgayXemRatCu_KhongDocKhoangTiLeTheoKhoangCach(string date, string readFrom)
    {
        var day = DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture);
        var from = DateTime.Parse(readFrom, System.Globalization.CultureInfo.InvariantCulture);

        var d = await Get(day);

        (d.Date, d.Previous.Date, d.Trend.Count, d.Forward.Count).Should().Be((day, day.AddDays(-1), 7, 14));
        _rig.NightlyCalls.Should().Equal((from, day.AddDays(1)), (Today.AddDays(1), Today.AddDays(15)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task NgayQuaNho_NgayKhongHopLe_KhongLoi500_KhongDoc(int daysAfterMinimum)
    {
        var request = _rig.Request();

        var result = await request.Service.GetDashboard(new OperationsReportDayQuery { Date = DateTime.MinValue.AddDays(daysAfterMinimum) }, revenueAllowed: true);

        (result.Status, result.Message).Should().Be((false, "Ngày không hợp lệ"));
        _rig.NightlyCalls.Should().BeEmpty();
    }

    [Theory]
    [InlineData(20)]
    [InlineData(21)]
    public async Task ThieuQuyenDoanhThu_PhanHoiKhongCoSoTienNao(int day)
    {
        var d = await Get(new DateTime(2026, 11, day), revenue: false);

        (d.RevenueAllowed, d.RoomRevenueMissing, d.MonthUntilPrevious, d.RoomDayNotConfigured).Should().Be((false, false, false, false));
        (d.Sold > 0, d.OccupancyPercent is not null, d.Trend.Count, d.Forward.Count).Should().Be((true, true, 7, 14), "công suất và phòng không bị ảnh hưởng");
        d.DataAt = default;
        var json = JObject.Parse(JsonConvert.SerializeObject(d));
        var money = json.DescendantsAndSelf().OfType<JProperty>()
            .Where(x => x.Name is "Adr" or "MonthAdr" or "Revpar" or "MonthRevpar" or "Revenue" or "TopServices" or "Total" or "MonthToDate").ToList();
        money.Should().OnlyContain(x => x.Value.Type == JTokenType.Null);
        money.Should().HaveCountGreaterThan(10, "bảo đảm phép quét thật sự nhìn thấy các trường tiền (gốc, ngày liền trước, 7 ngày)");
        foreach (var amount in new[] { "1440000", "1000000", "500000", "333333", "250000", "166667", "2040000", "120000" })
            json.ToString().Should().NotContain(amount);
    }

    [Fact]
    public async Task ThieuQuyenDoanhThu_KhongDocSoGiaoDich()
    {
        var request = _rig.Request();
        request.Service.ScanLimitTransactions = 0;

        var allowed = await request.Service.GetDashboard(new OperationsReportDayQuery { Date = Yesterday }, revenueAllowed: true);
        var denied = await request.Service.GetDashboard(new OperationsReportDayQuery { Date = Yesterday }, revenueAllowed: false);

        allowed.Message.Should().Be(OperationsReportRules.MsgRangeTooHeavy);
        denied.Status.Should().BeTrue(denied.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Controller_TienTheoQuyenRevenueReportIndex(bool revenue)
    {
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, RoomServiceRig.ActorId.ToString())])) };
        http.Request.Headers["RoleCode"] = $"quanly-{RoomServiceRig.Dept1}";
        var controller = new OperationsReportController(_rig.Request().Service) { ControllerContext = new ControllerContext { HttpContext = http } };

        var result = await controller.GetDashboard(new OperationsReportDayQuery { Date = Yesterday }, new FakeOperationsReportRevenueRight(revenue), CancellationToken.None);

        result.Status.Should().BeTrue(result.Message);
        (result.Data.RevenueAllowed, result.Data.Revenue is not null, result.Data.Adr is not null, result.Data.TopServices is not null).Should().Be((revenue, revenue, revenue, revenue));
    }

    [Fact]
    public async Task DoiChieuBaoCaoNhanh_CungNgay_KeCaDongGiamGiaCaHoaDon()
    {
        var discount = _rig.SeedTx(1, _rig.R1, _rig.SvcRoom, -100_000m, Yesterday, "ROOM_DAY", folio: _rig.S1);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET IsDiscountTrans = 1 WHERE Id = {discount}");

        var flash = (await _rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery { Date = Yesterday })).Data;
        var d = await Get(Yesterday);

        (flash.RoomRevenue, flash.TotalRevenue).Should().Be(((decimal?)900_000m, 1_340_000m), "dòng giảm giá tiền phòng tính vào Doanh thu phòng (decisions #21)");
        (d.Adr, d.Revpar, d.Revenue!.Day).Should().Be((flash.Adr, flash.Revpar, flash.TotalRevenue));
        (d.Available, d.Sold, d.OccupancyPercent).Should().Be((flash.Available, flash.Sold, flash.OccupancyPercent));
        d.TopServices.Should().BeEquivalentTo(flash.TopServices, options => options.WithStrictOrdering());
    }

    private async Task<OperationsReportDashboardDTO> Get(DateTime? day, bool revenue = true)
    {
        var result = await _rig.Request().Service.GetDashboard(new OperationsReportDayQuery { Date = day }, revenue);
        result.Status.Should().BeTrue(result.Message);
        return result.Data;
    }

    /// <summary>Bỏ dòng đóng của tháng trước ⇒ khách sạn 1 đóng ngày lần đầu 19/11.</summary>
    private void ForgetFirstClose()
        => _rig.Base.Execute($"DELETE FROM \"NightAuditLog\" WHERE HotelId = 1 AND Date = '{OperationsReportRig.Text(OperationsReportRig.FirstClose)}'");

    private void Block(int roomId)
        => _rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", roomId), ("Type", 0), ("Reason", "sửa"), ("StartDate", "2026-11-01 00:00:00"), ("PlannedEndDate", "2026-12-31 00:00:00"),
            ("ActualEndDate", null), ("CreatedDate", "2026-11-01 00:00:00"), ("CreatedUser", 0));
}
