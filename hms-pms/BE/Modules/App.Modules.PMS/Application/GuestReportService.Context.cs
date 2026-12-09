using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Ngữ cảnh màn + ô lọc Đối tác của <see cref="GuestReportService"/> (R-15-14-3, 5, 6; R-15-15-29; R-15-17-8; R-15-18-8; R-15-19-8).</summary>
public partial class GuestReportService
{
    /// <inheritdoc />
    public Task<APIResponse<GuestReportContextDTO>> GetContext(CancellationToken ct = default)
        => RunAsync("GetContext", async token =>
        {
            var hotel = await CurrentHotelAsync(token);
            var systemDate = (await _timeSystem.GetAsync(token))?.Date.Date;
            var roomTypes = await _roomTypes.GetAllAsync(token);
            var types = await _serviceTypes.GetAllAsync(token);
            var services = await _services.SearchAsync(predicate: null, orderBy: q => q.OrderBy(x => x.Code), select: x => new Service { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status, ServiceTypeId = x.ServiceTypeId },
                cancellationToken: token);
            var revenueTypes = types.Where(x => x.Nature == EServiceTypeNature.Revenue).Select(x => x.Id).ToHashSet();
            static GuestReportOptionDTO Option(int id, string code, string name, bool status, int? parent = null) => new() { Id = id, Code = code, Name = name, Status = status, ParentId = parent };
            return APIResponseWith<GuestReportContextDTO>.StatusOk(new GuestReportContextDTO
            {
                HotelId = hotel?.Id ?? 0, HotelName = hotel?.Name ?? string.Empty, HotelActive = hotel?.Status ?? false, SystemDate = systemDate,
                MonthStart = systemDate is { } d ? new DateTime(d.Year, d.Month, 1) : null, CancelFeeConfigured = await _bindings.AnyAsync(x => x.BindingCode == GuestReportRules.CancelFee, token),
                PageSizes = GuestReportRules.PageSizes.ToList(), DefaultPageSize = GuestReportRules.DefaultPageSize, MaxDays = GuestReportRules.MaxDays,
                ExportLimit = GuestReportRules.ExportLimit, PrintLimit = GuestReportRules.PrintLimit,
                RoomTypes = roomTypes.OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal).Select(x => Option(x.Id, x.Code, x.Name, x.Status)).ToList(),
                ServiceTypes = types.Where(x => revenueTypes.Contains(x.Id)).OrderBy(x => x.Code, StringComparer.Ordinal).Select(x => Option(x.Id, x.Code, x.Name, x.Status)).ToList(),
                RevenueServices = services.Where(x => revenueTypes.Contains(x.ServiceTypeId)).Select(x => Option(x.Id, x.Code, x.Name, x.Status, x.ServiceTypeId)).ToList(),
                PaymentServices = services.Where(x => !revenueTypes.Contains(x.ServiceTypeId)).Select(x => Option(x.Id, x.Code, x.Name, x.Status, x.ServiceTypeId)).ToList(),
            });
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<GuestReportOptionDTO>>> GetPartners(GuestReportPartnerQuery query, CancellationToken ct = default)
        => RunAsync("GetPartners", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var keyword = GuestReportRules.NormalizeKeyword(query.Keyword ?? query.Key, nameof(query.Keyword)) ?? string.Empty;
            var page = await _partners.SearchPagedAsync(query.PageIndex, query.PageSize,
                x => keyword == string.Empty || x.Code.Contains(keyword) || x.Name.Contains(keyword),
                q => q.OrderBy(x => x.Name).ThenBy(x => x.Id),
                x => new Partner { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status, PartnerGroupId = x.PartnerGroupId }, cancellationToken: token);
            var rows = (page.Data ?? []).Select(x => new GuestReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status, ParentId = x.PartnerGroupId }).ToList();
            return APIResponse<List<GuestReportOptionDTO>>.CreatePaged(rows, page.Total ?? rows.Count, query.PageSize, query.PageIndex);
        }, ct);
}
