using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-01 Công suất phòng (M1) + hộp chi tiết Phòng bán (M2) của <see cref="RevenueReportService"/>. Công thức: PRD §3 / <see cref="RevenueReportMath"/> (R-15-01-13…29).
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>>> GetOccupancy(RevenueReportOccupancyQuery query, CancellationToken ct = default)
        => RunAsync("GetOccupancy " + OccupancyFilter(query, IdsText(query.RoomTypeIds)), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>>.StatusOk(await BuildOccupancyAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính báo cáo Công suất (R-15-01-14…27): Phòng khả dụng (nhóm a / b), Phòng bán, Đã đặt chưa đến, Phòng chưa bán, Công suất %, Tạm tính; hàng Tổng từ tổng; phép kiểm cộng.
    /// Tham số: <paramref name="query"/> — bộ lọc; <paramref name="pageIndex"/> / <paramref name="pageSize"/> — trang (cỡ ≤ 0 ⇒ mọi dòng cho Xuất / In); <paramref name="ct"/>. Trả về: trang báo cáo.
    /// Tác dụng phụ: chỉ đọc; tham số sai / phép kiểm sai ⇒ <see cref="RevenueReportException"/>.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 ⇒ mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>> BuildOccupancyAsync(RevenueReportOccupancyQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        RevenueReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = RevenueReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate, occupancy: true);
        var types = await RoomTypesAsync(query.RoomTypeIds, ct);
        var typeIds = types.Select(x => x.Id).ToList();
        var typeSet = typeIds.ToHashSet();
        var dataAt = Now();

        var states = await DayStatesAsync(from, to, ct);
        var available = await AvailabilityAsync(from, to, systemDate, typeIds, states, ct);
        var stays = await ReadStaysAsync(from, to, ct);
        var sold = RevenueReportMath.CountNights(stays, from, to, x => RevenueReportMath.IsSold(x) && typeSet.Contains(x.RoomTypeId), ct);
        var booked = RevenueReportMath.CountNights(stays, from, to, x => RevenueReportMath.IsBooked(x) && typeSet.Contains(x.RoomTypeId), ct);
        var days = RevenueReportMath.Days(from, to);

        List<RevenueReportOccupancyRowDTO> rows;
        if (query.ViewMode == 0)
        {
            rows = days.Select(day => OccupancyRow(RevenueReportRules.Day(day),
                    available.Where(x => x.Key.Night == day).Sum(x => x.Value), sold.Where(x => x.Key.Night == day).Sum(x => x.Value), booked.Where(x => x.Key.Night == day).Sum(x => x.Value),
                    RevenueReportMath.IsProvisional(day, systemDate, states), RevenueReportMath.IsReopened(day, systemDate, states), day, null))
                .ToList();
        }
        else
        {
            rows = types.Select(type => OccupancyRow(type.Name,
                    available.Where(x => x.Key.RoomTypeId == type.Id).Sum(x => x.Value), sold.Where(x => x.Key.RoomTypeId == type.Id).Sum(x => x.Value), null,
                    false, false, null, type.Id))
                .ToList();
        }

        var total = OccupancyRow(RevenueReportRules.LabelTotal, available.Values.Sum(), sold.Values.Sum(), query.ViewMode == 0 ? booked.Values.Sum() : null,
            days.Any(x => RevenueReportMath.IsProvisional(x, systemDate, states)), days.Any(x => RevenueReportMath.IsReopened(x, systemDate, states)), null, null);
        RevenueReportMath.EnsureSum("Occupancy.Available", rows.Sum(x => x.Available), total.Available);
        RevenueReportMath.EnsureSum("Occupancy.Sold", rows.Sum(x => x.Sold), total.Sold);

        return new RevenueReportPageDTO<RevenueReportOccupancyRowDTO>
        {
            Header = await HeaderAsync(ERevenueReportKind.Occupancy, OccupancyFilter(query, IdsText(query.RoomTypeIds)), systemDate, dataAt, null, ct,
                OccupancyFilter(query, ReportFilterText.Names(query.RoomTypeIds, (await _roomTypes.GetAllAsync(ct)).ToDictionary(x => x.Id, x => x.Name)))),
            Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize,
            HasSystemDay = to >= systemDate, HasReopenedDay = total.Reopened,
        };
    }

    /// <summary>Hàm làm gì: dựng một dòng Công suất từ các tổng (R-15-01-22, 23). Tác dụng phụ: không.</summary>
    private static RevenueReportOccupancyRowDTO OccupancyRow(string label, int available, int sold, int? booked, bool provisional, bool reopened, DateTime? date, int? roomTypeId) => new()
    {
        Label = label, Date = date, RoomTypeId = roomTypeId, Available = available, Sold = sold, Booked = booked, Unsold = available - sold,
        OccupancyPercent = RevenueReportMath.Percent(sold, available), Provisional = provisional, Reopened = reopened,
    };

    /// <summary>Hàm làm gì: bộ lọc Công suất dạng chuỗi; nhật ký truyền MÃ (R-15-01-40), dòng in truyền TÊN. Tác dụng phụ: không.</summary>
    private static string OccupancyFilter(RevenueReportOccupancyQuery query, string roomTypes)
        => $"{RangeText(query.FromDate, query.ToDate)}; cách xem {(query.ViewMode == 1 ? "Theo loại phòng" : "Theo ngày")}; loại phòng {roomTypes}";

    /// <inheritdoc />
    public Task<APIResponse<List<RevenueReportOccupancyDetailRowDTO>>> GetOccupancyDetail(RevenueReportOccupancyDetailQuery query, CancellationToken ct = default)
        => RunAsync("GetOccupancyDetail", async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var systemDate = await RequireSystemDateAsync(token);
            if (query.Date is null)
                throw new RevenueReportException(RevenueReportRules.CodeDateRequired, RevenueReportRules.MsgDateRequired, nameof(query.Date));
            var day = query.Date.Value.Date;
            if (day > systemDate)
                throw new RevenueReportException(RevenueReportRules.CodeDateAfterSystem, RevenueReportRules.MsgOccupancyAfterSystem, nameof(query.Date));
            var types = await RoomTypesAsync(query.RoomTypeIds, token);
            var typeNames = types.ToDictionary(x => x.Id, x => x.Name);

            var stays = (await ReadStaysAsync(day, day, token))
                .Where(x => RevenueReportMath.IsSold(x) && RevenueReportMath.Covers(x, day) && typeNames.ContainsKey(x.RoomTypeId))
                .OrderBy(x => x.CheckInTime).ThenBy(x => x.Id).ToList();
            var page = Slice(stays, query.PageIndex, query.PageSize);
            var reservationIds = page.Select(x => x.ReservationId).Distinct().ToList();
            var roomIds = page.Where(x => x.RoomId.HasValue).Select(x => x.RoomId!.Value).Distinct().ToList();
            var reservations = reservationIds.Count == 0 ? [] : await _reservations.SearchAsync(predicate: x => reservationIds.Contains(x.Id), orderBy: null,
                select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference, OrdererFullName = x.OrdererFullName }, cancellationToken: token);
            var rooms = roomIds.Count == 0 ? [] : await _rooms.SearchAsync(predicate: x => roomIds.Contains(x.Id), orderBy: null, select: x => new Room { Id = x.Id, Code = x.Code }, cancellationToken: token);
            var byReservation = reservations.ToDictionary(x => x.Id);
            var roomCodes = rooms.ToDictionary(x => x.Id, x => x.Code);

            var rows = page.Select(x => new RevenueReportOccupancyDetailRowDTO
            {
                ReservationRoomId = x.Id, BookingReference = byReservation.TryGetValue(x.ReservationId, out var r) ? r.BookingReference : string.Empty,
                RoomCode = x.RoomId is { } roomId && roomCodes.TryGetValue(roomId, out var code) ? code : null, RoomTypeName = typeNames.GetValueOrDefault(x.RoomTypeId),
                CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime, Status = x.Status, OrdererFullName = r?.OrdererFullName ?? string.Empty,
            }).ToList();
            return APIResponse<List<RevenueReportOccupancyDetailRowDTO>>.CreatePaged(rows, stays.Count, query.PageSize, query.PageIndex);
        }, ct);

    /// <summary>Hàm làm gì: khoảng ngày dạng chuỗi dd/MM/yyyy. Tác dụng phụ: không.</summary>
    private static string RangeText(DateTime? from, DateTime? to)
        => $"từ {(from is { } f ? RevenueReportRules.Day(f) : "-")} đến {(to is { } t ? RevenueReportRules.Day(t) : "-")}";

    /// <summary>Hàm làm gì: danh sách mã dạng chuỗi («Tất cả» khi rỗng) — nhật ký chỉ ghi MÃ (R-15-13-28). Tác dụng phụ: không.</summary>
    private static string IdsText(IReadOnlyCollection<int>? ids)
        => ids is null || ids.Count == 0 ? "Tất cả" : string.Join(",", ids.Distinct().OrderBy(x => x));
}
