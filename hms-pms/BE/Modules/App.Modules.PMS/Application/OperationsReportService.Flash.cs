using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-07 Báo cáo nhanh cuối ngày của <see cref="OperationsReportService"/> (R-15-07-6…21): trạng thái số liệu, Công suất, Doanh thu phòng / ADR / RevPAR, Tổng doanh thu + ba phần «trong đó» (phép kiểm)
/// + ba số phụ (lệch ⇒ dải, không chặn), Phòng / Khách đến và đi, Top 5 dịch vụ. Đọc VW-05 có ReadMark + đọc lặp ngày D. Chỉ đọc; không phân trang (R-15-07-29).
/// </summary>
public partial class OperationsReportService
{
    /// <inheritdoc />
    public Task<APIResponse<OperationsReportDailyFlashDTO>> GetDailyFlash(OperationsReportDayQuery query, CancellationToken ct = default)
        => RunAsync("GetDailyFlash", async token => APIResponseWith<OperationsReportDailyFlashDTO>.StatusOk(await BuildDailyFlashAsync(query.Date, token)), ct, query);

    /// <summary>
    /// Hàm làm gì: dựng báo cáo nhanh cho MỘT ngày X ≤ D (R-15-07-6): trống ⇒ mặc định (D − 1 khi đã đóng, không thì D). Tác dụng phụ: đọc VW-01, VW-14, VW-02, VW-03, VW-05, VW-07, VW-21.
    /// </summary>
    /// <param name="date">Ngày người dùng chọn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Báo cáo.</returns>
    private async Task<OperationsReportDailyFlashDTO> BuildDailyFlashAsync(DateTime? date, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var day = date?.Date ?? await DefaultFlashDateAsync(systemDate, ct);
        if (day > systemDate)
            throw new OperationsReportException(OperationsReportRules.CodeDateAfterSystem, OperationsReportRules.MsgDayAfterSystem(systemDate), "Date");
        var dataAt = Now();
        var states = await DayStatesAsync(day, day, ct);
        var snapshots = await SnapshotsAsync(states, ct);
        var (state, note) = OperationsReportMath.DataState(day, systemDate, states, SnapshotIds(snapshots));
        var available = (await AvailableAsync([day], systemDate, states, snapshots, ct)).GetValueOrDefault(day);
        var sold = OperationsReportMath.SoldOn(await ReadSoldStaysAsync(day, day, ct), day);
        var txs = await ReadTransactionsAsync(day, day, systemDate, ct);
        var bound = await RoomDayBoundAsync(ct);

        var dto = new OperationsReportDailyFlashDTO { Date = day, DataState = state, StateNote = note, Available = available, Sold = sold, OccupancyPercent = OperationsReportMath.Percent(sold, available) };
        FillRevenue(dto, txs, bound);
        await FillGuestsAsync(dto, day, ct);
        dto.TopServices = await TopServicesAsync(txs, ct);
        dto.Header = await HeaderAsync(EOperationsReportKind.DailyFlash, $"Ngày kinh doanh: {OperationsReportRules.Day(day)}", systemDate, dataAt, ct);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: khối Doanh thu + ADR / RevPAR (R-15-07-11…15): Tổng doanh thu = Σ Total Revenue; ba phần «trong đó» tính RIÊNG rồi kiểm cộng (sai ⇒ REPORT_FAILED); ba số phụ lệch ⇒ dải cảnh báo, KHÔNG chặn;
    /// chưa cấu hình ROOM_DAY (đủ hai vế) ⇒ Doanh thu phòng / ADR / RevPAR null + cảnh báo. Tác dụng phụ: không (thuần).
    /// </summary>
    /// <param name="dto">Báo cáo (đã có Phòng bán / khả dụng).</param>
    /// <param name="revenue">Giao dịch Revenue của X.</param>
    /// <param name="hotelHasRoomDay">Khách sạn đã gán ROOM_DAY.</param>
    internal static void FillRevenue(OperationsReportDailyFlashDTO dto, IReadOnlyCollection<OperationsReportTxRow> revenue, bool hotelHasRoomDay)
    {
        dto.TotalRevenue = revenue.Sum(x => x.Total);
        dto.RoomPart = revenue.Where(OperationsReportMath.IsRoomRevenue).Sum(x => x.Total);
        dto.HourPart = revenue.Where(x => x.BindingCode == OperationsReportRules.RoomHour).Sum(x => x.Total);
        dto.NonLodgingRevenue = OperationsReportMath.NonLodgingRevenue(revenue);
        dto.OtherPart = revenue.Where(x => !OperationsReportMath.IsRoomCharge(x) && x.BindingCode != OperationsReportRules.RoomHour).Sum(x => x.Total);
        OperationsReportMath.EnsureEqual("FlashRevenueParts", dto.RoomPart + dto.HourPart + dto.OtherPart + dto.NonLodgingRevenue, dto.TotalRevenue);
        dto.NetAmount = revenue.Sum(x => x.TotalFirstTax);
        dto.ServiceCharge = revenue.Sum(x => x.TotalService);
        dto.Tax = revenue.Sum(x => x.TotalTax);
        dto.Mismatch = dto.TotalRevenue - (dto.NetAmount + dto.ServiceCharge + dto.Tax);
        if (dto.Mismatch != 0)
            dto.Warnings.Add(OperationsReportRules.MsgMismatch(dto.Mismatch));

        dto.RoomDayNotConfigured = OperationsReportMath.RoomDayNotConfigured(hotelHasRoomDay, revenue);
        if (dto.RoomDayNotConfigured)
        {
            dto.Warnings.Add(OperationsReportRules.MsgRoomDayNotConfigured);
            return;
        }

        dto.RoomRevenue = dto.RoomPart;
        dto.Adr = OperationsReportMath.Ratio(dto.RoomPart, dto.Sold);
        dto.Revpar = OperationsReportMath.Ratio(dto.RoomPart, dto.Available);
    }

    /// <summary>
    /// Hàm làm gì: Phòng / Khách đến và đi (R-15-07-16…18): Phòng đến = phòng-đơn (mọi RentalType) Checkin / Checkout có ngày nhận = X; Phòng đi = Checkout có StatusDateSystem = X; Khách = số mã khách khác nhau
    /// còn ở tại X (VW-21 theo lô ≤ 100). Tác dụng phụ: hai lần đọc VW-03 + VW-21.
    /// </summary>
    /// <param name="dto">Báo cáo.</param>
    /// <param name="day">X.</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task FillGuestsAsync(OperationsReportDailyFlashDTO dto, DateTime day, CancellationToken ct)
    {
        var next = day.AddDays(1);
        var dateOnly = DateOnly.FromDateTime(day);
        var arrivals = await _reservationRooms.SearchAsync(predicate: x => (x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout) && x.CheckInTime >= day && x.CheckInTime < next,
            orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
        var departures = await _reservationRooms.SearchAsync(predicate: x => x.Status == EReservationRoomStatus.Checkout && x.StatusDateSystem == dateOnly,
            orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
        var lines = await GuestLinesAsync(arrivals.Concat(departures).Select(x => x.Id), ct);
        int Guests(IEnumerable<OperationsReportStayRow> stays) => stays
            .SelectMany(s => (lines.GetValueOrDefault(s.Id) ?? []).Where(g => OperationsReportMath.IsGuestAt(g.CheckInTime, g.CheckOutTime, s.CheckInTime, s.CheckOutTime, day)))
            .Select(g => g.CustomerId).Distinct().Count();
        dto.Arrivals = arrivals.Count;
        dto.Departures = departures.Count;
        dto.ArrivalGuests = Guests(arrivals);
        dto.DepartureGuests = Guests(departures);
    }

    /// <summary>
    /// Hàm làm gì: Top 5 dịch vụ (R-15-07-19): Σ Total theo ServiceId của giao dịch Revenue, loại ROOM_DAY / EAL_IN / EAL_OUT / ROOM_HOUR / CANCEL_FEE, chỉ tổng &gt; 0; giảm dần rồi Service.Code.
    /// Tác dụng phụ: một lần đọc dịch vụ (kể cả Ngừng sử dụng).
    /// </summary>
    /// <param name="revenue">Giao dịch Revenue của X.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tối đa 5 dòng.</returns>
    private async Task<List<OperationsReportTopServiceDTO>> TopServicesAsync(IReadOnlyCollection<OperationsReportTxRow> revenue, CancellationToken ct)
    {
        var sums = revenue.Where(x => x.BindingCode is null || !OperationsReportRules.TopExcludedCodes.Contains(x.BindingCode))
            .GroupBy(x => x.ServiceId).Select(g => (ServiceId: g.Key, Total: g.Sum(x => x.Total))).Where(x => x.Total > 0).ToList();
        var ids = sums.Select(x => x.ServiceId).ToList();
        var services = ids.Count == 0 ? [] : (await _services.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        return sums.Select(x => new OperationsReportTopServiceDTO { ServiceId = x.ServiceId, Code = services.GetValueOrDefault(x.ServiceId)?.Code ?? string.Empty, Name = services.GetValueOrDefault(x.ServiceId)?.Name ?? string.Empty, Total = x.Total })
            .OrderByDescending(x => x.Total).ThenBy(x => x.Code, StringComparer.Ordinal).Take(OperationsReportRules.TopServices).ToList();
    }
}
