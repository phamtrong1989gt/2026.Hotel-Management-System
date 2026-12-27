using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Gói B của Dashboard (F-15-10; R-15-10-33…42). Chỉ ĐỌC, dùng lại số đã công bố của module chủ, KHÔNG chép công thức: Khách đến và đi = vị từ + khối tổng hợp của báo cáo
/// Khách đến và đi; đơn chưa xếp phòng = bộ đếm lối tắt của Đặt phòng; Tình trạng phòng = Sơ đồ phòng; chậm đóng ngày, ca, giữ chỗ, khiếu nại = dịch vụ của module chủ;
/// tồn kho = dòng cảnh báo của báo cáo Tồn kho ngày D. Các nguồn đọc TUẦN TỰ (chung một DbContext). Nguồn thiếu quyền không được đọc; một nguồn lỗi ⇒ cả lệnh lỗi.
/// </summary>
public sealed class OperationsReportOverviewService : IOperationsReportOverviewService
{
    private readonly ILogger<OperationsReportOverviewService> _logger;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IOperationsReportService _reports;
    private readonly IRoomPlanService _roomPlan;
    private readonly INightAuditService _nightAudit;
    private readonly IShiftService _shifts;
    private readonly IReservationService _reservationService;
    private readonly IComplaintService _complaints;

    /// <summary>
    /// Hàm làm gì: nhận các nguồn đọc của GetOverview — repository và báo cáo của chính module, dịch vụ đã công bố của module khác (R-15-10-4). Tác dụng phụ: không.
    /// </summary>
    public OperationsReportOverviewService(
        ILogger<OperationsReportOverviewService> logger, IHotelContext hotelContext, ITimeSystemView timeSystem, IReservationRepository reservations,
        IReservationRoomRepository reservationRooms, IOperationsReportService reports, IRoomPlanService roomPlan, INightAuditService nightAudit, IShiftService shifts,
        IReservationService reservationService, IComplaintService complaints)
    {
        _logger = logger;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _reports = reports;
        _roomPlan = roomPlan;
        _nightAudit = nightAudit;
        _shifts = shifts;
        _reservationService = reservationService;
        _complaints = complaints;
    }

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportOverviewDTO>> GetOverview(OperationsReportDayQuery query, OperationsReportOverviewRights rights, CancellationToken ct = default)
        => OperationsReportRunner.RunAsync(_logger, _hotelContext, "GetOverview", async token =>
        {
            var systemDate = (await _timeSystem.GetAsync(token))?.Date.Date
                ?? throw new OperationsReportException(OperationsReportRules.CodeNoSystemDate, OperationsReportRules.MsgNoSystemDate);
            var day = OperationsReportService.ResolveViewDay(query.Date, systemDate);
            var dto = new OperationsReportOverviewDTO { DataAt = AppClock.Now, SystemDate = systemDate, Date = day };
            var attention = dto.Attention;

            dto.Movement.DueIn = await GetMovementAsync(day, departures: false, token);
            dto.Movement.DueOut = await GetMovementAsync(day, departures: true, token);
            attention.UnassignedArrivals = await CountUnassignedArrivalsAsync(systemDate, token);
            attention.OverdueStays = await CountOverdueStaysAsync(systemDate, token);

            if (rights.RoomPlan)
            {
                var counts = Required(await _roomPlan.GetSummary(new RoomPlanFilterQuery(), token), "RoomPlan", token).Counts;
                dto.RoomMix = new OperationsReportRoomMixDTO
                {
                    Total = counts.Total, Occupied = counts.Occupied, DueOut = counts.DueOut, Reserved = counts.Reserved, Vacant = counts.Vacant,
                    OutOfOrder = counts.OutOfOrder, Dirty = counts.Dirty, Cleaning = counts.Cleaning,
                };
                attention.UrgentCleanRooms = counts.UrgentClean;
            }

            if (rights.NightAudit)
                attention.NightAuditLagDays = Required(await _nightAudit.GetCurrentDate(token), "NightAudit", token).LagDays ?? throw SourceFailed("NightAudit", token);
            if (rights.Shift)
            {
                var shifts = Required(await _shifts.Count(new ShiftSearchPagedCommand(), token), "Shift", token);
                attention.OpenShifts = shifts.FirstOrDefault(x => x.Status == EShiftStatus.Open)?.Count ?? 0;
                var requests = Required(await _shifts.CountCloseRequestsAsync(new ShiftCloseRequestSearchPagedCommand(), token), "ShiftCloseRequest", token);
                attention.PendingCloseRequests = requests.FirstOrDefault(x => x.Status == EShiftCloseRequestStatus.Pending)?.Count ?? 0;
            }

            if (rights.Reservation)
                attention.OverdueHolds = Required(await _reservationService.GetOverdueHoldCount(token), "OverdueHold", token).Count;
            if (rights.Complaint)
            {
                var complaints = Required(await _complaints.Summary(token), "Complaint", token);
                attention.OpenComplaints = complaints.OpenCount;
                attention.HighComplaints = complaints.HighCount;
            }

            var stock = Required(await _reports.GetStockWarnings(token), "Stock", token);
            attention.StockBelowMinimum = stock.BelowMinimum;
            attention.StockNegative = stock.Negative;

            return APIResponseWith<OperationsReportOverviewDTO>.StatusOk(dto);
        }, ct, query);

    /// <summary>Hàm làm gì: khối tổng hợp Khách đến (hoặc đi) của một ngày — cùng vị từ và hàm đếm với báo cáo Khách đến và đi (R-15-10-34). Tác dụng phụ: một lần đọc.</summary>
    public async Task<OperationsReportArrivalSummaryDTO> GetMovementAsync(DateTime day, bool departures, CancellationToken ct = default)
    {
        var stays = await _reservationRooms.SearchAsync(predicate: OperationsReportService.StayPredicate(day, departures),
            select: x => new OperationsReportStayRow { Id = x.Id, Status = x.Status }, cancellationToken: ct);
        return OperationsReportService.Summary(stays.ToList(), departures);
    }

    /// <summary>
    /// Hàm làm gì: số ĐƠN có phòng-đơn Booked chưa xếp phòng, nhận trong ngày D — đúng lối tắt «Chưa xếp hôm nay» của Đặt phòng (decisions Reservation #130), dùng lại bộ đếm của nó
    /// (R-15-10-35). Tác dụng phụ: hai lần đọc.
    /// </summary>
    public async Task<int> CountUnassignedArrivalsAsync(DateTime systemDate, CancellationToken ct = default)
    {
        var filter = new ReservationSearchFilter { SystemDate = systemDate, Now = AppClock.Now };
        var (_, counts) = await _reservations.CountShortcutsAsync(filter, ct);
        return counts.GetValueOrDefault((int)EReservationShortcut.Unassigned);
    }

    /// <inheritdoc />
    public Task<int> CountOverdueStaysAsync(DateTime systemDate, CancellationToken ct = default)
        => _reservationRooms.CountAsync(x => x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < systemDate, ct);

    /// <summary>Số liệu của một nguồn; nguồn trả không thành công ⇒ cả lệnh lỗi (R-15-10-42).</summary>
    private static TData Required<TData>(APIResponse<TData> response, string source, CancellationToken token)
        => response.Status && response.Data is { } data ? data : throw SourceFailed(source, token);

    /// <summary>
    /// Hàm làm gì: lỗi «Lỗi tính báo cáo» gắn tên nguồn cho log máy chủ. Lượt đã quá 60 giây hoặc bị huỷ thì ném huỷ thay vì ghi nguồn đó lỗi (nguồn trả không thành công vì bị cắt).
    /// Tham số: tên nguồn, token của lượt đọc. Trả về: ngoại lệ để nơi gọi ném. Tác dụng phụ: ném <see cref="OperationCanceledException"/> khi token đã huỷ.
    /// </summary>
    private static OperationsReportException SourceFailed(string source, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, source);
    }
}
