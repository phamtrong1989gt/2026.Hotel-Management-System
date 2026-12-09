using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-10 Dashboard của quản lý khách sạn của <see cref="OperationsReportService"/> (R-15-10-6…14): Tỷ lệ lấp đầy, ADR, RevPAR của Ngày xem + Lũy kế tháng, phòng trống đêm D+1 (VW-02), khai báo quá hạn (VW-15).
/// KHÔNG Xuất / In / nhật ký (R-15-10-23). Chỉ đọc.
/// </summary>
public partial class OperationsReportService
{
    /// <inheritdoc />
    public Task<APIResponse<OperationsReportDashboardDTO>> GetDashboard(OperationsReportDayQuery query, CancellationToken ct = default)
        => RunAsync("GetDashboard", async token =>
        {
            var systemDate = await RequireSystemDateAsync(token);
            var day = (query.Date ?? systemDate).Date;
            if (day > systemDate)
                throw new OperationsReportException(OperationsReportRules.CodeDateAfterSystem, OperationsReportRules.MsgDayAfterSystem(systemDate), "Date");
            var dataAt = Now();
            var monthStart = new DateTime(day.Year, day.Month, 1);
            var nights = OperationsReportMath.Days(monthStart, day);
            var states = await DayStatesAsync(monthStart, day, token);
            var snapshots = await SnapshotsAsync(states, token);
            var available = await AvailableAsync(nights, systemDate, states, snapshots, token);
            var stays = await ReadSoldStaysAsync(monthStart, day, token);
            var sold = nights.ToDictionary(x => x, x => OperationsReportMath.SoldOn(stays, x));
            var revenue = await ReadTransactionsAsync(monthStart, day, systemDate, token);
            var roomRevenue = nights.ToDictionary(x => x, x => OperationsReportMath.RoomRevenue(revenue.Where(t => t.DateSystem.Date == x)));
            var (state, note) = OperationsReportMath.DataState(day, systemDate, states, SnapshotIds(snapshots));
            var notConfigured = OperationsReportMath.RoomDayNotConfigured(await RoomDayBoundAsync(token), revenue.Where(x => x.DateSystem.Date == day));

            var dto = new OperationsReportDashboardDTO { DataAt = dataAt, SystemDate = systemDate, Date = day, DataState = state, StateNote = note, Tomorrow = systemDate.AddDays(1) };
            FillDashboardMetrics(dto, nights, available, sold, roomRevenue, notConfigured);
            await FillTomorrowAsync(dto, token);
            var overdue = await _declarations.GetOverdueCountsAsync(token);
            if (!overdue.Status || overdue.Data is null)
                throw new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, "VW-15");
            dto.OverdueVietnam = overdue.Data.OverdueVietnam;
            dto.OverdueForeign = overdue.Data.OverdueForeign;
            dto.OverdueNoGuest = overdue.Data.OverdueNoGuest;
            dto.OverdueTotal = dto.OverdueVietnam + dto.OverdueForeign + dto.OverdueNoGuest;
            return APIResponseWith<OperationsReportDashboardDTO>.StatusOk(dto);
        }, ct, query);

    /// <summary>
    /// Hàm làm gì: bốn số của Ngày xem X và Lũy kế tháng (R-15-10-7…11) — tính THUẦN từ số theo đêm: Công suất / ADR / RevPAR = tổng ÷ tổng (không trung bình); chưa cấu hình ROOM_DAY ⇒ ADR / RevPAR null;
    /// X chưa đóng (nhãn Tạm tính), Phòng bán &gt; 0 mà Doanh thu phòng = 0 ⇒ ADR / RevPAR của X null + «Chưa ghi tiền phòng của ngày», lũy kế ADR / RevPAR tới ngày liền trước. Tác dụng phụ: không.
    /// </summary>
    /// <param name="dto">Dashboard (đã có Date / DataState).</param>
    /// <param name="nights">Đêm từ đầu tháng tới X.</param>
    /// <param name="available">Phòng khả dụng theo đêm.</param>
    /// <param name="sold">Phòng bán theo đêm.</param>
    /// <param name="roomRevenue">Doanh thu phòng theo ngày.</param>
    /// <param name="notConfigured">Chưa cấu hình ROOM_DAY (đủ hai vế, cho X).</param>
    internal static void FillDashboardMetrics(OperationsReportDashboardDTO dto, IReadOnlyList<DateTime> nights, IReadOnlyDictionary<DateTime, int> available,
        IReadOnlyDictionary<DateTime, int> sold, IReadOnlyDictionary<DateTime, decimal> roomRevenue, bool notConfigured)
    {
        var day = dto.Date;
        dto.Available = available.GetValueOrDefault(day);
        dto.Sold = sold.GetValueOrDefault(day);
        dto.OccupancyPercent = OperationsReportMath.Percent(dto.Sold, dto.Available);
        dto.MonthOccupancyPercent = OperationsReportMath.Percent(nights.Sum(x => sold.GetValueOrDefault(x)), nights.Sum(x => available.GetValueOrDefault(x)));
        dto.RoomDayNotConfigured = notConfigured;
        if (notConfigured)
            return;

        var revenueDay = roomRevenue.GetValueOrDefault(day);
        dto.RoomRevenueMissing = dto.DataState == EOperationsDataState.Provisional && revenueDay == 0 && dto.Sold > 0;
        var monthNights = dto.RoomRevenueMissing ? nights.Where(x => x < day).ToList() : [.. nights];
        dto.MonthUntilPrevious = dto.RoomRevenueMissing;
        if (!dto.RoomRevenueMissing)
        {
            dto.Adr = OperationsReportMath.Ratio(revenueDay, dto.Sold);
            dto.Revpar = OperationsReportMath.Ratio(revenueDay, dto.Available);
        }

        var monthRevenue = monthNights.Sum(x => roomRevenue.GetValueOrDefault(x));
        dto.MonthAdr = OperationsReportMath.Ratio(monthRevenue, monthNights.Sum(x => sold.GetValueOrDefault(x)));
        dto.MonthRevpar = OperationsReportMath.Ratio(monthRevenue, monthNights.Sum(x => available.GetValueOrDefault(x)));
    }

    /// <summary>
    /// Hàm làm gì: phòng trống đêm [D+1, D+2) theo loại phòng (R-15-10-12): VW-02 TotalRooms / HeldRooms; Free = max(0, Total − Held); Vượt = Held − Total khi dương; thẻ = Σ Free. Tác dụng phụ: một lời gọi VW-02 + đọc loại phòng.
    /// </summary>
    /// <param name="dto">Dashboard.</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task FillTomorrowAsync(OperationsReportDashboardDTO dto, CancellationToken ct)
    {
        var rows = await _availability.GetNightlyAsync(null, dto.Tomorrow, dto.Tomorrow.AddDays(1), ct);
        var types = (await _roomTypes.GetAllAsync(ct)).ToDictionary(x => x.Id);
        dto.TomorrowRows = rows.Where(x => x.Night.Date == dto.Tomorrow).GroupBy(x => x.RoomTypeId)
            .Select(g =>
            {
                var total = g.Sum(x => x.TotalRooms);
                var held = g.Sum(x => x.HeldRooms);
                return new OperationsReportTomorrowRowDTO
                {
                    RoomTypeId = g.Key, RoomTypeName = types.GetValueOrDefault(g.Key)?.Name ?? g.First().RoomTypeName ?? string.Empty, TotalRooms = total, HeldRooms = held,
                    FreeRooms = Math.Max(0, total - held), Overbooked = Math.Max(0, held - total),
                };
            })
            .OrderBy(x => types.GetValueOrDefault(x.RoomTypeId)?.Order ?? int.MaxValue).ThenBy(x => x.RoomTypeName, StringComparer.Ordinal).ToList();
        dto.TomorrowFree = dto.TomorrowRows.Sum(x => x.FreeRooms);
    }
}
