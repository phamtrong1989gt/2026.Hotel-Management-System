using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-16 Số đêm lưu trú trung bình và số khách (M3) của <see cref="GuestReportService"/>: VW-03 dạng DANH SÁCH lọc Checkout + thuê ngày + ngày trả trong kỳ + loại phòng (R-15-16-18); GuestCount = dòng khách
/// CHƯA gỡ (R-15-16-14); số thuê giờ không tính = CountAsync, không đọc dòng (R-15-16-19).
/// </summary>
public partial class GuestReportService
{
    /// <inheritdoc />
    public Task<APIResponse<GuestReportStayPageDTO>> GetStayLength(GuestReportStayQuery query, CancellationToken ct = default)
        => RunAsync($"GetStayLength {query.FromDate:yyyy-MM-dd}…{query.ToDate:yyyy-MM-dd} t[{Ids(query.RoomTypeIds)}]", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<GuestReportStayPageDTO>.StatusOk(await BuildStayAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính F-15-16 cho một bộ lọc (Xem, Xuất, In dùng chung). Tham số: bộ lọc, trang (≤ 0 ⇒ mọi dòng). Trả về: kết quả. Tác dụng phụ: chỉ đọc; mã loại phòng lạ ⇒ NOT_FOUND; vượt trần ⇒ RANGE_TOO_HEAVY.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    private async Task<GuestReportStayPageDTO> BuildStayAsync(GuestReportStayQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var selected = (query.RoomTypeIds ?? []).Distinct().ToList();
        await RoomTypesAsync(selected, ct);
        var typeNames = (await _roomTypes.GetAllAsync(ct)).ToDictionary(x => x.Id, x => x.Name);
        var dataAt = Now();
        var toExclusive = to.AddDays(1);

        Expression<Func<ReservationRoom, bool>> predicate = x => x.Status == EReservationRoomStatus.Checkout && x.RentalType == ERentalType.Day
            && x.CheckOutTime >= from && x.CheckOutTime < toExclusive && (selected.Count == 0 || selected.Contains(x.RoomTypeId));
        var stays = await ReadStaysAsync(predicate, ct);
        var guestCount = (await ReadGuestLinesAsync(stays.Select(x => x.Id), x => x.CheckOutTime == null, ct)).GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.Count());
        var (rows, total) = GuestReportMath.StayRows(stays.Select(x => (x.RoomTypeId, GuestReportMath.Nights(x.RentalType, x.CheckInTime, x.CheckOutTime), guestCount.GetValueOrDefault(x.Id))), typeNames);
        if (total.Stays != stays.Count)
            throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "SumRows=Total");   // R-15-16-20
        var hourly = await _reservationRooms.CountAsync(x => x.Status == EReservationRoomStatus.Checkout && x.RentalType == ERentalType.Hour && x.CheckOutTime >= from && x.CheckOutTime < toExclusive, ct);

        var header = await HeaderAsync(EGuestReportKind.StayLength, $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Loại phòng {Ids(selected)}", systemDate, dataAt, null, ct,
            $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Loại phòng: {ReportFilterText.Names(selected, typeNames)}");
        header.Notes.Add($"Phòng-đơn thuê giờ không tính: {hourly}");
        var hasD = from <= systemDate && systemDate <= to;
        if (hasD)
            header.Notes.Add(GuestReportRules.MsgProvisional(systemDate));
        return new GuestReportStayPageDTO
        {
            Header = header, Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize, HasSystemDay = hasD, HourlyExcluded = hourly,
        };
    }
}
