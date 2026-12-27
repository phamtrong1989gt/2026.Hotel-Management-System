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
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Gói B của Dashboard (F-15-10 — R-15-10-33…43). D = 21/11/2026. Khách đến và đi phải TRÙNG báo cáo cùng tên; đơn chưa xếp phòng đếm theo ĐƠN và chỉ ngày D; quá hạn trả phòng chỉ
/// ngày trả trước D; tồn kho đếm mọi dòng của báo cáo Tồn kho ngày D; thiếu quyền nguồn ⇒ không đọc, không có thuộc tính; một nguồn lỗi ⇒ cả lệnh lỗi.
/// </summary>
public sealed class OperationsReportOverviewTests : IDisposable
{
    private static readonly DateTime Today = OperationsReportRig.Today;
    private static readonly DateTime Yesterday = OperationsReportRig.Yesterday;
    private static readonly OperationsReportOverviewRights All = new(true, true, true, true, true);
    private static readonly OperationsReportOverviewRights None = new(false, false, false, false, false);
    private readonly OperationsReportRig _rig = new();
    private readonly OperationsReportOverviewSources _sources = new OperationsReportOverviewSources().WithData();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task KhachDenVaDi_NgayHeThong_DungSoVaTrungBaoCaoKhachDenVaDi()
    {
        var d = await Get();

        // Đến 21: S3, S9 (Booked) · S8 (Checkin) · một No-show (Cancel không tính). Đi 21: S5 (Checkout hôm nay) · S2 (Checkin trả hôm nay).
        Counts(d.Movement.DueIn).Should().Be((4, 1, 2, 1));
        Counts(d.Movement.DueOut).Should().Be((2, 1, 1, 0));
        (d.SystemDate, d.Date).Should().Be((Today, Today));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task KhachDenVaDi_MoiNgayXem_TrungBaoCao(int daysBack)
    {
        var day = Today.AddDays(-daysBack);

        var d = await Get(day);
        var arrivals = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Date = day, Tab = 0, PageSize = 20 });
        var departures = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Date = day, Tab = 1, PageSize = 20 });

        d.Movement.DueIn.Should().BeEquivalentTo(arrivals.Data.Summary);
        d.Movement.DueOut.Should().BeEquivalentTo(departures.Data.Summary);
        d.Date.Should().Be(day);
    }

    [Fact]
    public async Task DonChuaXepPhong_DemTheoDon_ChiNgayHeThong_KhongTheoNgayXem()
    {
        (await Get()).Attention.UnassignedArrivals.Should().Be(0, "S4 chưa xếp nhưng đến ngày 22; S8 chưa xếp nhưng đã nhận phòng");

        _rig.SeedStay(1, _rig.R7, _rig.TypeA, 1, At(Today, 14), At(Today.AddDays(1), 12));
        _rig.SeedStay(1, _rig.R7, _rig.TypeB, 1, At(Today, 15), At(Today.AddDays(1), 12));
        _rig.SeedStay(1, _rig.R6, _rig.TypeB, 2, At(Today, 14), At(Today.AddDays(1), 12));               // đã huỷ
        _rig.SeedStay(1, _rig.R2, _rig.TypeB, 1, At(Today.AddDays(1), 14), At(Today.AddDays(2), 12));   // đến ngày mai
        _rig.SeedStay(1, _rig.R1, _rig.TypeA, 1, At(Yesterday, 14), At(Today.AddDays(1), 12));          // đến hôm qua (hai đơn: theo Ngày xem hôm qua sẽ ra 2)
        _rig.SeedStay(1, _rig.R3, _rig.TypeA, 1, At(Yesterday, 14), At(Today.AddDays(1), 12));
        _rig.SeedStay(2, OtherHotelReservation(), _rig.TypeOther, 1, At(Today, 14), At(Today.AddDays(1), 12));

        (await Get()).Attention.UnassignedArrivals.Should().Be(1, "hai phòng của MỘT đơn");
        (await Get(Yesterday)).Attention.UnassignedArrivals.Should().Be(1, "luôn theo ngày hệ thống");
    }

    [Fact]
    public async Task QuaHanTraPhong_ChiPhongDonDangOCoNgayTraTruocNgayHeThong()
    {
        (await Get()).Attention.OverdueStays.Should().Be(0, "S2 trả đúng ngày D chưa phải quá hạn");

        _rig.SeedStay(1, _rig.R6, _rig.TypeA, 3, At(Yesterday.AddDays(-2), 14), At(Yesterday, 12));
        _rig.SeedStay(1, _rig.R6, _rig.TypeA, 3, At(Yesterday.AddDays(-3), 14), At(Yesterday.AddDays(-1), 12));
        _rig.SeedStay(1, _rig.R6, _rig.TypeA, 4, At(Yesterday.AddDays(-3), 14), At(Yesterday, 12), statusDate: Yesterday);   // đã trả
        _rig.SeedStay(2, OtherHotelReservation(), _rig.TypeOther, 3, At(Yesterday.AddDays(-2), 14), At(Yesterday, 12));

        (await Get()).Attention.OverdueStays.Should().Be(2, "đếm phòng của đơn, chỉ Checkin, chỉ khách sạn của vai trò");
        (await Get(Yesterday.AddDays(-2))).Attention.OverdueStays.Should().Be(2, "không theo Ngày xem");
    }

    [Fact]
    public async Task TonKho_DemDongAmVaDuoiDinhMuc_TrungBaoCaoTonKhoNgayHeThong_KhongPhanTrang()
    {
        var before = (await Get()).Attention;
        (before.StockBelowMinimum, before.StockNegative).Should().Be((0, 0), "BIA 85 ≥ 10, NUOC trên mức, OLD tắt theo dõi");

        _rig.SeedMovement(1, _rig.ProductBia, _rig.Warehouse1, 1, 80m, Today);       // BIA còn 5 < 10
        _rig.SeedMovement(1, _rig.ProductNuoc, _rig.Warehouse1, 1, 100m, Today);     // NUOC âm
        _rig.Clone("Product", _rig.ProductBia, 25, ("Code", "'P' || n.i"), ("Name", "'P' || n.i"));          // 25 sản phẩm theo dõi, không có biến động ⇒ dưới định mức

        var d = await Get(Yesterday);
        var report = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = Today, ToDate = Today, OnlyWarning = true, PageSize = 100 });

        d.Attention.StockNegative.Should().Be(1);
        d.Attention.StockBelowMinimum.Should().BeGreaterThan(20, "đếm mọi dòng, không theo cỡ trang");
        (d.Attention.StockBelowMinimum, d.Attention.StockNegative).Should().Be((
            report.Data.Rows.Count(x => x.Level == EStockLevel.BelowMinimum), report.Data.Rows.Count(x => x.Level == EStockLevel.Negative)));
    }

    [Fact]
    public async Task DuQuyen_LaySoCuaModuleChu_DungO()
    {
        var d = await Get();

        d.RoomMix.Should().BeEquivalentTo(new OperationsReportRoomMixDTO
        {
            Total = 40, Occupied = 18, DueOut = 6, Reserved = 5, Vacant = 11, OutOfOrder = 2, Dirty = 7, Cleaning = 3,
        });
        var a = d.Attention;
        (a.UrgentCleanRooms, a.NightAuditLagDays, a.OpenShifts, a.PendingCloseRequests, a.OverdueHolds, a.OpenComplaints, a.HighComplaints)
            .Should().Be(((int?)4, (int?)2, (int?)3, (int?)1, (int?)12, (int?)15, (int?)14));
        _rig.Logs().Should().Be(0, "lệnh đọc không ghi nhật ký thao tác");
    }

    [Fact]
    public async Task KhongQuyenNguonNao_KhongDocNguon_VaKhongCoThuocTinhTrongPhanHoi()
    {
        var sources = new OperationsReportOverviewSources();   // STRICT, không khai gì: gọi là lỗi

        var result = await _rig.Overview(sources).GetOverview(new OperationsReportDayQuery(), None);

        result.Status.Should().BeTrue(result.Message);
        sources.Calls.Should().Be(0);
        var json = JObject.Parse(JsonConvert.SerializeObject(result.Data));
        json.ContainsKey("RoomMix").Should().BeFalse();
        ((JObject)json["Attention"]!).Properties().Select(p => p.Name).Should().BeEquivalentTo("UnassignedArrivals", "OverdueStays", "StockBelowMinimum", "StockNegative");
        ((JObject)json["Movement"]!).Properties().Should().HaveCount(2);
    }

    [Theory]
    [InlineData("RoomPlan", "UrgentCleanRooms")]
    [InlineData("NightAudit", "NightAuditLagDays")]
    [InlineData("Shift", "OpenShifts,PendingCloseRequests")]
    [InlineData("Reservation", "OverdueHolds")]
    [InlineData("Complaint", "OpenComplaints,HighComplaints")]
    public async Task MotQuyen_ChiDocDungMotNguon_ChiCoThuocTinhCuaNguonDo(string source, string properties)
    {
        var rights = new OperationsReportOverviewRights(source == "RoomPlan", source == "NightAudit", source == "Shift", source == "Reservation", source == "Complaint");

        var result = await _rig.Overview(_sources).GetOverview(new OperationsReportDayQuery(), rights);

        result.Status.Should().BeTrue(result.Message);
        var expected = new[] { "UnassignedArrivals", "OverdueStays", "StockBelowMinimum", "StockNegative" }.Concat(properties.Split(',')).ToArray();
        var json = JObject.Parse(JsonConvert.SerializeObject(result.Data));
        ((JObject)json["Attention"]!).Properties().Select(p => p.Name).Should().BeEquivalentTo(expected);
        json.ContainsKey("RoomMix").Should().Be(source == "RoomPlan");
        var calls = new Dictionary<string, int>
        {
            ["RoomPlan"] = _sources.RoomPlan.Invocations.Count, ["NightAudit"] = _sources.NightAudit.Invocations.Count, ["Shift"] = _sources.Shift.Invocations.Count,
            ["Reservation"] = _sources.Reservation.Invocations.Count, ["Complaint"] = _sources.Complaint.Invocations.Count,
        };
        calls.Where(x => x.Value > 0).Select(x => x.Key).Should().Equal(source);
    }

    [Theory]
    [InlineData("RoomPlan")]
    [InlineData("NightAudit")]
    [InlineData("NightAuditNoLag")]
    [InlineData("Shift")]
    [InlineData("ShiftCloseRequest")]
    [InlineData("Reservation")]
    [InlineData("Complaint")]
    [InlineData("Stock")]
    public async Task MotNguonLoi_CaLenhLoi_KhongTraSoNao(string source)
    {
        IOperationsReportService? reports = null;
        switch (source)
        {
            case "RoomPlan":
                _sources.RoomPlan.Setup(x => x.GetSummary(It.IsAny<RoomPlanFilterQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Fail<RoomPlanSummaryDTO>());
                break;
            case "NightAudit":
                _sources.NightAudit.Setup(x => x.GetCurrentDate(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db"));
                break;
            case "NightAuditNoLag":
                _sources.NightAudit.Setup(x => x.GetCurrentDate(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(APIResponseWith<NightAuditCurrentDateDTO>.StatusOk(new NightAuditCurrentDateDTO()));
                break;
            case "Shift":
                _sources.Shift.Setup(x => x.Count(It.IsAny<ShiftSearchPagedCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(Fail<List<StatusCountDTO<EShiftStatus>>>());
                break;
            case "ShiftCloseRequest":
                _sources.Shift.Setup(x => x.CountCloseRequestsAsync(It.IsAny<ShiftCloseRequestSearchPagedCommand>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(Fail<List<StatusCountDTO<EShiftCloseRequestStatus>>>());
                break;
            case "Reservation":
                _sources.Reservation.Setup(x => x.GetOverdueHoldCount(It.IsAny<CancellationToken>())).ReturnsAsync(Fail<ReservationHoldAlertDTO>());
                break;
            case "Complaint":
                _sources.Complaint.Setup(x => x.Summary(It.IsAny<CancellationToken>())).ReturnsAsync(Fail<ComplaintSummaryDTO>());
                break;
            default:
                var stock = new Mock<IOperationsReportService>(MockBehavior.Strict);
                stock.Setup(x => x.GetStockWarnings(It.IsAny<CancellationToken>())).ReturnsAsync(Fail<OperationsReportStockWarningDTO>());
                reports = stock.Object;
                break;
        }

        var result = await _rig.Overview(_sources, reports: reports).GetOverview(new OperationsReportDayQuery(), All);

        (result.Status, result.Message, result.Data is null).Should().Be((false, OperationsReportRules.MsgReportFailed, true));
        _sources.Log.Entries.Should().Contain(x => x.Level >= LogLevel.Warning && x.Message.Contains("GetOverview"));
    }

    [Fact]
    public async Task HuyGiuaChung_NguonTraKhongThanhCong_LaHuy_KhongGhiNguonLoi()
    {
        using var request = new CancellationTokenSource();
        _sources.RoomPlan.Setup(x => x.GetSummary(It.IsAny<RoomPlanFilterQuery>(), It.IsAny<CancellationToken>()))
            .Callback(() => request.Cancel()).ReturnsAsync(Fail<RoomPlanSummaryDTO>());

        var act = () => _rig.Overview(_sources).GetOverview(new OperationsReportDayQuery(), All, request.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _sources.Log.Entries.Should().NotContain(x => x.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task NgayXem_CungLuatVoiGetDashboard_TuChoiThiKhongDocNguon()
    {
        var sources = new OperationsReportOverviewSources();

        var after = await _rig.Overview(sources).GetOverview(new OperationsReportDayQuery { Date = Today.AddDays(1) }, All);
        var before = await _rig.Overview(sources).GetOverview(new OperationsReportDayQuery { Date = DateTime.MinValue }, All);
        var dashboard = await _rig.Request().Service.GetDashboard(new OperationsReportDayQuery { Date = Today.AddDays(1) }, true);
        _rig.Base.Execute("DELETE FROM \"TimeSystem\"");
        var noDate = await _rig.Overview(sources).GetOverview(new OperationsReportDayQuery(), All);

        (after.Status, after.Message, after.Field).Should().Be((false, dashboard.Message, "Date"));
        (before.Status, before.Message).Should().Be((false, OperationsReportRules.MsgDayInvalid));
        (noDate.Status, noDate.Message).Should().Be((false, OperationsReportRules.MsgNoSystemDate));
        sources.Calls.Should().Be(0);
    }

    [Theory]
    [InlineData("", false, false, false, false, false)]
    [InlineData("roomplan/index,shift/index", true, false, true, false, false)]
    [InlineData("nightaudit/index,complaint/index", false, true, false, false, true)]
    [InlineData("reservation/index", false, false, false, true, false)]
    [InlineData("roomplan/export,nightaudit/detail,shift/edit,reservation/add,complaint/export", false, false, false, false, false)]
    public async Task Controller_QuyenTungNguon_KiemOMayChu_DungControllerVaIndex(string granted, bool roomPlan, bool nightAudit, bool shift, bool reservation, bool complaint)
    {
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, RoomServiceRig.ActorId.ToString())])) };
        http.Request.Headers["RoleCode"] = $"quanly-{RoomServiceRig.Dept1}";
        var controller = new OperationsReportController(_rig.Request().Service) { ControllerContext = new ControllerContext { HttpContext = http } };
        OperationsReportOverviewRights? passed = null;
        var overview = new Mock<IOperationsReportOverviewService>();
        overview.Setup(x => x.GetOverview(It.IsAny<OperationsReportDayQuery>(), It.IsAny<OperationsReportOverviewRights>(), It.IsAny<CancellationToken>()))
            .Callback((OperationsReportDayQuery _, OperationsReportOverviewRights r, CancellationToken _) => passed = r)
            .ReturnsAsync(APIResponseWith<OperationsReportOverviewDTO>.StatusOk(new OperationsReportOverviewDTO()));
        var rights = new FakeOperationsReportActionRights(("operationsreport/index," + granted).Split(',', StringSplitOptions.RemoveEmptyEntries));

        await controller.GetOverview(new OperationsReportDayQuery(), overview.Object, rights, CancellationToken.None);

        passed.Should().Be(new OperationsReportOverviewRights(roomPlan, nightAudit, shift, reservation, complaint));
    }

    private static APIResponse<T> Fail<T>() => APIResponseWith<T>.WithMessage(false, "lỗi nguồn");

    private static (int, int, int, int) Counts(OperationsReportArrivalSummaryDTO s) => (s.Expected, s.Done, s.Pending, s.NoShow);

    private static DateTime At(DateTime day, int hour) => day.AddHours(hour);

    private int OtherHotelReservation() => (int)_rig.Base.Count("SELECT Id FROM \"Reservation\" WHERE HotelId = 2 LIMIT 1");

    private async Task<OperationsReportOverviewDTO> Get(DateTime? day = null)
    {
        var result = await _rig.Overview(_sources).GetOverview(new OperationsReportDayQuery { Date = day }, All);
        result.Status.Should().BeTrue(result.Message);
        return result.Data;
    }
}
