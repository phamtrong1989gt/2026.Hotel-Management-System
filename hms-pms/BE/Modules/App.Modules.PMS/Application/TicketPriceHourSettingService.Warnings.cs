using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần CẢNH BÁO MỀM của <see cref="TicketPriceHourSettingService"/> (R-04-02-33) — chỉ đọc, không chặn: (a) cặp đang bật giá giờ chưa có giá ngày; (b) tiêu đề giá giờ / phụ phí đang bật có mốc nhỏ nhất lớn hơn 1 khi cách chọn là 1.
/// </summary>
public partial class TicketPriceHourSettingService
{
    /// <summary>
    /// Hàm làm gì: tính cảnh báo sau khi lưu; lỗi đọc không làm hỏng lệnh đã ghi (cảnh báo mềm). Tham số: <paramref name="setting"/> — dòng vừa lưu, <paramref name="ct"/>. Trả về: cảnh báo, hoặc <c>null</c> khi không tính được. Tác dụng phụ: chỉ đọc, ghi log kỹ thuật khi lỗi.
    /// </summary>
    /// <param name="setting">Tham số vừa lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cảnh báo.</returns>
    private async Task<TicketPriceHourSettingWarningsDTO?> TryBuildWarningsAsync(TicketPriceHourSetting setting, CancellationToken ct)
    {
        try
        {
            var warnings = new TicketPriceHourSettingWarningsDTO();
            var headers = await _headerRepository.SearchAsync(x => x.IsActive, cancellationToken: ct);   // tối đa một tiêu đề bật mỗi cặp
            if (setting.HourToDayAfterHours is { } afterHours)
                await AddMissingDayPriceAsync(warnings, headers, afterHours, ct);
            if (setting.HourTierMode == EHourTierMode.LargestNotAbove)
            {
                warnings.HourHeaderNames = await FindHourHeadersAboveOneAsync(headers, ct);
                warnings.EalHeaderNames = await FindEalHeadersAboveOneAsync(ct);
            }

            return warnings;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Đã lưu tham số giá giờ nhưng không tính được cảnh báo mềm.");
            return null;
        }
    }

    /// <summary>
    /// Hàm làm gì: (a) đếm cặp (loại phòng, nhóm) có tiêu đề giá giờ đang bật mà chưa có bản ghi giá ngày NÀO; liệt kê tối đa 10 cặp đầu theo tên loại phòng rồi tên nhóm. Mỗi cặp một câu «tồn tại» trên repository giá ngày (lõi không có truy vấn gom theo cặp; số cặp bằng số tiêu đề đang bật).
    /// Tham số: <paramref name="warnings"/> — đối tượng được điền, <paramref name="headers"/> — tiêu đề đang bật, <paramref name="afterHours"/> — N, <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task AddMissingDayPriceAsync(TicketPriceHourSettingWarningsDTO warnings, IReadOnlyCollection<TicketPriceForHour> headers, int afterHours, CancellationToken ct)
    {
        var pairs = headers.Select(x => (x.RoomTypeId, x.PartnerGroupId)).Distinct().ToList();
        // MỘT truy vấn DISTINCT cho mọi cặp (A-142 — trước là một AnyAsync mỗi cặp, N+1).
        var priced = await _dayRepository.PricedPairsAsync(pairs.Select(x => x.RoomTypeId).ToList(), pairs.Select(x => x.PartnerGroupId).ToList(), ct);
        var missing = pairs.Where(x => !priced.Contains(x)).ToList();
        if (missing.Count == 0)
            return;

        var roomTypeIds = missing.Select(x => x.RoomTypeId).Distinct().ToList();
        var partnerGroupIds = missing.Select(x => x.PartnerGroupId).Distinct().ToList();
        var roomTypes = (await _roomTypeRepository.SearchAsync(x => roomTypeIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        var groups = (await _partnerGroupRepository.SearchAsync(x => partnerGroupIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);

        warnings.MissingDayPricePairCount = missing.Count;
        warnings.MissingDayPriceMessage = TicketPriceForHourRules.MissingDayPriceMessage(missing.Count, afterHours);
        warnings.MissingDayPricePairs = missing
            .Select(x => new TicketPriceHourSettingPairDTO { RoomTypeName = roomTypes.GetValueOrDefault(x.RoomTypeId) ?? string.Empty, PartnerGroupName = groups.GetValueOrDefault(x.PartnerGroupId) ?? string.Empty })
            .OrderBy(x => x.RoomTypeName, StringComparer.Ordinal).ThenBy(x => x.PartnerGroupName, StringComparer.Ordinal)
            .Take(TicketPriceForHourRules.MaxWarningPairs)
            .ToList();
    }

    /// <summary>Hàm làm gì: (b) tên tiêu đề giá giờ đang bật có mốc nhỏ nhất lớn hơn 1 (tiêu đề không có mốc thì không tính). Tham số: <paramref name="headers"/>, <paramref name="ct"/>. Trả về: tên theo thứ tự chữ. Tác dụng phụ: chỉ đọc.</summary>
    private async Task<List<string>> FindHourHeadersAboveOneAsync(IReadOnlyCollection<TicketPriceForHour> headers, CancellationToken ct)
    {
        var ids = headers.Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return [];

        var items = await _itemRepository.SearchAsync(x => ids.Contains(x.TicketPriceForHourId), select: x => new { x.TicketPriceForHourId, x.Hour }, cancellationToken: ct);
        var above = items.GroupBy(x => x.TicketPriceForHourId).Where(g => g.Min(x => x.Hour) > 1).Select(g => g.Key).ToHashSet();
        return headers.Where(x => above.Contains(x.Id)).Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    /// <summary>Hàm làm gì: (b) tên tiêu đề phụ phí đang bật có MỘT loại mốc mà mốc nhỏ nhất lớn hơn 1. Mốc phụ phí đọc qua Id tiêu đề đã lọc theo khách sạn. Tham số: <paramref name="ct"/>. Trả về: tên theo thứ tự chữ. Tác dụng phụ: chỉ đọc.</summary>
    private async Task<List<string>> FindEalHeadersAboveOneAsync(CancellationToken ct)
    {
        var headers = await _ealRepository.SearchAsync(x => x.IsActive, cancellationToken: ct);
        var ids = headers.Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return [];

        var items = await _ealItemRepository.SearchAsync(x => ids.Contains(x.TicketPriceEALCheckInId), select: x => new { x.TicketPriceEALCheckInId, x.Type, x.Hour }, cancellationToken: ct);
        var above = items.GroupBy(x => (x.TicketPriceEALCheckInId, x.Type)).Where(g => g.Min(x => x.Hour) > 1).Select(g => g.Key.TicketPriceEALCheckInId).ToHashSet();
        return headers.Where(x => above.Contains(x.Id)).Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
    }
}
