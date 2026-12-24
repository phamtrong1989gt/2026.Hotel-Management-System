using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-13 Doanh thu và số đêm theo nhóm nguồn khách / đối tác (M9) của <see cref="RevenueReportService"/>: nhóm và đối tác lấy của ĐƠN (R-15-13-12; OQ-M15-033 định nghĩa SRS), doanh thu = Σ Total Revenue theo đơn
/// (R-15-13-10, 20), số đêm = phòng-đêm bán của phòng-đơn của đơn (R-15-13-15, 21); VW-04 đọc theo lô ≤ 100 mã, mỗi mã một lần.
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<RevenueReportPageDTO<RevenueReportSourceRowDTO>>> GetRevenueBySource(RevenueReportSourceQuery query, CancellationToken ct = default)
        => RunAsync("GetRevenueBySource " + SourceFilter(query, IdsText(query.PartnerGroupIds), IdsText(query.PartnerIds)), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<RevenueReportPageDTO<RevenueReportSourceRowDTO>>.StatusOk(await BuildRevenueBySourceAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính báo cáo theo nguồn khách (R-15-13-10…22): lọc mã nhóm / đối tác (NOT_FOUND cho cả yêu cầu khi lạ), gom theo nhóm (hoặc nhóm ▸ đối tác), tỷ trọng, thứ tự, phân trang theo dòng đối tác khi Theo đối tác.
    /// Tham số: bộ lọc; trang (cỡ ≤ 0 ⇒ mọi dòng). Trả về: trang. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<RevenueReportPageDTO<RevenueReportSourceRowDTO>> BuildRevenueBySourceAsync(RevenueReportSourceQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        RevenueReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = RevenueReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var groupFilter = (query.PartnerGroupIds ?? []).Distinct().ToList();
        var partnerFilter = (query.PartnerIds ?? []).Distinct().ToList();
        if (groupFilter.Count > 0 && await _partnerGroups.CountAsync(x => groupFilter.Contains(x.Id), ct) != groupFilter.Count)
            throw new RevenueReportException(RevenueReportRules.CodeNotFound, RevenueReportRules.MsgNotFound, nameof(query.PartnerGroupIds));
        if (partnerFilter.Count > 0 && await _partners.CountAsync(x => partnerFilter.Contains(x.Id), ct) != partnerFilter.Count)
            throw new RevenueReportException(RevenueReportRules.CodeNotFound, RevenueReportRules.MsgNotFound, nameof(query.PartnerIds));

        var dataAt = Now();
        var (txs, mark) = await ReadTransactionsAsync(from, to, systemDate, null, ct);
        var revenueByReservation = txs.Where(x => x.Nature == RevenueReportRules.NatureRevenue).GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        var nightsByReservation = (await ReadStaysAsync(from, to, ct)).Where(RevenueReportMath.IsSold).GroupBy(x => x.ReservationId)
            .ToDictionary(g => g.Key, g => g.Sum(x => NightsInRange(x, from, to)));
        var reservationIds = revenueByReservation.Keys.Union(nightsByReservation.Keys).ToList();
        var reservations = new Dictionary<int, (int GroupId, int PartnerId)>();
        foreach (var batch in reservationIds.Chunk(RevenueReportRules.ReservationBatch))
        {
            ct.ThrowIfCancellationRequested();
            var ids = batch.ToList();
            foreach (var r in await _reservations.SearchAsync(predicate: x => ids.Contains(x.Id), orderBy: null,
                         select: x => new Reservation { Id = x.Id, PartnerGroupId = x.PartnerGroupId, PartnerId = x.PartnerId }, cancellationToken: ct))
                reservations[r.Id] = (r.PartnerGroupId, r.PartnerId);
        }

        var groups = (await _partnerGroups.GetAllAsync(ct)).ToDictionary(x => x.Id, x => x.Name);
        var partnerIds = reservations.Values.Select(x => x.PartnerId).Distinct().ToList();
        var partners = partnerIds.Count == 0 ? [] : await _partners.SearchAsync(predicate: x => partnerIds.Contains(x.Id), orderBy: null,
            select: x => new Partner { Id = x.Id, Name = x.Name }, cancellationToken: ct);
        var partnerNames = partners.ToDictionary(x => x.Id, x => x.Name);

        // Mỗi đơn vào MỘT nhóm và MỘT đối tác (R-15-13-14); nhóm không thuộc khách sạn / trống ⇒ «Chưa xếp nhóm». Đơn KHÔNG đọc được (đã xoá / dữ liệu cũ) vẫn vào «Chưa xếp nhóm» với
        // đối tác 0 — KHÔNG bỏ lặng lẽ, để hàng Tổng = Σ Total Revenue của kỳ (= F-15-04, R-15-13-11).
        var entries = reservationIds.Select(id =>
            {
                var (groupId, partnerId) = reservations.TryGetValue(id, out var known) ? known : (0, 0);
                int? group = groups.ContainsKey(groupId) ? groupId : null;
                return (Group: group, PartnerId: partnerId, Revenue: revenueByReservation.GetValueOrDefault(id), Nights: nightsByReservation.GetValueOrDefault(id));
            })
            .Where(x => (groupFilter.Count == 0 && !query.IncludeUngrouped) || (x.Group is { } g ? groupFilter.Contains(g) : query.IncludeUngrouped))
            .Where(x => partnerFilter.Count == 0 || partnerFilter.Contains(x.PartnerId))
            .ToList();

        var totalRevenue = entries.Sum(x => x.Revenue);
        var totalNights = entries.Sum(x => x.Nights);
        string GroupName(int? id) => id is { } g ? groups[g] : RevenueReportRules.LabelUngrouped;
        RevenueReportSourceRowDTO Row(string label, int level, int? group, int? partner, decimal revenue, int nights) => new()
        {
            Label = label, Level = level, PartnerGroupId = group, PartnerId = partner, Ungrouped = group is null, Revenue = revenue, Nights = nights,
            RevenuePercent = RevenueReportMath.Percent(revenue, totalRevenue), NightsPercent = RevenueReportMath.Percent(nights, totalNights),
        };

        var groupRows = entries.GroupBy(x => x.Group)
            .Select(g => (Key: g.Key, Row: Row(GroupName(g.Key), 0, g.Key, null, g.Sum(x => x.Revenue), g.Sum(x => x.Nights)), Items: g.ToList()))
            .OrderBy(x => x.Key is null).ThenByDescending(x => x.Row.Revenue).ThenBy(x => x.Row.Label, StringComparer.CurrentCulture).ToList();
        RevenueReportMath.EnsureSum("Source.Revenue", groupRows.Sum(x => x.Row.Revenue), totalRevenue);
        if (groupFilter.Count == 0 && !query.IncludeUngrouped && partnerFilter.Count == 0)
            RevenueReportMath.EnsureSum("Source.RevenueVsLedger", totalRevenue, revenueByReservation.Values.Sum());   // không bộ lọc ⇒ = Σ Total Revenue của kỳ
        RevenueReportMath.EnsureSum("Source.Nights", groupRows.Sum(x => x.Row.Nights), totalNights);

        List<RevenueReportSourceRowDTO> pageRows;
        int totalRows;
        if (query.ViewMode == 0)
        {
            var all = groupRows.Select(x => x.Row).ToList();
            totalRows = all.Count;
            pageRows = Slice(all, pageIndex, pageSize);
        }
        else
        {
            // Phân trang theo DÒNG ĐỐI TÁC; dòng nhóm lặp ở đầu nhóm mỗi trang, mang số của CẢ nhóm, không đếm vào trang (R-15-13-18).
            var partnerRows = groupRows.SelectMany(g => g.Items.GroupBy(x => x.PartnerId)
                    .Select(p => (Group: g.Row, Row: Row(partnerNames.GetValueOrDefault(p.Key) ?? RevenueReportRules.LabelUnknownPartner, 1, g.Key, p.Key, p.Sum(x => x.Revenue), p.Sum(x => x.Nights))))
                    .OrderByDescending(x => x.Row.Revenue).ThenBy(x => x.Row.Label, StringComparer.CurrentCulture))
                .ToList();
            totalRows = partnerRows.Count;
            pageRows = [];
            RevenueReportSourceRowDTO? currentGroup = null;
            foreach (var (group, row) in Slice(partnerRows, pageIndex, pageSize))
            {
                if (!ReferenceEquals(group, currentGroup))
                {
                    pageRows.Add(group);
                    currentGroup = group;
                }

                pageRows.Add(row);
            }
        }

        var total = Row(RevenueReportRules.LabelTotal, 0, null, null, totalRevenue, totalNights);
        total.Ungrouped = false;
        total.RevenuePercent = totalRevenue != 0 ? 100.0m : null;
        total.NightsPercent = totalNights != 0 ? 100.0m : null;
        var chosenPartners = partnerFilter.Count == 0 ? [] : (await _partners.SearchAsync(predicate: x => partnerFilter.Contains(x.Id), orderBy: null,
            select: x => new Partner { Id = x.Id, Name = x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        return new RevenueReportPageDTO<RevenueReportSourceRowDTO>
        {
            Header = await HeaderAsync(ERevenueReportKind.RevenueBySource, SourceFilter(query, IdsText(query.PartnerGroupIds), IdsText(query.PartnerIds)), systemDate, dataAt, mark, ct,
                SourceFilter(query, ReportFilterText.Names(query.PartnerGroupIds, groups), ReportFilterText.Names(query.PartnerIds, chosenPartners))),
            Rows = pageRows, Total = total, TotalRows = totalRows, PageIndex = pageIndex, PageSize = pageSize, HasSystemDay = to >= systemDate,
        };
    }

    /// <summary>Hàm làm gì: số đêm của một phòng-đơn trong [from, to] (R-15-13-15: date(CheckIn) ≤ X &lt; date(CheckOut)). Tác dụng phụ: không.</summary>
    private static int NightsInRange(RevenueReportStayRow stay, DateTime from, DateTime to)
    {
        var start = stay.CheckInTime.Date < from ? from : stay.CheckInTime.Date;
        var lastNight = stay.CheckOutTime.Date.AddDays(-1);
        var end = lastNight > to ? to : lastNight;
        return end < start ? 0 : (end - start).Days + 1;
    }

    /// <summary>Hàm làm gì: bộ lọc F-15-13 dạng chuỗi — CHỈ ngày và MÃ (R-15-13-28). Tác dụng phụ: không.</summary>
    private static string SourceFilter(RevenueReportSourceQuery query, string partnerGroups, string partners)
        => $"{RangeText(query.FromDate, query.ToDate)}; xem theo {(query.ViewMode == 1 ? "đối tác" : "nhóm đối tác")}; nhóm {partnerGroups}" +
           $"{(query.IncludeUngrouped ? " + chưa xếp nhóm" : string.Empty)}; đối tác {partners}";
}
