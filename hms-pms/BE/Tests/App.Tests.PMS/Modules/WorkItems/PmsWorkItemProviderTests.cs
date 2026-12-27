using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.WorkItems;

/// <summary>«Việc cần làm» của PMS ở trang đầu (A-237 · K4-2).</summary>
public sealed class PmsWorkItemProviderTests : IDisposable
{
    private readonly Mock<IHotelContext> _hotel = new(MockBehavior.Strict);
    private readonly Mock<ITimeSystemView> _time = new();
    private readonly Mock<IOperationsReportOverviewService> _overview = new();
    private readonly Mock<IOperationsReportService> _reports = new();
    private readonly Mock<IRoomPlanService> _roomPlan = new();
    private readonly Mock<IShiftService> _shifts = new();
    private readonly Mock<IReservationService> _reservations = new();
    private readonly Mock<IComplaintService> _complaints = new();
    private readonly Mock<IDeclarationService> _declarations = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private DateTime _systemDate = AppClock.Now.Date.AddDays(-2);

    private static readonly string[] AllScreens = ["NightAudit", "Reservation", "Declaration", "Housekeeping", "Shift", "Complaint", "Stock"];

    public PmsWorkItemProviderTests()
    {
        HotelIs(1);
        _time.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => new TimeSystemViewDTO { Date = _systemDate });
        _overview.Setup(x => x.CountOverdueStaysAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _overview.Setup(x => x.CountUnassignedArrivalsAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(3);
        _overview.Setup(x => x.GetMovementAsync(It.IsAny<DateTime>(), false, It.IsAny<CancellationToken>())).ReturnsAsync(new OperationsReportArrivalSummaryDTO { Expected = 9, Pending = 9 - 1 });
        _overview.Setup(x => x.GetMovementAsync(It.IsAny<DateTime>(), true, It.IsAny<CancellationToken>())).ReturnsAsync(new OperationsReportArrivalSummaryDTO { Expected = 7, Pending = 6 });
        _declarations.Setup(x => x.GetOverdueCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Ok(new DeclarationOverdueCountsDTO { OverdueVietnam = 1, OverdueForeign = 2, OverdueNoGuest = 4, Undetermined = 50 }));
        _reservations.Setup(x => x.GetOverdueHoldCount(It.IsAny<CancellationToken>())).ReturnsAsync(Ok(new ReservationHoldAlertDTO { Count = 2 }));
        _roomPlan.Setup(x => x.GetSummary(It.IsAny<RoomPlanFilterQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Ok(new RoomPlanSummaryDTO { Counts = new RoomPlanCountsDTO { UrgentClean = 5 } }));
        _shifts.Setup(x => x.CountCloseRequestsAsync(It.IsAny<ShiftCloseRequestSearchPagedCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Ok(new List<StatusCountDTO<EShiftCloseRequestStatus>> { new() { Status = EShiftCloseRequestStatus.Pending, Count = 4 }, new() { Status = EShiftCloseRequestStatus.Approved, Count = 30 } }));
        _complaints.Setup(x => x.Summary(It.IsAny<CancellationToken>())).ReturnsAsync(Ok(new ComplaintSummaryDTO { OpenCount = 9, HighCount = 2 }));
        _reports.Setup(x => x.GetStockWarnings(It.IsAny<CancellationToken>())).ReturnsAsync(Ok(new OperationsReportStockWarningDTO { BelowMinimum = 8, Negative = 1 }));
    }

    public void Dispose() => _cache.Dispose();

    private static APIResponse<T> Ok<T>(T data) => APIResponseWith<T>.StatusOk(data);

    private void HotelIs(int? id) => _hotel.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(id));

    private static WorkItemContext Role(params string[] screens)
        => new(1, "R", 1, screens.Select(x => UtilityFunction.Md5Hash($"{x}/index".ToLower())));

    private Task<IReadOnlyList<WorkItemDTO>> RunAsync(params string[] screens)
        => new PmsWorkItemProvider(new Mock<ILogger<PmsWorkItemProvider>>().Object, _hotel.Object, _time.Object, _cache, _overview.Object, _reports.Object, _roomPlan.Object, _shifts.Object,
            _reservations.Object, _complaints.Object, _declarations.Object).GetAsync(Role(screens));

    [Fact]
    public async Task DuQuyen_DungThuTu_Muc_SoVaManDich()
    {
        var items = await RunAsync(AllScreens);

        items.Select(x => (x.Key, x.Severity, x.Count, x.ControllerId)).Should().Equal(
            ("pms.nightAuditLag", "danger", 2, "NightAudit"),
            ("pms.overdueStays", "danger", 1, "Reservation"),
            ("pms.overdueDeclarations", "danger", 7, "Declaration"),
            ("pms.unassignedArrivals", "warn", 3, "Reservation"),
            ("pms.overdueHolds", "warn", 2, "Reservation"),
            ("pms.urgentCleanRooms", "warn", 5, "Housekeeping"),
            ("pms.pendingCloseRequests", "warn", 4, "Shift"),
            ("pms.highComplaints", "warn", 2, "Complaint"),
            ("pms.negativeStock", "warn", 1, "Stock"),
            ("pms.arrivalsToday", "info", 8, "Reservation"),
            ("pms.departuresToday", "info", 6, "Reservation"));
        items.Single(x => x.Key == "pms.unassignedArrivals").Title.Should().Be("3 đơn đến hôm nay chưa xếp phòng");
    }

    [Fact]
    public async Task TreMotNgay_Warn_KhongTre_KhongCoViec()
    {
        _systemDate = AppClock.Now.Date.AddDays(-1);
        (await RunAsync("NightAudit")).Should().ContainSingle().Which.Severity.Should().Be("warn");

        _systemDate = AppClock.Now.Date;
        (await RunAsync("NightAudit")).Should().BeEmpty();
    }

    [Fact]
    public async Task ThieuQuyen_KhongTraViec_KhongDocNguon()
    {
        var items = await RunAsync("Complaint");

        items.Select(x => x.Key).Should().Equal("pms.highComplaints");
        _declarations.Invocations.Should().BeEmpty();
        _overview.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task ChuaGanKhachSan_Rong_KhongRequire_KhongDocGi()
    {
        HotelIs(null);   // mock Strict: gọi RecordViolation (đường RequireHotelIdAsync) là đỏ

        (await RunAsync(AllScreens)).Should().BeEmpty();
        _time.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task ChuaCoNgayHeThong_Rong()
    {
        _time.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync((TimeSystemViewDTO?)null);

        (await RunAsync(AllScreens)).Should().BeEmpty();
        _overview.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task MotNguonLoi_ChiBoViecDo()
    {
        _complaints.Setup(x => x.Summary(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        _reports.Setup(x => x.GetStockWarnings(It.IsAny<CancellationToken>())).ReturnsAsync(APIResponseWith<OperationsReportStockWarningDTO>.WithMessage(false, "lỗi"));

        var keys = (await RunAsync(AllScreens)).Select(x => x.Key).ToList();

        keys.Should().HaveCount(9).And.NotContain(["pms.highComplaints", "pms.negativeStock"]);
    }

    [Fact]
    public async Task NhoSoDemTheoKhachSan_KhachSanKhacDemLai()
    {
        await RunAsync(AllScreens);
        await RunAsync(AllScreens);
        _complaints.Invocations.Should().HaveCount(1);

        HotelIs(2);
        await RunAsync(AllScreens);
        _complaints.Invocations.Should().HaveCount(2);
    }
}
