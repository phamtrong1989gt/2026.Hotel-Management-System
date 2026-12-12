using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Danh sách chọn cho ô lọc cột của lưới buồng phòng (decisions #25) — quyền <c>Housekeeping/Index</c> để người không có quyền module Phòng vẫn lọc được; chỉ đọc, theo khách sạn đang mở.
/// </summary>
public partial class HousekeepingService
{
    /// <summary>Số mục tối đa của một danh sách chọn. Màn nạp MỘT lần khi mở nên phải đủ cả danh mục (khu vực, tầng, loại phòng của một khách sạn đều nhỏ).</summary>
    private const int MaxOptions = 200;

    /// <inheritdoc />
    public async Task<APIResponse<List<HousekeepingOptionDTO>>> SearchZones(HousekeepingLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = LookupKey(command);
            var zones = await _zones.SearchTopAsync(
                MaxOptions,
                x => x.Type == EZoneType.Hotel && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<HousekeepingOptionDTO>>.StatusOk(Options(zones.Select(x => (x.Id, x.Name, (string?)x.Code, (int?)null)).ToList()));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HousekeepingOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ tầng thuộc khu vực loại Hotel (cùng tập hiển thị của lưới — R-05-03-6). Hai khu vực có thể trùng tên tầng — khi trùng, chữ hiện mới kèm tên khu vực.</remarks>
    public async Task<APIResponse<List<HousekeepingOptionDTO>>> SearchFloors(HousekeepingLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = LookupKey(command);
            var zoneIds = await HotelZoneIdsAsync(ct);
            if (command.ZoneId is { } zoneId) zoneIds = zoneIds.Where(x => x == zoneId).ToList();
            var floors = (await _floors.SearchTopAsync(
                MaxOptions,
                x => zoneIds.Contains(x.ZoneId) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.ZoneId).ThenBy(x => x.Order).ThenBy(x => x.Code),
                cancellationToken: ct)).ToList();
            var zones = (await _zones.GetByIdsAsync(floors.Select(x => x.ZoneId).Distinct().ToList(), ct)).ToDictionary(x => x.Id, x => x.Name);
            return APIResponseWith<List<HousekeepingOptionDTO>>.StatusOk(Options(floors.Select(x => (x.Id, x.Name, zones.GetValueOrDefault(x.ZoneId), (int?)x.ZoneId)).ToList()));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HousekeepingOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<HousekeepingOptionDTO>>> SearchRoomTypes(HousekeepingLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = LookupKey(command);
            var types = await _roomTypes.SearchTopAsync(
                MaxOptions,
                x => key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key),
                q => q.OrderBy(x => x.Order).ThenBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<HousekeepingOptionDTO>>.StatusOk(Options(types.Select(x => (x.Id, x.Name, (string?)x.Code, (int?)null)).ToList()));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HousekeepingOptionDTO>>(ex); }
    }

    /// <summary>Từ khoá đã cắt và hạ chữ thường.</summary>
    private static string LookupKey(HousekeepingLookupCommand command) => (command.Key ?? string.Empty).Trim().ToLower();

    /// <summary>Chữ hiện là TÊN, như ô trên lưới (cột hẹp, thêm mã thì gãy dòng); tên trùng trong danh sách mới kèm phần phân biệt.</summary>
    private static List<HousekeepingOptionDTO> Options(List<(int Id, string Name, string? Extra, int? ZoneId)> items)
    {
        var repeated = items.GroupBy(x => x.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return items
            .Select(x => new HousekeepingOptionDTO { Id = x.Id, DisplayName = repeated.Contains(x.Name) ? $"{x.Name} · {x.Extra}" : x.Name, ZoneId = x.ZoneId })
            .ToList();
    }
}
