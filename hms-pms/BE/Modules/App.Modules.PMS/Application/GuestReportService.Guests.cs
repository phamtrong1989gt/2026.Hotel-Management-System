using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-14 Khách theo quốc tịch và hạng khách (M1) của <see cref="GuestReportService"/>: tập phòng-đơn lưu trú (VW-03) → dòng khách (VW-21) → khử trùng mã khách → VW-09 (CHỈ NationalityId / GuestClassId /
/// IsAnonymized — DEV CHỐT 4) → VW-10 (tên + IsMainCurrency / IsHighlighted) → <see cref="GuestReportMath.GuestRows"/>. Chỉ giữ tập mã khách và tập mã phòng-đơn có khách (R-15-14-25).
/// </summary>
public partial class GuestReportService
{
    /// <summary>Cột VW-09 mà F-15-14 xin — KHÔNG FullName (DEV CHỐT 4, R-15-14-26).</summary>
    internal static readonly List<string> GuestColumns = ["NationalityId", "GuestClassId", "IsAnonymized"];

    /// <inheritdoc />
    public Task<APIResponse<GuestReportGuestPageDTO>> GetGuestsByNationality(GuestReportRangeQuery query, CancellationToken ct = default)
        => RunAsync($"GetGuestsByNationality {query.FromDate:yyyy-MM-dd}…{query.ToDate:yyyy-MM-dd} v{query.ViewMode}", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<GuestReportGuestPageDTO>.StatusOk(await BuildGuestsAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính F-15-14 cho một bộ lọc (Xem, Xuất, In dùng chung). Tham số: bộ lọc, trang (≤ 0 ⇒ mọi dòng). Trả về: kết quả. Tác dụng phụ: chỉ đọc; vượt trần ⇒ RANGE_TOO_HEAVY; Σ dòng ≠ Tổng ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    private async Task<GuestReportGuestPageDTO> BuildGuestsAsync(GuestReportRangeQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        GuestReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        var dataAt = Now();

        // Tập phòng-đơn lưu trú (R-15-14-10, 24 (a) + (b)): Checkin / Checkout, date(nhận) ≤ Đến, date(trả) ≥ Từ — lọc ở CSDL.
        var toExclusive = to.AddDays(1);
        Expression<Func<ReservationRoom, bool>> staying = x => (x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout)
            && x.CheckInTime < toExclusive && x.CheckOutTime >= from;
        var stays = await ReadStaysAsync(staying, ct);
        var stayOut = stays.ToDictionary(x => x.Id, x => x.CheckOutTime);

        // Dòng khách còn ở trong kỳ (R-15-14-11): lọc giờ vào ở CSDL, giờ rời (rỗng ⇒ giờ trả của phòng-đơn) trong bộ nhớ; chỉ giữ hai tập mã (R-15-14-25).
        var lines = await ReadGuestLinesAsync(stayOut.Keys, x => x.CheckInTime < toExclusive, ct);
        var customerIds = new HashSet<int>();
        var staysWithGuest = new HashSet<int>();
        foreach (var line in lines)
        {
            ct.ThrowIfCancellationRequested();
            if (!GuestReportMath.GuestInRange(line.CheckInTime, line.CheckOutTime, stayOut[line.ReservationRoomId], from, to))
                continue;
            customerIds.Add(line.CustomerId);
            staysWithGuest.Add(line.ReservationRoomId);
        }

        var columns = await CustomerColumnsAsync(customerIds, GuestColumns, ct);
        if (columns.Count != customerIds.Count)   // dòng khách trỏ hồ sơ không thuộc khách sạn (dữ liệu hỏng) ⇒ không đếm, chỉ ghi log máy chủ số lượng (không mã khách — R-15-14-35)
            _logger.LogWarning("Báo cáo khách F-15-14: {Missing} mã khách không có ở VW-09 của khách sạn — không đếm", customerIds.Count - columns.Count);
        var guests = columns.Values.Select(c => (NationalityId: Convert.ToInt32(c.GetValueOrDefault("NationalityId") ?? 0, System.Globalization.CultureInfo.InvariantCulture),
            GuestClassId: c.GetValueOrDefault("GuestClassId") is { } g ? Convert.ToInt32(g, System.Globalization.CultureInfo.InvariantCulture) : (int?)null,
            IsAnonymized: c.GetValueOrDefault("IsAnonymized") is true)).ToList();

        var nationalityIds = guests.Select(x => x.NationalityId).Distinct().ToList();
        var nationalities = nationalityIds.Count == 0 ? [] : (await _nationalities.GetAllAsync(x => nationalityIds.Contains(x.Id), ct))
            .ToDictionary(x => x.Id, x => (x.Name, Domestic: x.IsMainCurrency));
        var classIds = guests.Where(x => x.GuestClassId is not null).Select(x => x.GuestClassId!.Value).Distinct().ToList();
        var classes = classIds.Count == 0 ? [] : (await _guestClasses.GetAllAsync(x => classIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => (x.Name, Highlighted: x.IsHighlighted));

        var (rows, total, summary) = GuestReportMath.GuestRows(guests, nationalities, classes, query.ViewMode, stays.Count - staysWithGuest.Count);
        var header = await HeaderAsync(EGuestReportKind.GuestsByNationality, RangeText(query, from, to), systemDate, dataAt, null, ct,
            $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Xem theo: {(query.ViewMode == 1 ? "Theo hạng khách" : "Theo quốc tịch")}");
        var hasD = from <= systemDate && systemDate <= to;
        if (hasD)
            header.Notes.Add(GuestReportRules.MsgProvisional(systemDate));
        return new GuestReportGuestPageDTO
        {
            Header = header, Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize, HasSystemDay = hasD, Summary = summary,
        };
    }
}
