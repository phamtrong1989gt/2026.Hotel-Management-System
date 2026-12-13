using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using PTCore.AspNetCore;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// Danh sách «Tất cả ca» (F-10-05): D1 ca chưa đóng luôn hiện và đứng đầu (đúng cả khi phân trang), hàng chip, D6 «Bộ lọc nâng cao» chỉ mở cột đã thấy trên lưới, và D3 ngưỡng chỉ lộ SAU lệnh Xem chênh lệch.
/// </summary>
public sealed class ShiftListTests : IDisposable
{
    private static readonly DateOnly From = new(2026, 12, 5);
    private static readonly DateOnly To = new(2026, 12, 11);

    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private int Seed(int user, byte status, string openedAt, int hotelId = 1, int recountCount = 0)
        => _rig.Base.SeedRaw("Shift", ("HotelId", hotelId), ("UserId", user), ("Status", (int)status), ("OpenedAt", openedAt), ("OpeningCash", "0.0"), ("RecountCount", recountCount),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", user));

    /// <summary>Hai ca đã đóng trong khoảng, một ca đã đóng ngoài khoảng, một ca đang mở và một ca chờ duyệt đều ngoài khoảng, cùng một ca đang mở ở khách sạn khác.</summary>
    private (int ClosedNew, int ClosedOlder, int ClosedOutside, int Open, int Pending, int OtherHotel) SeedList()
        => (Seed(ShiftRig.Owner, 1, "2026-12-10 08:00:00"), Seed(ShiftRig.Owner, 1, "2026-12-09 08:00:00"), Seed(ShiftRig.Owner, 1, "2026-11-01 08:00:00"),
            Seed(ShiftRig.Manager, 0, "2026-10-01 08:00:00"), Seed(ShiftRig.OtherOwner, 2, "2026-11-15 08:00:00"), Seed(ShiftRig.Owner, 0, "2026-12-11 08:00:00", hotelId: 2));

    private static ShiftSearchPagedCommand Command(int page = 1, int size = 50) => new() { OpenedAtFrom = From, OpenedAtTo = To, PageIndex = page, PageSize = size };

    private async Task<List<int>> Rows(ShiftSearchPagedCommand command)
    {
        var request = _rig.Request(ShiftRig.Manager);
        var page = await request.Service.SearchPagedAsync(command);
        page.Status.Should().BeTrue(page.Message + " " + request.Errors);
        command.SearchState().Error.Should().BeNull();
        return page.Data.Select(x => x.Id).ToList();
    }

    [Fact]
    public async Task D1_CaChuaDong_LuonHien_DungDau_RoiCaDaDongTheoGioMoGiamDan()
    {
        var s = SeedList();

        (await Rows(Command())).Should().Equal(s.Pending, s.Open, s.ClosedNew, s.ClosedOlder);
    }

    [Fact]
    public async Task KhoangNgay_TinhTheoNgayHeThongLucMoCa_CaCuChuaCoThiTheoNgayThat()
    {
        // ca đóng mở ngày THẬT 11/12 nhưng ngày hệ thống 01/12; ca đóng khác mở thật 08/12 và chưa có ngày hệ thống (ca cũ)
        var lagged = _rig.Base.SeedRaw("Shift", ("HotelId", 1), ("UserId", ShiftRig.Owner), ("Status", 1), ("OpenedAt", "2026-12-11 08:00:00"), ("BusinessDate", "2026-12-01 00:00:00"), ("OpeningCash", "0.0"), ("RecountCount", 0), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", ShiftRig.Owner));
        var legacy = Seed(ShiftRig.Owner, 1, "2026-12-08 08:00:00");
        var onSystemDay = new ShiftSearchPagedCommand { OpenedAtFrom = new DateOnly(2026, 12, 1), OpenedAtTo = new DateOnly(2026, 12, 1), PageIndex = 1, PageSize = 50 };
        var onRealDay = new ShiftSearchPagedCommand { OpenedAtFrom = new DateOnly(2026, 12, 11), OpenedAtTo = new DateOnly(2026, 12, 11), PageIndex = 1, PageSize = 50 };
        var legacyDay = new ShiftSearchPagedCommand { OpenedAtFrom = new DateOnly(2026, 12, 8), OpenedAtTo = new DateOnly(2026, 12, 8), PageIndex = 1, PageSize = 50 };

        (await Rows(onSystemDay)).Should().Equal(lagged);
        (await Rows(onRealDay)).Should().BeEmpty("ngày thật 11/12 không còn là ngày của ca có ngày hệ thống 01/12");
        (await Rows(legacyDay)).Should().Equal(legacy);
    }

    [Fact]
    public async Task D1_PhanTrang_KhongLapKhongSot_TongDung()
    {
        var s = SeedList();
        var seen = new List<int>();
        for (var index = 1; index <= 4; index++)
        {
            var page = await _rig.Request(ShiftRig.Manager).Service.SearchPagedAsync(Command(index, 1));
            page.Total.Should().Be(4);
            seen.AddRange(page.Data.Select(x => x.Id));
        }

        seen.Should().Equal(s.Pending, s.Open, s.ClosedNew, s.ClosedOlder);
    }

    [Fact]
    public async Task D1_NguoiDungSapTheoCot_CaChuaDongVanDungDau()
    {
        var s = SeedList();
        var command = Command();
        command.SortBy = "openedAt";
        command.SortType = "asc";

        (await Rows(command)).Should().Equal(s.Open, s.Pending, s.ClosedOlder, s.ClosedNew);
    }

    [Fact]
    public async Task D1_LocTrangThai_KhoangNgayChiApChoCaDaDong()
    {
        var s = SeedList();
        var closed = Command();
        closed.Status = (byte)EShiftStatus.Closed;
        var open = Command();
        open.Status = (byte)EShiftStatus.Open;
        var unclosed = Command();
        unclosed.Unclosed = true;
        unclosed.Status = (byte)EShiftStatus.Closed;   // «Chưa đóng» ưu tiên hơn trạng thái

        (await Rows(closed)).Should().Equal(s.ClosedNew, s.ClosedOlder);
        (await Rows(open)).Should().Equal(s.Open);
        (await Rows(unclosed)).Should().Equal(s.Pending, s.Open);
    }

    [Fact]
    public async Task MoSauTheoMaCa_BoKhoangNgay_KhongSangKhachSanKhac()
    {
        var s = SeedList();
        var outside = Command();
        outside.Id = s.ClosedOutside;
        var other = Command();
        other.Id = s.OtherHotel;

        (await Rows(outside)).Should().Equal(s.ClosedOutside);
        (await Rows(other)).Should().BeEmpty();
    }

    [Fact]
    public async Task HangChip_DemTheoMoiBoLocTruTrangThai_CungDieuKienNgay()
    {
        SeedList();
        var command = Command();
        command.Status = (byte)EShiftStatus.Closed;

        var chips = await _rig.Request(ShiftRig.Manager).Service.Count(command);

        chips.Status.Should().BeTrue(chips.Message);
        chips.Data.Select(x => (x.Status, x.Count)).Should().Equal((null, 4), (EShiftStatus.Open, 1), (EShiftStatus.PendingClose, 1), (EShiftStatus.Closed, 2));
    }

    [Fact]
    public void D6_TruongLocDuoc_ChiCoCotDaThayTrenLuoi()
        => SearchFilterBuilder.FieldsOf<App.Modules.PMS.Domain.Shift, ShiftSearchPagedCommand>().Select(x => x.Name)
            .Should().BeEquivalentTo("id", "openedAt", "closedAt", "status", "openingCash", "recountCount");

    [Fact]
    public async Task D6_BoLocNangCao_VaVoiKhoangNgayVaKhachSan_NhomHoacKhongNoiPhamVi()
    {
        var recounted = Seed(ShiftRig.Owner, 1, "2026-12-08 08:00:00", recountCount: 2);
        var plain = Seed(ShiftRig.Owner, 1, "2026-12-07 08:00:00");
        Seed(ShiftRig.Owner, 1, "2026-11-01 08:00:00", recountCount: 2);                    // ngoài khoảng
        Seed(ShiftRig.Manager, 0, "2026-12-11 08:00:00", hotelId: 2, recountCount: 2);     // khách sạn khác

        var exact = Command();
        exact.Filter = And(Leaf("recountCount", "eq", "2"));
        var either = Command();
        either.Filter = Or(Leaf("recountCount", "eq", "2"), Leaf("recountCount", "eq", "0"));

        (await Rows(exact)).Should().Equal(recounted);
        (await Rows(either)).Should().Equal(recounted, plain);
    }

    [Theory]
    [InlineData("expectedCash", "gte", "0")]
    [InlineData("countedCash", "gte", "0")]
    [InlineData("difference", "eq", "0")]
    [InlineData("firstCountedCash", "gte", "0")]
    [InlineData("lastViewedCountedCash", "gte", "0")]
    [InlineData("userId", "eq", "501")]
    [InlineData("approvedByUserId", "eq", "502")]
    public async Task D6_TruongCam_KhongTraDongNao_Http400(string field, string operation, string value)
    {
        SeedList();
        foreach (var call in new Func<ShiftSearchPagedCommand, Task<object>>[]
        {
            async command => (await _rig.Request(ShiftRig.Manager).Service.SearchPagedAsync(command)).Data,
            async command => (await _rig.Request(ShiftRig.Manager).Service.Count(command)).Data,
        })
        {
            var command = Command();
            command.Filter = And(Leaf(field, operation, value));
            var action = new ActionContext(new DefaultHttpContext { Request = { Method = "GET" } }, new RouteData(), new ControllerActionDescriptor { ActionName = "SearchPaged" });
            var executing = new ActionExecutingContext(action, [], new Dictionary<string, object?> { ["model"] = command }, new object());
            var executed = new ActionExecutedContext(action, [], new object());

            await new SearchFilterActionFilter().OnActionExecutionAsync(executing, async () =>
            {
                var data = await call(command);
                if (data is List<ShiftDTO> rows)
                    rows.Should().BeEmpty();
                executed.Result = new OkObjectResult(data);
                return executed;
            });

            command.SearchState().Error.Should().NotBeNull(field);
            executed.Result.Should().BeOfType<BadRequestObjectResult>(field);
        }
    }

    [Fact]
    public async Task D3_NguongChiTraSauKhiXemChenhLech_GuiLaiTraDungNhuCu()
    {
        _rig.SetSetting(1, threshold: 20_000m);
        await _rig.OpenAsync(ShiftRig.Owner, 100_000m);

        var request = _rig.Request();
        var view = await request.Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 50_000m, RequestId = "view-d3" });
        _rig.SetSettingThreshold(1, 90_000m);
        var again = await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 50_000m, RequestId = "view-d3" });

        view.Status.Should().BeTrue(view.Message + request.Errors);
        view.Data.DifferenceThreshold.Should().Be(20_000m);
        again.Data.DifferenceThreshold.Should().Be(20_000m, "gửi lại cùng RequestId trả đúng kết quả đã lưu");
        foreach (var before in new[] { typeof(ShiftCurrentDTO), typeof(ShiftOpenContextDTO), typeof(ShiftDTO) })
            before.GetProperties().Select(x => x.Name).Should().NotContain("DifferenceThreshold", "đếm mù (A-108 / A-126): trước khi xem không lộ ngưỡng");
    }

    [Fact]
    public async Task D3_KhongDatNguong_HoacQuanLyXemDeDongCuongBuc_ThiTrong()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 100_000m);
        var view = await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 50_000m, RequestId = "view-no" });
        _rig.SetSetting(1, threshold: 20_000m);
        var forced = await _rig.Request(ShiftRig.Manager).Service.ForceViewDifference(new ShiftViewDifferenceCommand { ShiftId = shiftId, CountedCash = 50_000m, RequestId = "fv-d3" });

        view.Data.DifferenceThreshold.Should().BeNull();
        forced.Status.Should().BeTrue(forced.Message);
        forced.Data.DifferenceThreshold.Should().BeNull();
    }

    private int SeedClosed(string closedAt, string? closedBusinessDate = null, int closeKind = 0, int user = ShiftRig.Owner)
        => _rig.Base.SeedRaw("Shift", ("HotelId", 1), ("UserId", user), ("Status", 1), ("OpenedAt", "2026-12-08 07:00:00"), ("ClosedAt", closedAt), ("ClosedBusinessDate", closedBusinessDate),
            ("CloseKind", closeKind), ("OpeningCash", "0.0"), ("RecountCount", 0), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", user));

    [Fact]
    public async Task LocGioDong_TheoNgayHeThongLucDong_CaChuaDongKhongChenVao()
    {
        var lagged = SeedClosed("2026-12-10 09:00:00", "2026-12-09 00:00:00");   // đóng thật 10/12, ngày hệ thống 09/12
        var legacy = SeedClosed("2026-12-09 15:00:00");                          // ca cũ chưa có ngày hệ thống
        SeedClosed("2026-12-11 09:00:00");                                       // ngoài khoảng đóng
        Seed(ShiftRig.Manager, 0, "2026-12-09 08:00:00");                        // đang mở: không được chen vào
        var command = Command();
        command.ClosedAtFrom = command.ClosedAtTo = new DateOnly(2026, 12, 9);

        (await Rows(command)).Should().BeEquivalentTo(new[] { lagged, legacy });
        var chips = await _rig.Request(ShiftRig.Manager).Service.Count(command);
        chips.Data.Select(x => (x.Status, x.Count)).Should().Equal((null, 2), (EShiftStatus.Open, 0), (EShiftStatus.PendingClose, 0), (EShiftStatus.Closed, 2));
    }

    [Fact]
    public async Task LocLoaiDong_ChiCaDaDong_DemChipCungBoLoc()
    {
        var forced = SeedClosed("2026-12-09 09:00:00", closeKind: 1);
        var normal = SeedClosed("2026-12-09 10:00:00");
        Seed(ShiftRig.Manager, 0, "2026-12-09 08:00:00");
        var byForced = Command();
        byForced.CloseKind = (byte)EShiftCloseKind.Forced;
        var byNormal = Command();
        byNormal.CloseKind = (byte)EShiftCloseKind.Normal;

        (await Rows(byForced)).Should().Equal(forced);
        (await Rows(byNormal)).Should().Equal(normal);
        var chips = await _rig.Request(ShiftRig.Manager).Service.Count(byForced);
        chips.Data.Select(x => x.Count).Should().Equal(1, 0, 0, 1);
    }

    [Fact]
    public async Task LocSai_LoaiDongLa_HoacNgayDongNguoc_BaoLoi()
    {
        var kind = Command();
        kind.CloseKind = 2;
        var reversed = Command();
        reversed.ClosedAtFrom = new DateOnly(2026, 12, 9);
        reversed.ClosedAtTo = new DateOnly(2026, 12, 8);

        var badKind = await _rig.Request(ShiftRig.Manager).Service.SearchPagedAsync(kind);
        var badRange = await _rig.Request(ShiftRig.Manager).Service.SearchPagedAsync(reversed);

        badKind.Status.Should().BeFalse();
        badKind.Message.Should().Be(ShiftRules.MsgFilterInvalid);
        badRange.Status.Should().BeFalse();
        badRange.Message.Should().Be(ShiftRules.MsgDateRange);
        badRange.Field.Should().Be("ClosedAtTo");
    }

    [Fact]
    public async Task YeuCauDongCa_LocTheoChuCa_VaNgayHeThongLucGui()
    {
        int Sent(int user, string createdDate, string? businessDate)
        {
            var shiftId = Seed(user, 1, "2026-12-08 07:00:00");   // ca đã đóng: chỉ mục duy nhất cho một người MỘT ca chưa đóng
            return _rig.Base.SeedRaw("ShiftCloseRequest", ("HotelId", 1), ("ShiftId", shiftId), ("Status", 0), ("CountedCash", "0.0"), ("ExpectedCash", "0.0"), ("Difference", "0.0"),
                ("DifferenceReason", "x"), ("ThresholdAtRequest", "0.0"), ("CreatedDate", createdDate), ("BusinessDate", businessDate), ("CreatedUser", user));
        }

        var lagged = Sent(ShiftRig.Owner, "2026-12-10 09:00:00", "2026-12-09 00:00:00");
        var legacy = Sent(ShiftRig.OtherOwner, "2026-12-09 09:00:00", null);
        var later = Sent(ShiftRig.Owner, "2026-12-11 09:00:00", "2026-12-11 00:00:00");

        async Task<List<int>> Found(ShiftCloseRequestSearchPagedCommand command)
        {
            var page = await _rig.Request(ShiftRig.Manager).Service.SearchCloseRequestsAsync(command);
            page.Status.Should().BeTrue(page.Message);
            return page.Data.Select(x => x.Id).ToList();
        }

        var day = new DateOnly(2026, 12, 9);
        (await Found(new ShiftCloseRequestSearchPagedCommand { CreatedDateFrom = day, CreatedDateTo = day, PageIndex = 1, PageSize = 50 })).Should().BeEquivalentTo(new[] { lagged, legacy });
        (await Found(new ShiftCloseRequestSearchPagedCommand { UserId = ShiftRig.Owner, PageIndex = 1, PageSize = 50 })).Should().BeEquivalentTo(new[] { lagged, later });

        var reversed = await _rig.Request(ShiftRig.Manager).Service.SearchCloseRequestsAsync(
            new ShiftCloseRequestSearchPagedCommand { CreatedDateFrom = day, CreatedDateTo = day.AddDays(-1), PageIndex = 1, PageSize = 50 });
        reversed.Status.Should().BeFalse();
        reversed.Field.Should().Be("CreatedDateTo");

        // Số trên chip: cùng bộ lọc với danh sách nhưng BỎ lọc trạng thái.
        var counts = await _rig.Request(ShiftRig.Manager).Service.CountCloseRequestsAsync(
            new ShiftCloseRequestSearchPagedCommand { Status = 1, UserId = ShiftRig.Owner });
        counts.Status.Should().BeTrue(counts.Message);
        // Dòng đầu = «Tất cả» (status null), rồi đủ bốn trạng thái.
        counts.Data.Select(x => x.Count).Should().Equal(2, 2, 0, 0, 0);
    }

    [Fact]
    public async Task NguoiDungCoCa_ChiKhachSanDangDung_TimKhongDau()
    {
        Seed(ShiftRig.Owner, 1, "2026-12-08 08:00:00");
        Seed(ShiftRig.Owner, 1, "2026-12-09 08:00:00");
        Seed(ShiftRig.Manager, 0, "2026-12-09 08:00:00");
        Seed(ShiftRig.OtherOwner, 1, "2026-12-09 08:00:00", hotelId: 2);

        var all = await _rig.Request(ShiftRig.Manager, namedUsers: true).Service.SearchUsersAsync(null);
        var folded = await _rig.Request(ShiftRig.Manager, namedUsers: true).Service.SearchUsersAsync("ten thu");
        var none = await _rig.Request(ShiftRig.Manager, namedUsers: true).Service.SearchUsersAsync("khong co");

        all.Status.Should().BeTrue(all.Message);
        all.Data.Select(x => x.Id).Should().Equal(ShiftRig.Owner, ShiftRig.Manager);
        all.Data.Select(x => x.DisplayName).Should().AllBe(NamingUserMappingService.Name);
        folded.Data.Should().HaveCount(2);
        none.Data.Should().BeEmpty();
    }

    private static string Leaf(string field, string operation, string value) => $"{{\"field\":\"{field}\",\"operator\":\"{operation}\",\"value\":{value}}}";

    private static string And(params string[] items) => $"{{\"op\":\"and\",\"items\":[{string.Join(',', items)}]}}";

    private static string Or(params string[] items) => $"{{\"op\":\"or\",\"items\":[{string.Join(',', items)}]}}";
}
