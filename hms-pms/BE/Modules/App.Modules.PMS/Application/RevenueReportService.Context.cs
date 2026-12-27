using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Ngữ cảnh và ô lọc của <see cref="RevenueReportService"/>: GetContext (D, mặc định ngày, trần, loại phòng / loại dịch vụ / nhóm — kể cả Ngừng sử dụng), GetPartners, GetClosedDays (R-15-01-8, 9, 12; R-15-08-6; R-15-13-13).
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<RevenueReportContextDTO>> GetContext(CancellationToken ct = default)
        => RunAsync("GetContext", async token =>
        {
            var hotel = await CurrentHotelAsync(token);
            var systemDate = (await _timeSystem.GetAsync(token))?.Date.Date;
            var roomTypes = await _roomTypes.GetAllAsync(token);
            var serviceTypes = await _serviceTypes.GetAllAsync(x => x.Nature == EServiceTypeNature.Revenue, token);
            var groups = await _partnerGroups.GetAllAsync(token);
            var latestClose = await _nightLogs.SearchTopAsync(1, predicate: x => x.Action == ENightAuditAction.Close, orderBy: q => q.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id), cancellationToken: token);
            return APIResponseWith<RevenueReportContextDTO>.StatusOk(new RevenueReportContextDTO
            {
                HotelId = hotel?.Id ?? 0, HotelName = hotel?.Name ?? string.Empty, HotelActive = hotel?.Status ?? false, SystemDate = systemDate,
                OccupancyFrom = systemDate?.AddDays(-6), MonthStart = systemDate is { } d ? new DateTime(d.Year, d.Month, 1) : null,
                LatestClosedDay = latestClose.FirstOrDefault()?.Date.Date, RoomDayConfigured = await RoomDayBoundAsync(token),
                PageSizes = RevenueReportRules.PageSizes.ToList(), DefaultPageSize = RevenueReportRules.DefaultPageSize, MaxDays = RevenueReportRules.MaxDays,
                ExportLimit = RevenueReportRules.ExportLimit, PrintLimit = RevenueReportRules.PrintLimit,
                RoomTypes = roomTypes.Where(x => !x.IsNonLodging).OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal).Select(x => new RevenueReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList(),
                ServiceTypes = serviceTypes.OrderBy(x => x.Code, StringComparer.Ordinal).Select(x => new RevenueReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList(),
                PartnerGroups = groups.OrderBy(x => x.Name, StringComparer.CurrentCulture).Select(x => new RevenueReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList(),
            });
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<RevenueReportOptionDTO>>> GetPartners(RevenueReportPartnerQuery query, CancellationToken ct = default)
        => RunAsync("GetPartners", async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var keyword = query.Keyword?.Trim() ?? string.Empty;
            var groups = (query.PartnerGroupIds ?? []).Distinct().ToList();
            var page = await _partners.SearchPagedAsync(query.PageIndex, query.PageSize,
                x => (keyword == string.Empty || x.Code.Contains(keyword) || x.Name.Contains(keyword)) && (groups.Count == 0 || groups.Contains(x.PartnerGroupId)),
                q => q.OrderBy(x => x.Name).ThenBy(x => x.Id), cancellationToken: token);
            var rows = (page.Data ?? []).Select(x => new RevenueReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status, ParentId = x.PartnerGroupId }).ToList();
            return APIResponse<List<RevenueReportOptionDTO>>.CreatePaged(rows, page.Total ?? rows.Count, query.PageSize, query.PageIndex);
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<RevenueReportClosedDayDTO>>> GetClosedDays(RevenueReportPagedQuery query, CancellationToken ct = default)
        => RunAsync("GetClosedDays", async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var logs = await _nightLogs.SearchAsync(predicate: x => x.Action != ENightAuditAction.SetDate, orderBy: q => q.OrderBy(x => x.Id),
                select: x => new NightAuditLog { Id = x.Id, Date = x.Date, Action = x.Action }, cancellationToken: token);
            var states = RevenueReportMath.DayStates(logs);
            var days = logs.Where(x => x.Action == ENightAuditAction.Close).Select(x => x.Date.Date).Distinct().OrderByDescending(x => x)
                .Select(x => new RevenueReportClosedDayDTO { Date = x, Reopened = states.TryGetValue(x, out var s) && s.Reopened }).ToList();
            return APIResponse<List<RevenueReportClosedDayDTO>>.CreatePaged(Slice(days, query.PageIndex, query.PageSize), days.Count, query.PageSize, query.PageIndex);
        }, ct);
}
