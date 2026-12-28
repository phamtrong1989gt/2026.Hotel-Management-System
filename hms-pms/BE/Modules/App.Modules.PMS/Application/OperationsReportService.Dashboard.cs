using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-10 Dashboard của quản lý khách sạn của <see cref="OperationsReportService"/> (R-15-10-6…14, 24…31 — Gói A): Công suất, ADR, RevPAR, Tổng doanh thu của Ngày xem + Lũy kế tháng, số của ngày liền trước,
/// 7 ngày tới Ngày xem, 14 đêm từ D+1, Dịch vụ doanh thu cao, phòng trống đêm D+1 (VW-02), khai báo quá hạn (VW-15).
/// Mỗi nguồn đọc MỘT lượt cho cả khoảng có trần (R-15-10-18; VW-02 tối đa hai lượt), cộng theo ngày trong bộ nhớ. Thiếu quyền Doanh thu ⇒ KHÔNG đọc sổ giao dịch, không trả số tiền nào (R-15-10-29). KHÔNG Xuất / In / nhật ký (R-15-10-23). Chỉ đọc.
/// </summary>
public partial class OperationsReportService
{
    /// <summary>
    /// Hàm làm gì: chọn Ngày xem của Dashboard (R-15-10-6, 18) — MỘT luật cho GetDashboard và GetOverview (R-15-10-33). Tham số: ngày gửi lên (trống = D), ngày hệ thống D.
    /// Trả về: ngày (phần ngày). Ném: ngoài miền ngày ⇒ DATE_INVALID; sau D ⇒ DATE_AFTER_SYSTEM. Tác dụng phụ: không.
    /// </summary>
    internal static DateTime ResolveViewDay(DateTime? date, DateTime systemDate)
    {
        var day = (date ?? systemDate).Date;
        // Dưới mốc này ngày liền trước / 7 ngày tới X ra ngoài miền ngày (AddDays ném lỗi) ⇒ ngày sai, không đọc gì (R-15-10-6).
        if (day < DateTime.MinValue.AddDays(OperationsReportRules.DashboardTrendDays - 1))
            throw new OperationsReportException(OperationsReportRules.CodeDateInvalid, OperationsReportRules.MsgDayInvalid, "Date");
        if (day > systemDate)
            throw new OperationsReportException(OperationsReportRules.CodeDateAfterSystem, OperationsReportRules.MsgDayAfterSystem(systemDate), "Date");
        return day;
    }

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportDashboardDTO>> GetDashboard(OperationsReportDayQuery query, bool revenueAllowed, CancellationToken ct = default)
        => RunAsync("GetDashboard", async token =>
        {
            var systemDate = await RequireSystemDateAsync(token);
            var day = ResolveViewDay(query.Date, systemDate);
            var dataAt = Now();
            var previousDay = day.AddDays(-1);
            var monthStart = new DateTime(day.Year, day.Month, 1);
            var trendStart = day.AddDays(1 - OperationsReportRules.DashboardTrendDays);
            var monthFrom = await MonthFromAsync(monthStart, systemDate, token);
            // R-15-10-18: khoảng đọc phủ cả lũy kế tháng, 7 ngày và ngày liền trước (ngày 1 của tháng ⇒ cuối tháng trước); lũy kế Công suất / ADR / RevPAR chỉ từ monthFrom, lũy kế doanh thu từ đầu tháng.
            var from = monthStart < trendStart ? monthStart : trendStart;
            var nights = OperationsReportMath.Days(from, day);
            var states = await DayStatesAsync(from, day, token);
            var snapshots = await SnapshotsAsync(states, token);

            // VW-02: các đêm không có số chốt (Phòng khả dụng) + 14 đêm D+1 … D+14 (bảng đêm mai và biểu đồ dùng chung).
            var tomorrow = systemDate.AddDays(1);
            var (past, forward) = await ReadDashboardNightsAsync(LiveNights(nights, systemDate, states, snapshots), tomorrow, token);
            var available = AvailableFrom(nights, systemDate, states, snapshots, past);
            var stays = await ReadSoldStaysAsync(from, day, token);
            var sold = nights.ToDictionary(x => x, x => OperationsReportMath.SoldOn(stays, x));

            var revenue = revenueAllowed ? await ReadTransactionsAsync(from, day, systemDate, token) : [];
            var revenueByDay = revenue.ToLookup(x => x.DateSystem.Date);
            var roomRevenue = nights.ToDictionary(x => x, x => OperationsReportMath.RoomRevenue(revenueByDay[x]));
            var bound = revenueAllowed && await RoomDayBoundAsync(token);
            bool NotConfigured(DateTime x) => revenueAllowed && OperationsReportMath.RoomDayNotConfigured(bound, revenueByDay[x]);
            var snapshotIds = SnapshotIds(snapshots);
            var (state, note) = OperationsReportMath.DataState(day, systemDate, states, snapshotIds);

            var dto = new OperationsReportDashboardDTO { DataAt = dataAt, SystemDate = systemDate, Date = day, DataState = state, StateNote = note, Tomorrow = tomorrow, RevenueAllowed = revenueAllowed, MonthFrom = monthFrom };
            FillDashboardMetrics(dto, nights.Where(x => x >= monthFrom).ToList(), available, sold, roomRevenue, NotConfigured(day), revenueAllowed);
            if (SnapshotOf(day, systemDate, states, snapshots) is null)
            {
                var nonLodgingTypes = await NonLodgingRooms.TypeIdsAsync(_roomTypes, token);
                dto.ExcludedRooms = Math.Max(0, await _rooms.CountAsync(x => !nonLodgingTypes.Contains(x.RoomTypeId), token) - available[day]);
            }

            // Ngày liền trước: cùng hàm tính (cùng luật «-» R-15-10-9, 10, 11) trên khoảng một đêm của nó.
            var previous = new OperationsReportDashboardDTO { Date = previousDay, DataState = OperationsReportMath.DataState(previousDay, systemDate, states, snapshotIds).State };
            FillDashboardMetrics(previous, [previousDay], available, sold, roomRevenue, NotConfigured(previousDay), revenueAllowed);
            dto.Previous = new OperationsReportDashboardPreviousDTO
            {
                Date = previousDay, DataState = previous.DataState, OccupancyPercent = previous.OccupancyPercent, Adr = previous.Adr, Revpar = previous.Revpar,
                Revenue = revenueAllowed ? revenueByDay[previousDay].Sum(x => x.Total) : null,
            };
            dto.Trend = OperationsReportMath.Days(trendStart, day).Select(x => new OperationsReportDashboardTrendDayDTO
            {
                Date = x, OccupancyPercent = OperationsReportMath.Percent(sold[x], available[x]), DataState = OperationsReportMath.DataState(x, systemDate, states, snapshotIds).State,
                Revenue = revenueAllowed ? revenueByDay[x].Sum(t => t.Total) : null,
            }).ToList();
            if (revenueAllowed)
            {
                dto.Revenue = new OperationsReportDashboardRevenueDTO { Day = revenueByDay[day].Sum(x => x.Total), MonthToDate = revenue.Where(x => x.DateSystem.Date >= monthStart).Sum(x => x.Total) };
                dto.TopServices = await TopServicesAsync(revenueByDay[day].ToList(), token);
            }

            FillForward(dto, forward);
            await FillTomorrowAsync(dto, forward, token);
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
    /// X chưa đóng (nhãn Tạm tính), Phòng bán &gt; 0 mà Doanh thu phòng = 0 ⇒ ADR / RevPAR của X null + «Chưa ghi tiền phòng của ngày», lũy kế ADR / RevPAR tới ngày liền trước.
    /// <paramref name="money"/> false (thiếu quyền Doanh thu — R-15-10-29) ⇒ chỉ Công suất, không số tiền và không cờ suy từ tiền. Tác dụng phụ: không.
    /// </summary>
    /// <param name="dto">Dashboard (đã có Date / DataState).</param>
    /// <param name="nights">Đêm của kỳ lũy kế tới X (R-15-10-48; X trước ngày bắt đầu hoạt động ⇒ rỗng, lũy kế null; ngày liền trước: chỉ đêm đó).</param>
    /// <param name="available">Phòng khả dụng theo đêm.</param>
    /// <param name="sold">Phòng bán theo đêm.</param>
    /// <param name="roomRevenue">Doanh thu phòng theo ngày.</param>
    /// <param name="notConfigured">Chưa cấu hình ROOM_DAY (đủ hai vế, cho X).</param>
    /// <param name="money">Được tính phần tiền.</param>
    internal static void FillDashboardMetrics(OperationsReportDashboardDTO dto, IReadOnlyList<DateTime> nights, IReadOnlyDictionary<DateTime, int> available,
        IReadOnlyDictionary<DateTime, int> sold, IReadOnlyDictionary<DateTime, decimal> roomRevenue, bool notConfigured, bool money = true)
    {
        var day = dto.Date;
        dto.Available = available.GetValueOrDefault(day);
        dto.Sold = sold.GetValueOrDefault(day);
        dto.OccupancyPercent = OperationsReportMath.Percent(dto.Sold, dto.Available);
        dto.MonthOccupancyPercent = OperationsReportMath.Percent(nights.Sum(x => sold.GetValueOrDefault(x)), nights.Sum(x => available.GetValueOrDefault(x)));
        if (!money)
            return;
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
    /// Hàm làm gì: đọc VW-02 cho Dashboard (R-15-10-18). Hai nhu cầu: đêm KHÔNG có số chốt trong khoảng tới X (Phòng khả dụng) và 14 đêm D+1 … D+14. Đoạn đêm sống liền với D+1 (có đêm D — Ngày xem = D) ⇒ MỘT lượt
    /// [đêm sống đầu, D+15); ngược lại HAI lượt riêng, mỗi lượt có trần (khoảng tới X: nhiều nhất một tháng hoặc 7 đêm; phía trước: đúng 14 đêm) — không lượt nào dài theo D − X. Tác dụng phụ: 1…2 lần gọi VW-02.
    /// </summary>
    /// <param name="liveNights">Đêm không có số chốt, tăng dần (trong khoảng tới X).</param>
    /// <param name="tomorrow">D+1.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng VW-02 cho Phòng khả dụng và dòng cho phía trước (cùng một tập khi gộp).</returns>
    private async Task<(List<ReservationNightAvailabilityDTO> Past, List<ReservationNightAvailabilityDTO> Forward)> ReadDashboardNightsAsync(IReadOnlyList<DateTime> liveNights, DateTime tomorrow,
        CancellationToken ct)
    {
        var forwardEnd = tomorrow.AddDays(OperationsReportRules.DashboardForwardNights);
        if (liveNights.Count > 0 && liveNights[^1].AddDays(1) == tomorrow)
        {
            var merged = await LodgingNightsAsync(liveNights[0], forwardEnd, ct);
            return (merged, merged);
        }

        List<ReservationNightAvailabilityDTO> past = liveNights.Count == 0 ? [] : await LodgingNightsAsync(liveNights[0], liveNights[^1].AddDays(1), ct);
        return (past, await LodgingNightsAsync(tomorrow, forwardEnd, ct));
    }

    /// <summary>
    /// Hàm làm gì: 14 đêm từ D+1 (R-15-10-27): mỗi đêm Σ TotalRooms, Σ HeldRooms của mọi loại phòng đang Sử dụng; phòng trống / vượt tính theo TỪNG LOẠI rồi mới cộng (R-15-10-12 — VW-02 trả một dòng mỗi
    /// loại mỗi đêm). Tác dụng phụ: không.
    /// </summary>
    /// <param name="dto">Dashboard (đã có Tomorrow).</param>
    /// <param name="rows">Dòng VW-02 đã đọc (đêm trước D+1 bỏ qua).</param>
    private static void FillForward(OperationsReportDashboardDTO dto, IReadOnlyCollection<ReservationNightAvailabilityDTO> rows)
    {
        var byNight = rows.ToLookup(x => x.Night.Date);
        dto.Forward = Enumerable.Range(0, OperationsReportRules.DashboardForwardNights).Select(i => dto.Tomorrow.AddDays(i))
            .Select(night => new OperationsReportDashboardForwardNightDTO
            {
                Date = night, TotalRooms = byNight[night].Sum(x => x.TotalRooms), HeldRooms = byNight[night].Sum(x => x.HeldRooms),
                FreeRooms = byNight[night].Sum(x => Math.Max(0, x.TotalRooms - x.HeldRooms)), Overbooked = byNight[night].Sum(x => Math.Max(0, x.HeldRooms - x.TotalRooms)),
            })
            .ToList();
    }

    /// <summary>
    /// Hàm làm gì: phòng trống đêm [D+1, D+2) theo loại phòng (R-15-10-12): VW-02 TotalRooms / HeldRooms; Free = max(0, Total − Held); Vượt = Held − Total khi dương; thẻ = Σ Free. Tác dụng phụ: đọc loại phòng.
    /// </summary>
    /// <param name="dto">Dashboard.</param>
    /// <param name="stock">Dòng VW-02 đã đọc (chỉ lấy đêm D+1).</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task FillTomorrowAsync(OperationsReportDashboardDTO dto, IReadOnlyCollection<ReservationNightAvailabilityDTO> stock, CancellationToken ct)
    {
        var types = (await _roomTypes.GetAllAsync(ct)).ToDictionary(x => x.Id);
        dto.TomorrowRows = stock.Where(x => x.Night.Date == dto.Tomorrow).GroupBy(x => x.RoomTypeId)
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
