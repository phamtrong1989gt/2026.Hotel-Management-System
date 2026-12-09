using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Ngữ cảnh mở màn và ô Đối tác của <see cref="OperationsReportService"/> (R-15-05-8, 35; R-15-06-18; R-15-07-6; R-15-09-6, 9; R-15-12-6). Chỉ đọc.</summary>
public partial class OperationsReportService
{
    /// <inheritdoc />
    /// <remarks>[Rule] Chưa có ngày hệ thống ⇒ SystemDate null (FE khoá Xem). Ngày kinh doanh mặc định F-15-07 = D − 1 khi ngày đó có dòng Close (mới nhất Close), không thì D. [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<OperationsReportContextDTO>> GetContext(CancellationToken ct = default)
        => RunAsync("GetContext", async token =>
        {
            var day = (await _timeSystem.GetAsync(token))?.Date.Date;
            var dto = new OperationsReportContextDTO
            {
                SystemDate = day, PageSizes = [.. OperationsReportRules.PageSizes], DefaultPageSize = OperationsReportRules.DefaultPageSize,
                ExportLimit = OperationsReportRules.ExportLimit, PrintLimit = OperationsReportRules.PrintLimit,
            };
            if (day is { } d)
            {
                dto.FlashDate = await DefaultFlashDateAsync(d, token);
                dto.MonthStart = new DateTime(d.Year, d.Month, 1);
                dto.InternalControlFrom = new DateTime(d.Year, d.Month, 1).AddMonths(-2);
            }

            dto.RoomTypes = (await _roomTypes.GetAllAsync(token)).OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new OperationsReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList();
            dto.Warehouses = (await _warehouses.GetAllAsync(token)).OrderBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new OperationsReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.IsActive }).ToList();
            return APIResponseWith<OperationsReportContextDTO>.StatusOk(dto);
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Đối tác của khách sạn đang chọn, kể cả Ngừng sử dụng; chỉ Id / Code / Name / Status (R-15-05-35). [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<OperationsReportOptionDTO>>> GetPartners(OperationsReportPartnerQuery query, CancellationToken ct = default)
        => RunAsync("GetPartners", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var keyword = (string.IsNullOrWhiteSpace(query.Keyword) ? query.Key : query.Keyword)?.Trim();
            if (keyword is { Length: > OperationsReportRules.KeywordMax })
                throw new OperationsReportException(OperationsReportRules.CodeParamInvalid, OperationsReportRules.MsgParamInvalid, nameof(query.Keyword));
            // review #47 minor 8: lọc (không phân biệt hoa thường / dấu — AccentInsensitiveFilter của lõi), sắp, chiếu bốn cột và phân trang ở CSDL; không đọc cả bảng.
            var page = await _partners.SearchPagedAsync(query.PageIndex, query.PageSize, AccentInsensitiveFilter.Contains<Partner>(keyword, x => x.Code, x => x.Name),
                q => q.OrderBy(x => x.Name).ThenBy(x => x.Id), x => new Partner { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }, token);
            var rows = (page.Data ?? []).Select(x => new OperationsReportOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList();
            return APIResponse<List<OperationsReportOptionDTO>>.CreatePaged(rows, page.Total, query.PageSize, query.PageIndex);
        }, ct, query);

    /// <summary>Hàm làm gì: Ngày kinh doanh mặc định của F-15-07 (R-15-07-6): D − 1 nếu dòng Close/Reopen mới nhất của D − 1 là Close, không thì D. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="systemDate">D.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngày mặc định.</returns>
    private async Task<DateTime> DefaultFlashDateAsync(DateTime systemDate, CancellationToken ct)
    {
        var previous = systemDate.AddDays(-1);
        var states = await DayStatesAsync(previous, previous, ct);
        return states.TryGetValue(previous, out var state) && state.Closed ? previous : systemDate;
    }
}
