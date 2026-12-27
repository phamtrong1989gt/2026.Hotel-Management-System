using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// «Việc cần làm» của PMS ở trang đầu (A-237 · K4-2). Chỉ ĐỌC, dùng lại số của module chủ (cùng nguồn với Dashboard và thẻ quá hạn của Khai báo). Chỉ trả việc có số &gt; 0 và vai trò xem được màn đích.
/// Đơn vị chưa gán khách sạn hoặc khách sạn chưa có ngày hệ thống ⇒ rỗng. Một nguồn lỗi ⇒ bỏ riêng việc đó. Số đếm nhớ 45 giây theo khách sạn + ngày hệ thống (trang đầu mở rất thường xuyên).
/// </summary>
public sealed class PmsWorkItemProvider : IWorkItemProvider
{
    internal static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(45);

    private readonly ILogger<PmsWorkItemProvider> _logger;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IMemoryCache _cache;
    private readonly IOperationsReportOverviewService _overview;
    private readonly IOperationsReportService _reports;
    private readonly IRoomPlanService _roomPlan;
    private readonly IShiftService _shifts;
    private readonly IReservationService _reservations;
    private readonly IComplaintService _complaints;
    private readonly IDeclarationService _declarations;

    /// <summary>Nhận các nguồn đọc đã công bố của module.</summary>
    public PmsWorkItemProvider(
        ILogger<PmsWorkItemProvider> logger, IHotelContext hotelContext, ITimeSystemView timeSystem, IMemoryCache cache, IOperationsReportOverviewService overview,
        IOperationsReportService reports, IRoomPlanService roomPlan, IShiftService shifts, IReservationService reservations, IComplaintService complaints, IDeclarationService declarations)
    {
        _logger = logger;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _cache = cache;
        _overview = overview;
        _reports = reports;
        _roomPlan = roomPlan;
        _shifts = shifts;
        _reservations = reservations;
        _complaints = complaints;
        _declarations = declarations;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkItemDTO>> GetAsync(WorkItemContext context, CancellationToken ct = default)
    {
        // [Guard] GetHotelIdAsync, KHÔNG RequireHotelIdAsync: đơn vị chưa gán khách sạn mà ghi vi phạm thì cả yêu cầu của lõi thành 400.
        if (await _hotelContext.GetHotelIdAsync(ct) is not { } hotelId)
            return [];
        if ((await _timeSystem.GetAsync(ct))?.Date.Date is not { } systemDate)
            return [];

        var items = new List<WorkItemDTO>();

        async Task Add(string name, string controller, string severity, Func<Task<int>> count, Func<int, string> title, Func<int, string>? severityOf = null)
        {
            if (!context.Can(controller, "Index"))
                return;
            try
            {
                var key = $"pms.workitem:{hotelId}:{systemDate:yyyyMMdd}:{name}";
                if (!_cache.TryGetValue(key, out int value))
                {
                    value = await count();
                    _cache.Set(key, value, CacheLifetime);
                }
                if (value > 0)
                    items.Add(new WorkItemDTO { Key = "pms." + name, Count = value, Severity = severityOf?.Invoke(value) ?? severity, ControllerId = controller, Title = title(value) });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Việc cần làm {WorkItem}: không đếm được — bỏ riêng việc này", name);
            }
        }

        // Thứ tự trong cùng một mức giữ nguyên (lõi sắp ổn định theo mức).
        await Add("nightAuditLag", "NightAudit", WorkItemSeverity.Warn,
            () => Task.FromResult(NightAuditDateRules.LagDays(NightAuditDateRules.ClockDate(), systemDate)),
            n => $"Ngày hệ thống đang trễ {n} ngày, cần đóng ngày", n => n >= 2 ? WorkItemSeverity.Danger : WorkItemSeverity.Warn);
        await Add("overdueStays", "Reservation", WorkItemSeverity.Danger,
            () => _overview.CountOverdueStaysAsync(systemDate, ct), n => $"{n} phòng quá hạn trả");
        await Add("overdueDeclarations", "Declaration", WorkItemSeverity.Danger,
            async () =>
            {
                var data = Data(await _declarations.GetOverdueCountsAsync(ct));
                return data.OverdueVietnam + data.OverdueForeign + data.OverdueNoGuest;
            },
            n => $"{n} hồ sơ khai báo lưu trú quá hạn");
        await Add("unassignedArrivals", "Reservation", WorkItemSeverity.Warn,
            () => _overview.CountUnassignedArrivalsAsync(systemDate, ct), n => $"{n} đơn đến hôm nay chưa xếp phòng");
        await Add("overdueHolds", "Reservation", WorkItemSeverity.Warn,
            async () => Data(await _reservations.GetOverdueHoldCount(ct)).Count, n => $"{n} giữ chỗ quá hạn");
        await Add("urgentCleanRooms", "Housekeeping", WorkItemSeverity.Warn,
            async () => Data(await _roomPlan.GetSummary(new RoomPlanFilterQuery(), ct)).Counts.UrgentClean, n => $"{n} phòng cần dọn gấp");
        await Add("pendingCloseRequests", "Shift", WorkItemSeverity.Warn,
            async () => Data(await _shifts.CountCloseRequestsAsync(new ShiftCloseRequestSearchPagedCommand(), ct))
                .FirstOrDefault(x => x.Status == EShiftCloseRequestStatus.Pending)?.Count ?? 0,
            n => $"{n} phiếu đóng ca chờ duyệt");
        await Add("highComplaints", "Complaint", WorkItemSeverity.Warn,
            async () => Data(await _complaints.Summary(ct)).HighCount, n => $"{n} khiếu nại mức cao chưa xử lý xong");
        await Add("negativeStock", "Stock", WorkItemSeverity.Warn,
            async () => Data(await _reports.GetStockWarnings(ct)).Negative, n => $"{n} mặt hàng đang tồn kho âm");
        await Add("arrivalsToday", "Reservation", WorkItemSeverity.Info,
            async () => (await _overview.GetMovementAsync(systemDate, departures: false, ct)).Pending, n => $"{n} phòng khách đến hôm nay chưa nhận");
        await Add("departuresToday", "Reservation", WorkItemSeverity.Info,
            async () => (await _overview.GetMovementAsync(systemDate, departures: true, ct)).Pending, n => $"{n} phòng khách đi hôm nay chưa trả");

        return items;
    }

    private static T Data<T>(APIResponse<T> response) => response.Status && response.Data is { } data ? data : throw new InvalidOperationException($"Nguồn trả không thành công: {response.Message}");
}
